using Arbeidstilsynet.Common.GeoNorge.Adresser;
using Arbeidstilsynet.Common.GeoNorge.DependencyInjection;
using Arbeidstilsynet.Common.GeoNorge.Eiendom;
using Arbeidstilsynet.Common.GeoNorge.Implementation;
using Arbeidstilsynet.Common.GeoNorge.KommuneInfo;
using Arbeidstilsynet.Common.GeoNorge.Ports;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Arbeidstilsynet.Common.GeoNorge.Test.Unit;

public class DependencyInjectionExtensionsTests
{
    [Fact]
    public void AddGeoNorge_RegistersAdresserClient()
    {
        using var scope = BuildScope();

        scope.ServiceProvider.GetService<AdresserClient>().ShouldNotBeNull();
    }

    [Fact]
    public void AddGeoNorge_RegistersKommuneInfoClient()
    {
        using var scope = BuildScope();

        scope.ServiceProvider.GetService<KommuneInfoClient>().ShouldNotBeNull();
    }

    [Fact]
    public void AddGeoNorge_RegistersEiendomClientAndPropertySearchPort()
    {
        using var scope = BuildScope();

        scope.ServiceProvider.GetRequiredService<EiendomClient>().ShouldNotBeNull();
        scope
            .ServiceProvider.GetRequiredService<IPropertySearch>()
            .ShouldBeOfType<PropertySearchClient>();
    }

    [Fact]
    public void AddGeoNorge_DefaultConfig_SetsCanonicalEiendomBaseUrl()
    {
        using var scope = BuildScope();

        scope.ServiceProvider.GetRequiredService<EiendomClient>();

        scope
            .ServiceProvider.GetRequiredService<EiendomRequestAdapter>()
            .BaseUrl.ShouldBe("https://api.kartverket.no/eiendom/v1");
    }

    [Theory]
    [InlineData("https://properties.example.com/")]
    [InlineData("https://properties.example.com")]
    public void AddGeoNorge_CustomPropertyBaseUrl_OnlyChangesEiendomBaseUrl(string baseUrl)
    {
        using var scope = BuildScope(new GeoNorgeConfig { PropertyBaseUrl = baseUrl });

        scope.ServiceProvider.GetRequiredService<EiendomClient>();
        scope.ServiceProvider.GetRequiredService<AdresserClient>();
        scope.ServiceProvider.GetRequiredService<KommuneInfoClient>();

        scope
            .ServiceProvider.GetRequiredService<EiendomRequestAdapter>()
            .BaseUrl.ShouldBe("https://properties.example.com/eiendom/v1");
        scope
            .ServiceProvider.GetRequiredService<AdresserRequestAdapter>()
            .BaseUrl.ShouldBe("https://ws.geonorge.no/adresser/v1");
        scope
            .ServiceProvider.GetRequiredService<KommuneInfoRequestAdapter>()
            .BaseUrl.ShouldBe("https://ws.geonorge.no/kommuneinfo/v1");
    }

    [Fact]
    public void AddGeoNorge_RegistersAddressSearchPort()
    {
        using var scope = BuildScope();

        scope.ServiceProvider.GetService<IAddressSearch>().ShouldNotBeNull();
    }

    [Fact]
    public void AddGeoNorge_RegistersStrictAddressSearchPort()
    {
        using var scope = BuildScope();

        scope
            .ServiceProvider.GetRequiredService<IStrictAddressSearch>()
            .ShouldBeOfType<AddressSearchClient>();
    }

    [Fact]
    public void AddGeoNorge_RegistersFylkeKommunePort()
    {
        using var scope = BuildScope();

        scope.ServiceProvider.GetService<IFylkeKommuneApi>().ShouldNotBeNull();
    }

    [Fact]
    public void AddGeoNorge_WithoutApproximation_DoesNotDecorateFylkeKommuneApi()
    {
        using var scope = BuildScope(
            new GeoNorgeConfig { UseApproximateSvalbardAndJanMayen = false }
        );

        scope
            .ServiceProvider.GetRequiredService<IFylkeKommuneApi>()
            .ShouldBeOfType<FylkeKommuneClient>();
    }

    [Fact]
    public void AddGeoNorge_WithApproximation_DecoratesFylkeKommuneApi()
    {
        using var scope = BuildScope(
            new GeoNorgeConfig { UseApproximateSvalbardAndJanMayen = true }
        );

        scope
            .ServiceProvider.GetRequiredService<IFylkeKommuneApi>()
            .ShouldBeOfType<ApproximateSvalbardAndJanMayenFylkeKommuneApi>();
    }

    [Fact]
    public void AddGeoNorge_DefaultConfig_SetsAdresserBaseUrlWithBasePath()
    {
        using var scope = BuildScope();

        // Resolving the client triggers the factory that sets BaseUrl on the shared adapter.
        scope.ServiceProvider.GetRequiredService<AdresserClient>();

        scope
            .ServiceProvider.GetRequiredService<AdresserRequestAdapter>()
            .BaseUrl.ShouldBe("https://ws.geonorge.no/adresser/v1");
    }

    [Fact]
    public void AddGeoNorge_DefaultConfig_SetsKommuneInfoBaseUrlWithBasePath()
    {
        using var scope = BuildScope();

        scope.ServiceProvider.GetRequiredService<KommuneInfoClient>();

        scope
            .ServiceProvider.GetRequiredService<KommuneInfoRequestAdapter>()
            .BaseUrl.ShouldBe("https://ws.geonorge.no/kommuneinfo/v1");
    }

    [Theory]
    [InlineData("https://example.com/")]
    [InlineData("https://example.com")]
    public void AddGeoNorge_CustomBaseUrl_TrimsTrailingSlashAndAppendsBasePath(string baseUrl)
    {
        using var scope = BuildScope(new GeoNorgeConfig { BaseUrl = baseUrl });

        scope.ServiceProvider.GetRequiredService<AdresserClient>();
        scope.ServiceProvider.GetRequiredService<KommuneInfoClient>();
        scope.ServiceProvider.GetRequiredService<EiendomClient>();

        scope
            .ServiceProvider.GetRequiredService<AdresserRequestAdapter>()
            .BaseUrl.ShouldBe("https://example.com/adresser/v1");
        scope
            .ServiceProvider.GetRequiredService<KommuneInfoRequestAdapter>()
            .BaseUrl.ShouldBe("https://example.com/kommuneinfo/v1");
        scope
            .ServiceProvider.GetRequiredService<EiendomRequestAdapter>()
            .BaseUrl.ShouldBe("https://api.kartverket.no/eiendom/v1");
    }

    private static IServiceScope BuildScope(GeoNorgeConfig? config = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddGeoNorge(config);

        var serviceProvider = services.BuildServiceProvider();

        return new RootDisposingServiceScope(serviceProvider);
    }

    /// <summary>
    /// Wraps a scope created from a root <see cref="ServiceProvider"/> so that disposing the scope
    /// also disposes the root provider, preventing it from leaking across the test run.
    /// </summary>
    private sealed class RootDisposingServiceScope(ServiceProvider rootProvider) : IServiceScope
    {
        private readonly IServiceScope _scope = rootProvider.CreateScope();

        public IServiceProvider ServiceProvider => _scope.ServiceProvider;

        public void Dispose()
        {
            _scope.Dispose();
            rootProvider.Dispose();
        }
    }
}
