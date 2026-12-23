using System.Net;
using Altinn.ApiClients.Dialogporten.ServiceOwner;
using Altinn.ApiClients.Dialogporten.ServiceOwner.Features.V1;
using Altinn.App.Core.Internal.Instances;
using Altinn.App.Core.Internal.Process.ProcessTasks.ServiceTasks;
using Altinn.Platform.Storage.Interface.Models;
using Arbeidstilsynet.Common.AltinnApp.Extensions;
using Arbeidstilsynet.Common.AltinnApp.Model;
using Arbeidstilsynet.Common.AltinnApp.Ports;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Arbeidstilsynet.Common.AltinnApp.Implementation;

internal sealed class UpdateDialogTask<TDataModel> : IServiceTask
    where TDataModel : class
{
    private const string ReplacementDialogIdKey = "dialog.replacement.id";
    private const string ReplacementTransmissionIdKey = "dialog.replacement.transmission.id";
    private readonly IServiceOwnerApi _dialogporten;
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly IInstanceClient _instanceClient;
    private readonly ISubmittersOrganisasjonsnummerProvider<TDataModel> _organisasjonsnummerProvider;
    private readonly IUpdateDialogProvider<TDataModel> _updateDialogProvider;
    private readonly IPatchOperationsProvider _patchOperationsProvider;
    private readonly ILogger<UpdateDialogTask<TDataModel>> _logger;

    public UpdateDialogTask(
        IServiceOwnerApi dialogporten,
        IWebHostEnvironment webHostEnvironment,
        IInstanceClient instanceClient,
        ISubmittersOrganisasjonsnummerProvider<TDataModel> organisasjonsnummerProvider,
        IUpdateDialogProvider<TDataModel> updateDialogProvider,
        IPatchOperationsProvider patchOperationsProvider,
        ILogger<UpdateDialogTask<TDataModel>> logger
    )
    {
        _dialogporten = dialogporten;
        _webHostEnvironment = webHostEnvironment;
        _instanceClient = instanceClient;
        _organisasjonsnummerProvider = organisasjonsnummerProvider;
        _updateDialogProvider = updateDialogProvider;
        _patchOperationsProvider = patchOperationsProvider;
        _logger = logger;
    }

    public string Type => IPatchDialogConstants.PatchDialogTaskName;

    public async Task<ServiceTaskResult> Execute(ServiceTaskContext context)
    {
        if (_webHostEnvironment.IsDevelopment())
        {
            return ServiceTaskResult.Success();
        }

        var instance = context.InstanceDataMutator.Instance;
        var instanceGuid = instance.GetInstanceGuid();
        var instanceOwner = instance.GetInstanceOwnerPartyId();

        var skjemaModel = await context.GetSkjemaFormData<TDataModel>();

        var senderActorId =
            $"urn:altinn:organization:identifier-no:{_organisasjonsnummerProvider.GetOrganisasjonsnummerFromSubmitter(skjemaModel)}";
        var baseUrl = _webHostEnvironment.GetPlatformBaseUrl();
        var receiptUrl =
            $"{baseUrl}/receipt/{instanceOwner}/{instanceGuid}?dontChooseReportee=true";
        async Task<DialogTaskHelpers.PatchResult> Patch(
            Guid dialogId,
            Guid transmissionId,
            bool checkExisting
        ) =>
            await _dialogporten.PatchDialogWithFreshRevision(
                dialogId,
                _patchOperationsProvider.GetPatchOperations(
                    _webHostEnvironment,
                    dialogId,
                    transmissionId,
                    senderActorId,
                    receiptUrl,
                    instanceGuid,
                    instanceOwner,
                    baseUrl
                ),
                _logger,
                context.CancellationToken,
                checkExisting ? transmissionId : null
            );

        var generatedDialogId = DialogTaskHelpers.CreateVersion7Guid();
        var resolution = _updateDialogProvider.Resolve(skjemaModel, generatedDialogId);
        Guid? confirmedDialogId = null;
        var result = DialogTaskHelpers.PatchResult.Failed;

        if (
            resolution is DialogResolution.ReuseExisting
            && _updateDialogProvider is IReplacementDialogProvider<TDataModel>
            && instance.DataValues is { } values
            && (
                values.ContainsKey(ReplacementDialogIdKey)
                || values.ContainsKey(ReplacementTransmissionIdKey)
            )
            && !TryGetReplacementIds(instance, out _, out _)
        )
        {
            _logger.LogError(
                "Invalid replacement dialog state for instance {InstanceId}.",
                instance.Id
            );
            return ServiceTaskResult.FailedAbortProcessNext();
        }

        if (
            resolution is DialogResolution.ReuseExisting
            && _updateDialogProvider is IReplacementDialogProvider<TDataModel> replacementProvider
            && TryGetReplacementIds(instance, out var savedDialogId, out var savedTransmissionId)
        )
        {
            confirmedDialogId = await CreateOrFindReplacement(
                replacementProvider.CreateReplacement(skjemaModel, savedDialogId),
                savedDialogId,
                instanceGuid,
                context.CancellationToken
            );
            if (confirmedDialogId is { } id)
            {
                var existingTransmission = await _dialogporten.V1.GetDialogTransmission(
                    id,
                    savedTransmissionId,
                    context.CancellationToken
                );
                if (existingTransmission is { IsSuccessful: true })
                {
                    result = DialogTaskHelpers.PatchResult.Success;
                }
                else if (existingTransmission?.StatusCode == HttpStatusCode.NotFound)
                {
                    result = await Patch(id, savedTransmissionId, true);
                }
                else
                {
                    _logger.LogError(
                        "Could not check replacement transmission {TransmissionId} on dialog {DialogId}. Status: {Status}.",
                        savedTransmissionId,
                        id,
                        existingTransmission?.StatusCode
                    );
                }
            }
        }
        else
        {
            var resolved = await ResolveDialogId(
                resolution,
                generatedDialogId,
                instanceOwner,
                context.CancellationToken
            );
            confirmedDialogId = resolved.DialogId;
            result =
                resolved.Gone ? DialogTaskHelpers.PatchResult.Gone
                : confirmedDialogId is { } id
                    ? await Patch(id, DialogTaskHelpers.CreateVersion7Guid(), false)
                : DialogTaskHelpers.PatchResult.Failed;

            if (
                result == DialogTaskHelpers.PatchResult.Gone
                && resolution is DialogResolution.ReuseExisting
                && _updateDialogProvider is IReplacementDialogProvider<TDataModel> provider
            )
            {
                var replacementId = DialogTaskHelpers.CreateVersion7Guid();
                var transmissionId = DialogTaskHelpers.CreateVersion7Guid();
                if (
                    !await SaveReplacementIds(
                        instance,
                        replacementId,
                        transmissionId,
                        context.CancellationToken
                    )
                )
                {
                    return ServiceTaskResult.FailedAbortProcessNext();
                }

                confirmedDialogId = await CreateOrFindReplacement(
                    provider.CreateReplacement(skjemaModel, replacementId),
                    replacementId,
                    instanceGuid,
                    context.CancellationToken
                );
                result = confirmedDialogId is { } replacementDialogId
                    ? await Patch(replacementDialogId, transmissionId, true)
                    : DialogTaskHelpers.PatchResult.Failed;
            }
        }

        if (result != DialogTaskHelpers.PatchResult.Success || confirmedDialogId is not { } finalId)
        {
            return ServiceTaskResult.FailedAbortProcessNext();
        }

        var persisted = await _instanceClient.PersistDialogId(instance, finalId, _logger);

        return persisted ? ServiceTaskResult.Success() : ServiceTaskResult.FailedAbortProcessNext();
    }

    private async Task<(Guid? DialogId, bool Gone)> ResolveDialogId(
        DialogResolution resolution,
        Guid generatedDialogId,
        int instanceOwner,
        CancellationToken cancellationToken
    )
    {
        switch (resolution)
        {
            case DialogResolution.CreateNew createNew:
            {
                var createResponse = await _dialogporten.V1.CreateDialog(
                    createNew.Request,
                    cancellationToken
                );
                if (createResponse is not { IsSuccessful: true })
                {
                    _logger.LogError(
                        "Failed to create dialog. Status: {Status}. Body: {Body}",
                        createResponse?.StatusCode,
                        createResponse?.Error?.Content
                    );
                    return (null, false);
                }

                return (createNew.Request.Id ?? generatedDialogId, false);
            }
            case DialogResolution.ReuseExisting reuseExisting:
            {
                var lookupResponse = await _dialogporten.V1.GetDialogLookup(
                    $"urn:altinn:instance-id:{instanceOwner}/{reuseExisting.MeldingId}",
                    new AcceptedLanguages
                    {
                        AcceptedLanguage = [new AcceptedLanguage { LanguageCode = "nb" }],
                    },
                    cancellationToken
                );
                if (lookupResponse is not { IsSuccessful: true })
                {
                    if (lookupResponse?.StatusCode == HttpStatusCode.Gone)
                    {
                        return (null, true);
                    }
                    _logger.LogError(
                        "Could not retrieve dialog id from Dialogporten. {Reason}",
                        lookupResponse?.ReasonPhrase
                    );
                    return (null, false);
                }

                return (lookupResponse.Content.DialogId, false);
            }
            default:
                _logger.LogError(
                    "Unknown dialog resolution type {Type}.",
                    resolution.GetType().Name
                );
                return (null, false);
        }
    }

    private static bool TryGetReplacementIds(
        Instance instance,
        out Guid dialogId,
        out Guid transmissionId
    )
    {
        dialogId = default;
        transmissionId = default;
        return instance.DataValues is { } values
            && values.TryGetValue(ReplacementDialogIdKey, out var dialog)
            && Guid.TryParse(dialog, out dialogId)
            && values.TryGetValue(ReplacementTransmissionIdKey, out var transmission)
            && Guid.TryParse(transmission, out transmissionId);
    }

    private async Task<bool> SaveReplacementIds(
        Instance instance,
        Guid dialogId,
        Guid transmissionId,
        CancellationToken cancellationToken
    )
    {
        var updated = await _instanceClient.UpdateDataValues(
            instance,
            new Dictionary<string, string?>
            {
                [ReplacementDialogIdKey] = dialogId.ToString(),
                [ReplacementTransmissionIdKey] = transmissionId.ToString(),
            },
            null,
            cancellationToken
        );
        if (
            TryGetReplacementIds(updated, out var savedDialog, out var savedTransmission)
            && savedDialog == dialogId
            && savedTransmission == transmissionId
        )
        {
            instance.DataValues = updated.DataValues;
            return true;
        }

        _logger.LogError(
            "Storage did not persist replacement dialog identifiers for instance {InstanceId}.",
            instance.Id
        );
        return false;
    }

    private async Task<Guid?> CreateOrFindReplacement(
        CreateDialog request,
        Guid dialogId,
        Guid instanceGuid,
        CancellationToken cancellationToken
    )
    {
        if (request.Id != dialogId)
        {
            _logger.LogError(
                "Replacement dialog request must use the supplied id {DialogId}.",
                dialogId
            );
            return null;
        }

        request.IdempotentKey = instanceGuid.ToString();
        var response = await _dialogporten.V1.CreateDialog(request, cancellationToken);
        if (response is { IsSuccessful: true })
        {
            return dialogId;
        }

        if (response?.StatusCode == HttpStatusCode.Conflict)
        {
            var existing = await _dialogporten.V1.GetDialog(dialogId, null!, cancellationToken);
            if (
                existing is { IsSuccessful: true }
                && existing.Content.Party == request.Party
                && existing.Content.ServiceResource == request.ServiceResource
            )
            {
                return dialogId;
            }
        }

        _logger.LogError(
            "Failed to create replacement dialog {DialogId}. Status: {Status}. Body: {Body}",
            dialogId,
            response?.StatusCode,
            response?.Error?.Content
        );
        return null;
    }
}
