using Arbeidstilsynet.Common.Altinn.DependencyInjection;

namespace Arbeidstilsynet.Common.Altinn.Ports.Configuration;

/// <summary>
/// Exposes the Altinn target and URLs resolved during registration, so that applications can build
/// links to Altinn (for example to an Altinn app) consistent with the instance their clients call.
/// </summary>
/// <remarks>
/// Registered by <c>AddAltinn</c>. The values follow the same resolution rules as the clients,
/// including <see cref="AltinnConfiguration.Environment"/> and <see cref="AltinnUrlOverrides.AppBaseUrl"/>.
/// </remarks>
public interface IAltinnUrlProvider
{
    /// <summary>
    /// The Altinn instance the application targets.
    /// </summary>
    AltinnEnvironment Environment { get; }

    /// <summary>
    /// The base URL for Altinn applications, e.g. <c>https://dat.apps.altinn.no/</c>.
    /// </summary>
    Uri AppBaseUrl { get; }

    /// <summary>
    /// The root URL of an Altinn app owned by the configured organization, e.g.
    /// <c>https://dat.apps.altinn.no/dat/my-app/</c>. Always ends with a slash, so relative paths
    /// can be resolved against it with <see cref="Uri(Uri, string)"/>.
    /// </summary>
    /// <param name="appId">The app name, without the organization prefix.</param>
    Uri GetAppUrl(string appId);
}
