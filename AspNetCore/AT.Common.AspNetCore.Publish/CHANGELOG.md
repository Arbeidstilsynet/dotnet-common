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

## 3.1.3

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 3.1.2

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 3.1.1

### Added

- Target `net11.0` in addition to `net10.0`, built against `Microsoft.AspNetCore.OpenApi` 11 and `Microsoft.OpenApi` 3.

### Fixed

- OpenAPI document generation in .NET 11 apps with `AddStandardAuth` enabled. The `net10.0` build was compiled against `Microsoft.OpenApi` 2, so the transformers it registers failed with `MissingMethodException` under `Microsoft.OpenApi` 3.

## 3.1.0

### Added

- `AuthConfiguration.Roles`: optional mapping from role names to Entra ID group IDs. When set, `AddStandardAuth` maps the user's `groups` claims to role claims, so `[Authorize(Roles = "...")]` and `User.IsInRole("...")` can be used. Mapping is idempotent and invalid (non-GUID) group values are ignored.
- `MapUserRoles()`: maps a `GET /user-roles` endpoint returning the configured roles the current user has (all configured roles when auth is disabled).

### Changed

- When `DangerousDisableAuth` is true, `AddStandardAuth` now makes every authorization policy succeed, including role-based, named and scheme-qualified policies and policies whose handlers explicitly fail, so they also pass in local development and tests (previously only the default policy). Authentication is skipped and `HttpContext.User` is not modified.

## 3.0.5

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 3.0.4

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 3.0.3

### Fixed

- Standardized NuGet metadata with Arbeidstilsynet as author, an MIT license expression, an embedded icon and Git repository details.

## 3.0.2

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 3.0.1

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 3.0.0

### Changed

- **BREAKING**: `UriExtensions`, `MemoryCachedHttpClient`, `CachingOptions`, and `MemoryCachingHandler` moved from `Arbeidstilsynet.Common.AspNetCore.*` namespaces to `Arbeidstilsynet.Shared.*` namespaces
- Shared utility code is now sourced from the `shared/` directory

## 2.5.2

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.5.1

### Security

- chore(deps): update dependency opentelemetry.exporter.opentelemetryprotocol to 1.15.3 [security]

## 2.5.0

### Added

- feat(auth): Added `AddStandardAuth(AuthConfiguration)` extension method for configuring Entra ID (Azure AD) JWT Bearer authentication, with a `DangerousDisableAuth` toggle for local development.
- feat(auth): Added `AuthConfiguration` record for authentication settings (`TenantId`, `ClientId`, `Scope`, `DangerousDisableAuth`).
- feat(api): Added `ConfigureStandardApi()` as a streamlined replacement for the previous `ConfigureApi()`.
- feat(api): Added `ConfigureStandardMvc()` for standalone MVC configuration (controllers, JSON options, validation filter, problem details).
- feat(api): Added `AddStandardHealthChecks()` for standalone startup health check registration.
- feat(api): Added `AddStartupChecks(StartupChecks)` to register multiple startup check groups additively, each executed in its own DI scope.
- feat(openapi): Added `AddStandardOpenApi(string appName)` with basic document info configuration.
- feat(openapi): Added `ConfigureBasicOpenApiSpec()` and `AddEntraOAuth2AndBearerSecuritySchemes()` OpenAPI document transformers.
- feat(cors): Added `CorsConfiguration` record and a new `ConfigureCors(CorsConfiguration, bool)` overload that accepts it.
- feat(api): Added `AddStandardApi(WebApplication)` middleware pipeline method that incorporates authentication, CORS, Scalar, exception handling, and health checks.

### Changed

- changed(startup): `StartupBackgroundService` now accepts multiple `StartupChecks` groups (`IEnumerable<StartupChecks>`) and runs each in its own scope.
- changed(startup): `StartupChecks` delegate signature now accepts an optional `CancellationToken` parameter.
- changed(auth): `AddAllowAllAuthorization` now logs the disabled-auth warning via the application's logging pipeline at startup instead of creating a standalone `LoggerFactory` at registration time.
- changed(api): `ConfigureStandardMvc()` now returns `IMvcBuilder` for further configuration and also configures `HttpJsonOptions` for Minimal API JSON consistency (enum-as-string, camelCase).

