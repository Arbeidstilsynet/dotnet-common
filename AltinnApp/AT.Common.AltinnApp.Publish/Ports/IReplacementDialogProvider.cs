using Altinn.ApiClients.Dialogporten.ServiceOwner.Features.V1;

namespace Arbeidstilsynet.Common.AltinnApp.Ports;

/// <summary>Provides a replacement when the parent dialog has been deleted.</summary>
/// <typeparam name="TDataModel">The submitted form model.</typeparam>
public interface IReplacementDialogProvider<TDataModel>
    where TDataModel : class
{
    /// <summary>Creates a request using the supplied dialog id.</summary>
    CreateDialog CreateReplacement(TDataModel model, Guid dialogId);
}
