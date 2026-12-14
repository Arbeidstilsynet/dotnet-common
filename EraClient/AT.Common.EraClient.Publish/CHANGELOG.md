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

## 2.3.7

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.3.6

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.3.5

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.3.4

### Fixed

- Standardized NuGet metadata with Arbeidstilsynet as author, an MIT license expression, an embedded icon and Git repository details.
- Added a package description for the external ERA API client.

## 2.3.3

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.3.2

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.3.1

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.3.0

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.2.3

### Changed

- chore: moved package to nuget.org

## 2.2.2

### Changed

- feat: use default web json serializer options with support for converting enums to string values

## 2.2.1

### Added

- feat: enhance godkjenningstatus response model with enum values
- feat: supprt for asbest behandlingsstatus endpoint

## 2.2.0

### Added

- feat: support for asbest godkjenningstatus endpoint

## 2.1.0

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.0.0

### Changed

- changed(deps): Major dotnet updated (v10)

## 1.2.0

### Changed

- fix(deps): use correct version range to only support Microsoft version 8.* packages

## 1.1.1

### Changed

- chore(renovate): all non major update

## 1.1.0

### Fixed

- fix: resolve URL based on HTTP context to support requests towards valid

## 1.0.0

### Added

- feat: Altinn extensions methods which can be used to reduce code duplication in our altinn projects

### Changed

- refactor: applied updated project structure to project (based on `dotnet new common-package` v1.0.0)

### Fixed

- fix: ERA endpoints require a `User-Agent` header by convention (WAF)
- fix: Updated asbest BaseURL
- fix: Retrieve the base url in runtime, since we are using a "cookie hack" to determine if we should talk to our verifi or valid environment.

## 0.0.1

### Added

- feat: Implemented AuthenticationClient which can be used to retrive an access token by providing client credentials (oauth2). The access token works for all EraClients.
- feat: Implemented EraAsbestClient to send requests to our internal asbest endpoints. Currently we support to retrieve `meldinger` for an organization as well as the status of an application (søknad).
