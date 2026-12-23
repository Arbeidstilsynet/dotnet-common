using System.Net;
using System.Text;
using Altinn.ApiClients.Dialogporten.ServiceOwner;
using Altinn.ApiClients.Dialogporten.ServiceOwner.Features.V1;
using Altinn.App.Core.Features;
using Altinn.App.Core.Internal.Instances;
using Altinn.App.Core.Internal.Process.ProcessTasks.ServiceTasks;
using Altinn.App.Core.Models;
using Altinn.Platform.Storage.Interface.Models;
using Arbeidstilsynet.Common.AltinnApp.Implementation;
using Arbeidstilsynet.Common.AltinnApp.Model;
using Arbeidstilsynet.Common.AltinnApp.Ports;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Refit;
using Shouldly;
using Xunit;

namespace Arbeidstilsynet.Common.AltinnApp.Test.Unit;

public class UpdateDialogTaskTests
{
    private readonly IServiceownerApi _api = Substitute.For<IServiceownerApi>();
    private readonly IServiceOwnerApi _client = Substitute.For<IServiceOwnerApi>();
    private readonly IInstanceClient _storage = Substitute.For<IInstanceClient>();
    private readonly IInstanceDataMutator _mutator = Substitute.For<IInstanceDataMutator>();
    private readonly IWebHostEnvironment _environment = Substitute.For<IWebHostEnvironment>();
    private readonly ISubmittersOrganisasjonsnummerProvider<Model> _org = Substitute.For<
        ISubmittersOrganisasjonsnummerProvider<Model>
    >();
    private readonly PatchProvider _patchProvider = new();
    private readonly Instance _instance = new()
    {
        Id = $"1337/{Guid.NewGuid()}",
        InstanceOwner = new InstanceOwner { PartyId = "1337" },
        DataValues = new Dictionary<string, string>(),
        Data = [new DataElement { Id = Guid.NewGuid().ToString(), DataType = "skjema" }],
    };
    private readonly Guid _parent = Guid.NewGuid();