### Deprecated

- deprecated(api): `ConfigureApi()` — use `ConfigureStandardApi()` or register components individually instead.
- deprecated(api): `AddApi()` — use `AddStandardApi()` instead.
- deprecated(openapi): `ConfigureOpenApi()` (both overloads) — use `AddStandardOpenApi()` instead.

## 2.4.1

### Fixed

- fix(otel-config): Enhance otel config to support tracing from `ActivitySources` defined in hexarch v3.

## 2.4.0

### Added

- added(exception-handling): Added new extension method `AddExceptionMapping` to map status codes dynamically based on the exception, instead of just static mappings.

## 2.3.0

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.2.1

### Changed

- chore: moved package to nuget.org

## 2.2.0

### Changed

- changed(deps): Applied minor and patch updates to dependencies

## 2.1.3

### Added

- chore(aspnetcore): Use two distinct health endpoints for readiness and liveness as default (`healthz/ready` and `healthz/live`) instead of just one for all. Also, add a default `StartupHealthCheck` which can be configured to run multiple startup tasks like e.g. a database migration before it will return a healthy state.

## 2.1.2

### Fixed

- fix(scalar): Ensure scalar is using https when requested with https. Http otherwise

## 2.1.1

### Fixed

- fix(scalar): Downgrade scalar because v2.11.0 has a UI bug which leads to unexpected

## 2.1.0

### Changed

- feat(openapi): Use microsoft open api generation instead of swashbuckle

## 2.0.0

### Changed

- changed(deps): Major dotnet updated (v10)

## 1.4.2

### Changed

- chore(health-checks): Replaced simple health report (Healthy/Unhealthy) with more details for each check.

## 1.4.1

### Fixed

- fix(deps): update opentelemetry package range to support Microsoft.* v8 packages

## 1.4.0

### Changed

- fix(deps): downgraded opentelemetry packages to last version where they support Microsoft.* v8 packages

## 1.3.3

### Added

- feat(serialization): Added String-Uri serialization support (`JsonStringEnumConverter`)

## 1.3.2

### Added

- chore(extensions): add default hexarch project `Sources` for tracing. Also added ef instrumentation as default tracing instrumentation.

## 1.3.1

### Changed

- chore(renovate): all non major update

## 1.3.0

### Added

- feat(extensions): added a memory cached http client (`services.AddMemoryCachedHttpClient(name)`)

## 1.2.1

### Added

- feat(extensions): added enum to string converter as default behavior when adding controllers
- feat(extensions): added custom controller detector to also detect internal controllers (before it detected only public classes)

## 1.2.0

### Added

- feat(extensions): added extension method for adding query parameters to a Uri (`AddQueryParameters`)

## 1.1.2

### Changed

- chore(deps): update dependency swashbuckle.aspnetcore to v8

## 1.1.1

### Changed

- chore(deps): update dependency scalar.aspnetcore to v2

## 1.1.0

### Added

- Adds extension method ConfigureCors to StartupExtensions

## 1.0.0

### Changed

- refactor: applied updated project structure to project (based on `dotnet new common-package` v1.0.0)

### 0.0.3

### Removed

- Removed the ConfigureLogging method from StartupExtensions, as it was just wrapping services.AddLogging().

## 0.0.2

### Changed

- Made the extension methods more granular, instead of having a single `ConfigureApi` method, we now have separate methods for OpenTelemetry, Swagger, Logging, and Exception Handling.

## 0.0.1

Adds extension methods to consolidate ASP.NET configuration and new helpers for IConfiguration.

Cross cutting concerns are handled in a single place, including API setup,

- OpenTelemetry
- Swagger
- Logging
- Model validation
- Exception handling (mapping exceptions to HTTP responses)
- Scalar

### Added

- Introduces StartupExtensions with methods for API setup, OpenTelemetry, Swagger, logging, exception handling, and Scalar endpoints.
- Adds ConfigurationExtensions to bind and validate configuration sections with detailed error reporting.
- Supplies unit tests for service name conversion, configuration binding, exception mapping, and architecture rules; includes initial README and changelog entries.
