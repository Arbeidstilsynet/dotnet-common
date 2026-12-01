using Arbeidstilsynet.Common.Altinn.DependencyInjection;
using Arbeidstilsynet.Common.Altinn.Ports.Configuration;

namespace Arbeidstilsynet.Common.Altinn.Implementation.Configuration;

internal class AltinnUrlProvider(AltinnResolution resolution, string orgId) : IAltinnUrlProvider
{
    public AltinnEnvironment Environment => resolution.Target;

    public Uri AppBaseUrl => resolution.Urls.AppBaseUrl;

    public Uri GetAppUrl(string appId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appId);

        var baseUrl = AppBaseUrl.ToString().TrimEnd('/');
        return new Uri(
            $"{baseUrl}/{Uri.EscapeDataString(orgId)}/{Uri.EscapeDataString(appId.Trim('/'))}/"
        );
    }
}
