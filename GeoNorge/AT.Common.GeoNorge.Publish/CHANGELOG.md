# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added <!-- for new features. -->

### Changed <!--  for changes in existing functionality. -->

### Deprecated <!--  for soon-to-be removed features. -->

### Removed <!-- for now removed features. -->

### Fixed <!-- for any bug fixes. -->

### Security <!-- in case of vulnerabilities. -->

## 4.3.0

### Added

- Exposed Kartverket's `GET /punkt` cadastral nearby-property lookup on `EiendomClient.Punkt` and `IPropertySearch.SearchPropertiesByPoint`, including independent `Koordsys` (input SRID) and `Utkoordsys` (output SRID) parameters (defaulting omitted values to EPSG:4326 while preserving caller-supplied SRIDs) and `Representasjonspunkt.Koordsys` in returned parcel entries.
- Documented and verified per-endpoint point-lookup CRS handling across `adresser/v1/punktsok`, `kommuneinfo/v1/punkt`, and `eiendom/v1/punkt`.

## 4.2.0

### Added

- Opt-in `IStrictAddressSearch.SearchAddressesOrThrow` distinguishes no matches from HTTP, transport, and invalid-response failures. The existing `IAddressSearch` contract and extensions are unchanged.

## 4.1.6

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 4.1.5

### Changed

- changed(deps): Applied minor and patch updates to dependencies

### Fixed

- Malformed GeoNorge responses still throw `JsonException` with Kiota 2.1.3+, which wraps parse failures in `ApiException`; the search clients would otherwise log them as request failures and return `null`.

## 4.1.4

### Fixed

- `GeokodingProperties.Lokalid` is now `long?` instead of `int?`. Kartverket matrikkel identifiers exceed `Int32.MaxValue` (e.g. Vestvågøy 40/506 has `lokalid` 6416745304), which made `IPropertySearch.SearchProperties` throw a `JsonException` while deserializing the response.
  - This is released as a patch because the previous `int?` type could not represent real Kartverket data. Code that reads `Lokalid` into an `int` must be updated and recompiled.

## 4.1.3

- chore: update readme to reference `pnpm` for scripts

## 4.1.2

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 4.1.1

### Fixed

- Standardized NuGet metadata with Arbeidstilsynet as author, an MIT license expression, an embedded icon and Git repository details.

## 4.1.0

### Added

- Added `IPropertySearch` and the Kiota-generated `EiendomClient` for cadastral property-location searches through Kartverket's `/geokoding` endpoint, including properties without registered addresses.
- Property searches preserve all matching parcels and their GeoJSON geometries, default output coordinates to EPSG:4326, and support optional area geometries.
- Added independent `GeoNorgeConfig.PropertyBaseUrl` configuration and dependency injection registration with anonymous authentication and standard HTTP resilience.

## 4.0.1

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 4.0.0

### Changed

- **BREAKING**: Replaced the hand-written GeoNorge HTTP client implementations with [Kiota](https://learn.microsoft.com/openapi/kiota/)-generated clients (`AdresserClient` and `KommuneInfoClient`), generated from the official OpenAPI specifications. The `IAddressSearch` and `IFylkeKommuneApi` ports and their extensions now accept and expose the generated models directly instead of the package's own domain models. The generated `AdresserClient` and `KommuneInfoClient` are also registered by `AddGeoNorge` (following the Saksarkiv pattern) so consumers can adapt the raw GeoNorge API surface locally.
- The `UseApproximateSvalbardAndJanMayen` option is preserved and now supplements the generated models with synthetic entries for Svalbard and Jan Mayen.
- `IAddressSearch` defaults the coordinate system to EPSG:4326 (WGS84) when it is not specified on the query parameters, instead of the GeoNorge API default of EPSG:4258. Callers can still override this by setting the values explicitly.

### Removed

- **BREAKING**: Removed the hand-written GeoNorge domain models (both response and request models) and the unused `UriExtensions` helper. Consumers should use the generated Kiota models and query parameter types exposed through the ports and extensions.

## 3.1.1

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 3.1.0

### Added

- Added `UseApproximateSvalbardAndJanMayen` option to `GeoNorgeConfig`. When enabled, registers a
  decorator around `IFylkeKommuneApi` that supplements GeoNorge data with synthetic entries for
  Svalbard (fylke `21`, kommune `2100`) and Jan Mayen (fylke `22`, kommune `2211`), which are not
  included in the GeoNorge API.
  - `GetFylker` and `GetKommuner` append the synthetic entries if not already present.
  - `GetFylkerFullInfo` appends full info entries for both territories.
  - `GetFylkeByNumber` and `GetKommuneByNumber` return synthetic data for the known numbers without
    hitting the GeoNorge API.
  - `GetKommuneByPoint` short-circuits for WGS84/ETRS89 coordinates falling within approximate
    bounding boxes for Svalbard (including Bjørnøya and Hopen) and Jan Mayen.

## 3.0.0

### Removed

- **BREAKING**: Removed dependency on `Arbeidstilsynet.Common.AspNetCore.Extensions`

## 2.2.2

### Added

- feat(search): Added missing query parameters `gardsbruksnummer` and `bruksnummer` to `TextSearchQuery`
- chore: add dotnet8 as targetframework to make it backwards compatible

## 2.2.1

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.2.0

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.1.1

### Changed

- chore: moved package to nuget.org

## 2.1.0

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.0.1

### Changed

- changed(deps): Updated internal package referances (remove prerelease version)

## 2.0.0

### Changed

- changed(deps): Major dotnet updated (v10)

## 1.1.0

### Changed

- fix(deps): use correct version range to only support Microsoft version 8.* packages

## 1.0.1

### Changed

- chore(renovate): all non major update

## 1.0.0

### Added

- Added support for parts of the [kommuneinfo API](https://ws.geonorge.no/kommuneinfo/v1/)
  - `/fylker`
  - `/fylker/{fylkesnummer}`
  - `/kommuner`
  - `/kommuner/{kommunenummer}`
  - `/punkt` - for getting a kommune and fylke at a specific coordinate
  - `/fylkerkommuner` - for details on all fylker (and kommuner) in Norway

## 0.0.2

### Fixed

- Replaced a query parameter handling with the implementation from AspNetCore.Extensions

## 0.0.1

### Added

- Added implementation of the [GeoNorge API](https://ws.geonorge.no/adresser/v1).
  - `/sok` with pagination
  - `/punktsok` with pagination
- Added extension methods for common access patterns
  - `GetClosestAddress` for getting the closest address returned from `/punktsok`
  - `QuickSearchLocation` for getting the first hit returned from `/sok`
