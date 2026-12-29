using System.Net;
using System.Text;
using System.Text.Json;
using System.Web;
using Arbeidstilsynet.Common.GeoNorge.Adresser;
using Arbeidstilsynet.Common.GeoNorge.Adresser.Models;
using Arbeidstilsynet.Common.GeoNorge.DependencyInjection;
using Arbeidstilsynet.Common.GeoNorge.Implementation;
using Microsoft.Extensions.Logging;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Serialization;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using PunktsokQueryParameters = Arbeidstilsynet.Common.GeoNorge.Adresser.Punktsok.PunktsokRequestBuilder.PunktsokRequestBuilderGetQueryParameters;
using SokQueryParameters = Arbeidstilsynet.Common.GeoNorge.Adresser.Sok.SokRequestBuilder.SokRequestBuilderGetQueryParameters;

namespace Arbeidstilsynet.Common.GeoNorge.Test.Unit;

public class AddressSearchClientUnitTests
{
    private readonly IRequestAdapter _requestAdapter = Substitute.For<IRequestAdapter>();
    private readonly OutputAdresseList _adresseList = new();
    private readonly OutputGeoPointList _geoPointList = new();
    private readonly AddressSearchClient _sut;

    public AddressSearchClientUnitTests()
    {
        _requestAdapter.BaseUrl = "https://ws.geonorge.no/adresser/v1";
        _requestAdapter
            .SendAsync(
                Arg.Any<RequestInformation>(),
                Arg.Any<ParsableFactory<OutputAdresseList>>(),
                Arg.Any<Dictionary<string, ParsableFactory<IParsable>>?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_adresseList);
        _requestAdapter
            .SendAsync(
                Arg.Any<RequestInformation>(),
                Arg.Any<ParsableFactory<OutputGeoPointList>>(),
                Arg.Any<Dictionary<string, ParsableFactory<IParsable>>?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_geoPointList);

        _sut = new AddressSearchClient(
            new AdresserClient(_requestAdapter),
            Substitute.For<ILogger<AddressSearchClient>>()
        );
    }

    [Fact]
    public async Task SearchAddresses_ReturnsResultFromClient()
    {
        // Act
        var result = await _sut.SearchAddresses(new SokQueryParameters { Sok = "Testveien" });

        // Assert
        result.ShouldBe(_adresseList);
    }

    [Fact]
    public async Task SearchAddresses_KoordsysNotSpecified_DefaultsUtkoordsysTo4326()
    {
        // Arrange
        var query = new SokQueryParameters { Sok = "Testveien" };

        // Act
        await _sut.SearchAddresses(query);

        // Assert
        query.Utkoordsys.ShouldBe(4326);
    }

    [Fact]
    public async Task SearchAddresses_UtkoordsysSpecified_KeepsCallerValue()
    {
        // Arrange
        var query = new SokQueryParameters { Sok = "Testveien", Utkoordsys = 25833 };

        // Act
        await _sut.SearchAddresses(query);

        // Assert
        query.Utkoordsys.ShouldBe(25833);
    }

    [Fact]
    public async Task SearchAddresses_HttpRequestException_ReturnsNull()
    {
        ThrowOnAdresseListRequest(new HttpRequestException());

        var result = await _sut.SearchAddresses(new SokQueryParameters { Sok = "Testveien" });

        result.ShouldBeNull();
    }

    [Fact]
    public async Task SearchAddresses_ApiException_ReturnsNull()
    {
        ThrowOnAdresseListRequest(new ApiException());

        var result = await _sut.SearchAddresses(new SokQueryParameters { Sok = "Testveien" });

        result.ShouldBeNull();
    }

    [Fact]
    public async Task SearchAddresses_WrappedJsonException_PropagatesOriginalFailure()
    {
        var failure = new JsonException();
        ThrowOnAdresseListRequest(new ApiException("Invalid JSON", failure));

        var exception = await Should.ThrowAsync<JsonException>(() =>
            _sut.SearchAddresses(new SokQueryParameters { Sok = "Testveien" })
        );

        exception.ShouldBeSameAs(failure);
    }

    [Fact]
    public async Task SearchAddressesOrThrow_HttpRequestException_PropagatesOriginalFailure()
    {
        var failure = new HttpRequestException();
        ThrowOnAdresseListRequest(failure);

        var exception = await Should.ThrowAsync<HttpRequestException>(() =>
            _sut.SearchAddressesOrThrow(new SokQueryParameters { Sok = "Testveien" })
        );

        exception.ShouldBeSameAs(failure);
    }

    [Fact]
    public async Task SearchAddressesOrThrow_Http200WithEmptyAddressList_ReturnsNoMatches()
    {
        var result = await SearchWithResponse(HttpStatusCode.OK, """{"adresser":[]}""");

        result.Adresser.ShouldNotBeNull().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task SearchAddressesOrThrow_HttpFailure_PreservesStatusCode(
        HttpStatusCode statusCode
    )
    {
        var exception = await Should.ThrowAsync<ApiException>(() =>
            SearchWithResponse(statusCode, "Ingen s\u00f8keparametere oppgitt.", "text/plain")
        );

        exception.ResponseStatusCode.ShouldBe((int)statusCode);
    }

    [Fact]
    public async Task SearchAddressesOrThrow_MalformedJson_ThrowsJsonException()
    {
        await Should.ThrowAsync<JsonException>(() => SearchWithResponse(HttpStatusCode.OK, "{"));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.NoContent, "")]
    public async Task SearchAddressesOrThrow_MissingAddressList_ThrowsInvalidDataException(
        HttpStatusCode statusCode,
        string body
    )
    {
        await Should.ThrowAsync<InvalidDataException>(() => SearchWithResponse(statusCode, body));
    }