    public UpdateDialogTaskTests()
    {
        _client.V1.Returns(_api);
        _environment.EnvironmentName.Returns("Production");
        _mutator.Instance.Returns(_instance);
        _mutator.GetFormData(Arg.Any<DataElementIdentifier>()).Returns(new Model());
        _org.GetOrganisasjonsnummerFromSubmitter(Arg.Any<Model>()).Returns("123456789");
        _api.GetDialogLookup(
                Arg.Any<string>(),
                Arg.Any<AcceptedLanguages>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ =>
                Response(HttpStatusCode.OK, new ServiceOwnerIdentifierLookup { DialogId = _parent })
            );
        _api.CreateDialog(Arg.Any<CreateDialog>(), Arg.Any<CancellationToken>())
            .Returns(_ => Response(HttpStatusCode.Created, "created"));
        _api.GetDialogTransmission(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(_ => Response<DialogTransmissionDetails>(HttpStatusCode.NotFound));
        _storage
            .UpdateDataValues(
                Arg.Any<Instance>(),
                Arg.Any<Dictionary<string, string?>>(),
                Arg.Any<StorageAuthenticationMethod?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(call => Persist(call.Arg<Dictionary<string, string?>>()));
        _storage
            .UpdateDataValue(Arg.Any<Instance>(), Arg.Any<string>(), Arg.Any<string?>())
            .Returns(call =>
                Persist(
                    new Dictionary<string, string?>
                    {
                        [call.ArgAt<string>(1)] = call.ArgAt<string?>(2),
                    }
                )
            );
    }

    [Theory]
    [InlineData("lookup")]
    [InlineData("get")]
    [InlineData("patch")]
    public async Task Execute_WhenParentIsGone_CreatesAndPatchesReplacement(string deletedAt)
    {
        if (deletedAt == "lookup")
        {
            _api.GetDialogLookup(
                    Arg.Any<string>(),
                    Arg.Any<AcceptedLanguages>(),
                    Arg.Any<CancellationToken>()
                )
                .Returns(_ => Response<ServiceOwnerIdentifierLookup>(HttpStatusCode.Gone));
        }

        _api.GetDialog(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call =>
                call.ArgAt<Guid>(0) == _parent && deletedAt == "get"
                    ? Response<Dialog>(HttpStatusCode.Gone)
                    : Response(HttpStatusCode.OK, new Dialog { Revision = Guid.NewGuid() })
            );
        _api.PatchDialog(
                Arg.Any<Guid>(),
                Arg.Any<IEnumerable<JsonPatchOperation>>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(call =>
                call.ArgAt<Guid>(0) == _parent && deletedAt == "patch"
                    ? Response(HttpStatusCode.Gone)
                    : Response(HttpStatusCode.NoContent)
            );

        var result = await CreateTask(new Provider()).Execute(Context());

        result.ShouldBeOfType<ServiceTaskSuccessResult>();
        var created = _api.ReceivedCalls()
            .Single(call => call.GetMethodInfo().Name == nameof(IServiceownerApi.CreateDialog))
            .GetArguments()[0]
            .ShouldBeOfType<CreateDialog>();
        created.Id.ShouldNotBe(_parent);
        _patchProvider.DialogIds.Last().ShouldBe(created.Id!.Value);
        _instance.DataValues["dialog.id"].ShouldBe(created.Id.ToString());
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Execute_WhenParentFetchFailsWithoutGone_DoesNotCreateDialog(
        HttpStatusCode status
    )
    {
        _api.GetDialog(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => Response<Dialog>(status));

        var result = await CreateTask(new Provider()).Execute(Context());

        result.ShouldBeOfType<ServiceTaskFailedResult>();
        await _api.DidNotReceiveWithAnyArgs()
            .CreateDialog(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Execute_WhenProviderHasNotOptedIn_DoesNotCreateReplacement()
    {
        _api.GetDialog(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => Response<Dialog>(HttpStatusCode.Gone));

        var result = await CreateTask(new OldProvider()).Execute(Context());

        result.ShouldBeOfType<ServiceTaskFailedResult>();
        await _api.DidNotReceiveWithAnyArgs()
            .CreateDialog(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Execute_WhenReplacementStateIsIncomplete_DoesNotCreateAnotherDialog()
    {
        _instance.DataValues["dialog.replacement.id"] = Guid.NewGuid().ToString();

        (
            await CreateTask(new Provider()).Execute(Context())
        ).ShouldBeOfType<ServiceTaskFailedResult>();

        await _api.DidNotReceiveWithAnyArgs()
            .CreateDialog(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Execute_WhenReservationIsNotPersisted_DoesNotCreateDialog()
    {
        _api.GetDialog(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => Response<Dialog>(HttpStatusCode.Gone));
        _storage
            .UpdateDataValues(
                Arg.Any<Instance>(),
                Arg.Any<Dictionary<string, string?>>(),
                Arg.Any<StorageAuthenticationMethod?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(new Instance { DataValues = new Dictionary<string, string>() });

        (
            await CreateTask(new Provider()).Execute(Context())
        ).ShouldBeOfType<ServiceTaskFailedResult>();

        await _api.DidNotReceiveWithAnyArgs()
            .CreateDialog(default!, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Execute_WhenParentIsAvailable_PatchesParentWithoutCreatingDialog()
    {
        _api.GetDialog(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => Response(HttpStatusCode.OK, new Dialog { Revision = Guid.NewGuid() }));
        _api.PatchDialog(
                Arg.Any<Guid>(),
                Arg.Any<IEnumerable<JsonPatchOperation>>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Response(HttpStatusCode.NoContent));

        (
            await CreateTask(new Provider()).Execute(Context())
        ).ShouldBeOfType<ServiceTaskSuccessResult>();

        _patchProvider.DialogIds.ShouldBe([_parent]);
        await _api.DidNotReceiveWithAnyArgs()
            .CreateDialog(default!, TestContext.Current.CancellationToken);
        _instance.DataValues["dialog.id"].ShouldBe(_parent.ToString());
    }

    [Fact]
    public async Task Execute_WhenReplacementPatchFails_RetryUsesReservedDialogAndTransmission()
    {
        _api.GetDialog(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call =>
                call.ArgAt<Guid>(0) == _parent
                    ? Response<Dialog>(HttpStatusCode.Gone)
                    : Response(
                        HttpStatusCode.OK,
                        new Dialog
                        {
                            Revision = Guid.NewGuid(),
                            Party = "party",
                            ServiceResource = "resource",
                        }
                    )
            );
        var created = Response(HttpStatusCode.Created, "created");
        var conflict = Response<string>(HttpStatusCode.Conflict);
        var forbidden = Response(HttpStatusCode.Forbidden);
        var patched = Response(HttpStatusCode.NoContent);
        _api.CreateDialog(Arg.Any<CreateDialog>(), Arg.Any<CancellationToken>())
            .Returns(created, conflict);
        _api.PatchDialog(
                Arg.Any<Guid>(),
                Arg.Any<IEnumerable<JsonPatchOperation>>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(forbidden, patched);
        var task = CreateTask(new Provider());

        (await task.Execute(Context())).ShouldBeOfType<ServiceTaskFailedResult>();
        (await task.Execute(Context())).ShouldBeOfType<ServiceTaskSuccessResult>();

        _patchProvider.DialogIds.Skip(1).Distinct().Count().ShouldBe(1);
        _patchProvider.TransmissionIds.Skip(1).Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public async Task Execute_WhenReplacementTransmissionAlreadyExists_DoesNotPatchAgain()
    {
        var dialogId = Guid.NewGuid();
        var transmissionId = Guid.NewGuid();
        _instance.DataValues["dialog.replacement.id"] = dialogId.ToString();
        _instance.DataValues["dialog.replacement.transmission.id"] = transmissionId.ToString();
        _api.CreateDialog(Arg.Any<CreateDialog>(), Arg.Any<CancellationToken>())
            .Returns(_ => Response<string>(HttpStatusCode.Conflict));
        _api.GetDialog(dialogId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
                Response(
                    HttpStatusCode.OK,
                    new Dialog
                    {
                        Party = "party",
                        ServiceResource = "resource",
                        Transmissions = [new DialogTransmission { Id = transmissionId }],
                    }
                )
            );
        _api.GetDialogTransmission(dialogId, transmissionId, Arg.Any<CancellationToken>())
            .Returns(_ => Response(HttpStatusCode.OK, new DialogTransmissionDetails()));

        (
            await CreateTask(new Provider()).Execute(Context())
        ).ShouldBeOfType<ServiceTaskSuccessResult>();

        await _api.DidNotReceiveWithAnyArgs()
            .PatchDialog(default, default!, default, TestContext.Current.CancellationToken);
        _instance.DataValues["dialog.id"].ShouldBe(dialogId.ToString());
    }

    [Fact]
    public async Task Execute_WhenTransmissionLookupFails_DoesNotPatch()
    {
        var dialogId = Guid.NewGuid();
        var transmissionId = Guid.NewGuid();
        _instance.DataValues["dialog.replacement.id"] = dialogId.ToString();
        _instance.DataValues["dialog.replacement.transmission.id"] = transmissionId.ToString();
        _api.GetDialogTransmission(dialogId, transmissionId, Arg.Any<CancellationToken>())
            .Returns(_ => Response<DialogTransmissionDetails>(HttpStatusCode.Forbidden));

        (
            await CreateTask(new Provider()).Execute(Context())
        ).ShouldBeOfType<ServiceTaskFailedResult>();

        await _api.DidNotReceiveWithAnyArgs()
            .PatchDialog(default, default!, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Execute_WhenCreateConflictsButReservedDialogIsMissing_Aborts()
    {
        var dialogId = Guid.NewGuid();
        _instance.DataValues["dialog.replacement.id"] = dialogId.ToString();
        _instance.DataValues["dialog.replacement.transmission.id"] = Guid.NewGuid().ToString();
        _api.CreateDialog(Arg.Any<CreateDialog>(), Arg.Any<CancellationToken>())
            .Returns(_ => Response<string>(HttpStatusCode.Conflict));
        _api.GetDialog(dialogId, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => Response<Dialog>(HttpStatusCode.NotFound));

        (
            await CreateTask(new Provider()).Execute(Context())
        ).ShouldBeOfType<ServiceTaskFailedResult>();

        await _api.DidNotReceiveWithAnyArgs()
            .PatchDialog(default, default!, default, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Execute_WhenPatchReturnsGone_UsesDialogportenHttpContract()
    {
        var handler = new DialogHandler(_parent, Guid.Parse(_instance.Id.Split('/')[1]));
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://example.test") };
        _client.V1.Returns(RestService.For<IServiceownerApi>(http));

        (
            await CreateTask(new Provider()).Execute(Context())
        ).ShouldBeOfType<ServiceTaskSuccessResult>();

        handler.CreatedId.ShouldNotBeNull();
        handler.PatchedIds.ShouldBe([_parent, handler.CreatedId.Value]);
        _instance.DataValues["dialog.id"].ShouldBe(handler.CreatedId.ToString());
    }

    private Instance Persist(Dictionary<string, string?> values)
    {
        foreach (var (key, value) in values)
        {
            _instance.DataValues[key] = value!;
        }
        return _instance;
    }

    private ServiceTaskContext Context() => new() { InstanceDataMutator = _mutator };

    private UpdateDialogTask<Model> CreateTask(IUpdateDialogProvider<Model> provider) =>
        new(
            _client,
            _environment,
            _storage,
            _org,
            provider,
            _patchProvider,
            NullLogger<UpdateDialogTask<Model>>.Instance
        );

    private static IApiResponse<T> Response<T>(HttpStatusCode status, T? content = default)
    {
        var response = Substitute.For<IApiResponse<T>>();
        response.StatusCode.Returns(status);
        response.IsSuccessful.Returns((int)status is >= 200 and < 300);
        response.Content.Returns(content!);
        return response;
    }

    private static IApiResponse Response(HttpStatusCode status)
    {
        var response = Substitute.For<IApiResponse>();
        response.StatusCode.Returns(status);
        response.IsSuccessful.Returns((int)status is >= 200 and < 300);
        return response;
    }

    public sealed class Model;

    private sealed class Provider : IUpdateDialogProvider<Model>, IReplacementDialogProvider<Model>
    {
        public DialogResolution Resolve(Model model, Guid dialogId) =>
            new DialogResolution.ReuseExisting("original");

        public CreateDialog CreateReplacement(Model model, Guid dialogId) =>
            new()
            {
                Id = dialogId,
                Party = "party",
                ServiceResource = "resource",
            };
    }

    private sealed class OldProvider : IUpdateDialogProvider<Model>
    {
        public DialogResolution Resolve(Model model, Guid dialogId) =>
            new DialogResolution.ReuseExisting("original");
    }

    private sealed class PatchProvider : IPatchOperationsProvider
    {
        public List<Guid> DialogIds { get; } = [];
        public List<Guid> TransmissionIds { get; } = [];

        public List<JsonPatchOperation> GetPatchOperations(
            IWebHostEnvironment webHostEnvironment,
            Guid dialogId,
            Guid transmissionId,
            string senderActorId,
            string receiptUrl,
            Guid instanceGuid,
            int instanceOwnerPartyId,
            string baseUrl
        )
        {
            DialogIds.Add(dialogId);
            TransmissionIds.Add(transmissionId);
            return [];
        }
    }

    private sealed class DialogHandler(Guid parent, Guid instanceId) : HttpMessageHandler
    {
        public Guid? CreatedId { get; private set; }
        public List<Guid> PatchedIds { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.EndsWith("/dialoglookup", StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.OK, $$"""{"dialogId":"{{parent}}"}""", request);
            }

            if (request.Method == HttpMethod.Post)
            {
                using var document = System.Text.Json.JsonDocument.Parse(
                    await request.Content!.ReadAsStringAsync(cancellationToken)
                );
                CreatedId = document.RootElement.GetProperty("id").GetGuid();
                document
                    .RootElement.GetProperty("idempotentKey")
                    .GetString()
                    .ShouldBe(instanceId.ToString());
                return Json(HttpStatusCode.Created, "\"created\"", request);
            }

            var id = Guid.Parse(path.Split('/').Last());
            if (request.Method == HttpMethod.Get)
            {
                return Json(
                    HttpStatusCode.OK,
                    $$"""{"revision":"{{Guid.NewGuid()}}","transmissions":[]}""",
                    request
                );
            }

            PatchedIds.Add(id);
            return Json(
                id == parent ? HttpStatusCode.Gone : HttpStatusCode.NoContent,
                "{}",
                request
            );
        }

        private static HttpResponseMessage Json(
            HttpStatusCode status,
            string body,
            HttpRequestMessage request
        ) =>
            new(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
    }
}
