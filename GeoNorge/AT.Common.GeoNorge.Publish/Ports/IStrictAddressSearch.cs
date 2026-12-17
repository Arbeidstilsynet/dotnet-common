using System.Text.Json;
using Arbeidstilsynet.Common.GeoNorge.Adresser.Models;
using Microsoft.Kiota.Abstractions;
using SokQueryParameters = Arbeidstilsynet.Common.GeoNorge.Adresser.Sok.SokRequestBuilder.SokRequestBuilderGetQueryParameters;

namespace Arbeidstilsynet.Common.GeoNorge.Ports;

/// <summary>
/// Searches for addresses without treating request failures as missing results.
/// </summary>
public interface IStrictAddressSearch
{
    /// <summary>
    /// Searches the GeoNorge "/sok" endpoint for matching addresses.
    /// </summary>
    /// <param name="queryParameters">The generated query parameters containing search terms and filters.</param>
    /// <remarks>The output coordinate system defaults to EPSG:4326 (WGS84) when omitted.</remarks>
    /// <returns>The generated <see cref="OutputAdresseList"/> with an empty address list when no addresses match.</returns>
    /// <exception cref="ApiException">GeoNorge returned an unsuccessful HTTP response. See <see cref="ApiException.ResponseStatusCode"/>.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed at the transport layer.</exception>
    /// <exception cref="JsonException">The response JSON could not be parsed.</exception>
    /// <exception cref="InvalidDataException">The response did not contain an address list.</exception>
    Task<OutputAdresseList> SearchAddressesOrThrow(SokQueryParameters queryParameters);
}