    [Fact]
    public async Task SearchAddressesByPoint_ReturnsResultFromClient()
    {
        // Act
        var result = await _sut.SearchAddressesByPoint(NewPointQuery());

        // Assert
        result.ShouldBe(_geoPointList);
    }

    [Fact]
    public async Task SearchAddressesByPoint_KoordsysNotSpecified_DefaultsKoordsysAndUtkoordsysTo4326()
    {
        // Arrange
        var query = NewPointQuery();

        // Act
        await _sut.SearchAddressesByPoint(query);

        // Assert
        query.Koordsys.ShouldBe(4326);
        query.Utkoordsys.ShouldBe(4326);
    }

    [Fact]
    public async Task SearchAddressesByPoint_KoordsysSpecified_KeepsCallerValues()
    {
        // Arrange
        var query = NewPointQuery();
        query.Koordsys = 25833;
        query.Utkoordsys = 25833;

        // Act
        await _sut.SearchAddressesByPoint(query);

        // Assert
        query.Koordsys.ShouldBe(25833);
        query.Utkoordsys.ShouldBe(25833);
    }

    [Fact]
    public async Task SearchAddressesByPoint_IndependentKoordsysAndUtkoordsys_SerializesBothAndReadsResponseEpsg()
    {
        const string body = """
            {
              "adresser": [
                {
                  "adressetekst": "Karl Johans gate 1",
                  "kommunenummer": "0301",
                  "representasjonspunkt": {
                    "epsg": "EPSG:4258",
                    "lat": 59.9139,
                    "lon": 10.7522
                  }
                }
              ]
            }
            """;
        var handler = new CapturingStubHandler(HttpStatusCode.OK, body, "application/json");
        using var httpClient = new HttpClient(handler);
        var factory = Substitute.For<IHttpClientFactory>();
        factory
            .CreateClient(DependencyInjectionExtensions.AdresserHttpClientName)
            .Returns(httpClient);
        using var adapter = new AdresserRequestAdapter(factory);
        var client = new AddressSearchClient(
            new AdresserClient(adapter),
            Substitute.For<ILogger<AddressSearchClient>>()
        );

        var result = await client.SearchAddressesByPoint(
            new PunktsokQueryParameters
            {
                Lat = 6650000f,
                Lon = 262000f,
                Radius = 200,
                Koordsys = 25833,
                Utkoordsys = 4258,
            }
        );

        var uri = handler.RequestUri.ShouldNotBeNull();
        uri.GetLeftPart(UriPartial.Path).ShouldBe("https://ws.geonorge.no/adresser/v1/punktsok");
        var parameters = HttpUtility.ParseQueryString(uri.Query);
        parameters["koordsys"].ShouldBe("25833");
        parameters["utkoordsys"].ShouldBe("4258");
        var point = result
            .ShouldNotBeNull()
            .Adresser.ShouldNotBeNull()
            .ShouldHaveSingleItem()
            .Representasjonspunkt.ShouldNotBeNull();
        point.Epsg.ShouldBe("EPSG:4258");
    }

    [Fact]
    public async Task SearchAddressesByPoint_HttpRequestException_ReturnsNull()
    {
        // Arrange
        ThrowOnGeoPointListRequest(new HttpRequestException());

        // Act
        var result = await _sut.SearchAddressesByPoint(NewPointQuery());

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task SearchAddressesByPoint_ApiException_ReturnsNull()
    {
        // Arrange
        ThrowOnGeoPointListRequest(new ApiException());

        // Act
        var result = await _sut.SearchAddressesByPoint(NewPointQuery());

        // Assert
        result.ShouldBeNull();
    }

    private static PunktsokQueryParameters NewPointQuery() =>
        new()
        {
            Lat = 60.0f,
            Lon = 10.0f,
            Radius = 1000,
        };

    private static async Task<OutputAdresseList> SearchWithResponse(
        HttpStatusCode statusCode,
        string body,
        string mediaType = "application/json"
    )
    {
        using var httpClient = new HttpClient(new StubHandler(statusCode, body, mediaType));
        var factory = Substitute.For<IHttpClientFactory>();
        factory
            .CreateClient(DependencyInjectionExtensions.AdresserHttpClientName)
            .Returns(httpClient);
        using var adapter = new AdresserRequestAdapter(factory);
        var client = new AddressSearchClient(
            new AdresserClient(adapter),
            Substitute.For<ILogger<AddressSearchClient>>()
        );

        return await client.SearchAddressesOrThrow(
            new SokQueryParameters { Sok = "()", Fuzzy = true }
        );
    }

    private sealed class StubHandler(HttpStatusCode statusCode, string body, string mediaType)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent(body, Encoding.UTF8, mediaType),
                }
            );
    }

    private sealed class CapturingStubHandler(
        HttpStatusCode statusCode,
        string body,
        string mediaType
    ) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(
                new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent(body, Encoding.UTF8, mediaType),
                }
            );
        }
    }

    private void ThrowOnAdresseListRequest(Exception exception) =>
        _requestAdapter
            .SendAsync(
                Arg.Any<RequestInformation>(),
                Arg.Any<ParsableFactory<OutputAdresseList>>(),
                Arg.Any<Dictionary<string, ParsableFactory<IParsable>>?>(),
                Arg.Any<CancellationToken>()
            )
            .ThrowsAsync(exception);

    private void ThrowOnGeoPointListRequest(Exception exception) =>
        _requestAdapter
            .SendAsync(
                Arg.Any<RequestInformation>(),
                Arg.Any<ParsableFactory<OutputGeoPointList>>(),
                Arg.Any<Dictionary<string, ParsableFactory<IParsable>>?>(),
                Arg.Any<CancellationToken>()
            )
            .ThrowsAsync(exception);
}
