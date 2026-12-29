using Arbeidstilsynet.Common.GeoNorge.Eiendom.Models;
using GeokodingQueryParameters = Arbeidstilsynet.Common.GeoNorge.Eiendom.Geokoding.GeokodingRequestBuilder.GeokodingRequestBuilderGetQueryParameters;
using PunktQueryParameters = Arbeidstilsynet.Common.GeoNorge.Eiendom.Punkt.PunktRequestBuilder.PunktRequestBuilderGetQueryParameters;

namespace Arbeidstilsynet.Common.GeoNorge.Ports;

/// <summary>
/// Searches Kartverket cadastral property locations independently of registered addresses.
/// </summary>
public interface IPropertySearch
{
    /// <summary>
    /// Implements "/geokoding" for a cadastral number or its municipality, farm and usage components.
    /// </summary>
    /// <param name="queryParameters">The generated query parameters identifying the property.</param>
    /// <remarks>
    /// Output coordinates default to EPSG:4326 (WGS84) when <c>utkoordsys</c> is omitted.
    /// In WGS84, point coordinates are ordered longitude, latitude.
    /// Interpret coordinates in other requested systems according to their CRS;
    /// for example, EPSG:25833 uses easting, northing.
    /// All matching parcels are returned without selecting a main parcel or an incident location.
    /// Setting <c>omrade</c> to true requests area geometries instead of representative points.
    /// Coordinates retain the generated, untyped GeoJSON representation.
    /// </remarks>
    /// <returns>
    /// The generated GeoJSON feature collection, including an empty collection for a successful
    /// search without matches, or null if the request failed. Network and API failures are logged;
    /// unexpected exceptions propagate.
    /// </returns>
    Task<GeoKodingRespons?> SearchProperties(GeokodingQueryParameters queryParameters);

    /// <summary>
    /// Implements "/punkt" to find cadastral parcels near a geographic point.
    /// </summary>
    /// <param name="queryParameters">The generated query parameters specifying coordinates, search radius, and optional input/output CRS.</param>
    /// <remarks>
    /// Input coordinates (<c>koordsys</c>) and output representative-point coordinates (<c>utkoordsys</c>)
    /// independently default to EPSG:4326 (WGS84) when omitted, while preserving any caller-supplied SRID
    /// (for example, EPSG:25833 or EPSG:4258). Each returned parcel's <c>Representasjonspunkt.Koordsys</c>
    /// reflects the SRID reported by Kartverket in the response.
    /// </remarks>
    /// <returns>
    /// The generated point-lookup response containing matching parcels and paging metadata,
    /// or null if the request failed. Network and API failures are logged; unexpected exceptions propagate.
    /// </returns>
    Task<PunktRespons?> SearchPropertiesByPoint(PunktQueryParameters queryParameters);
}
