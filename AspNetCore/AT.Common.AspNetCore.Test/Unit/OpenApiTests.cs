using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Arbeidstilsynet.Common.AspNetCore.Extensions.CrossCutting;
using Arbeidstilsynet.Common.AspNetCore.Extensions.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Arbeidstilsynet.Common.AspNetCore.Extensions.Test.Unit;

public class OpenApiTests
{
    [Fact]
    public async Task OpenApiDocument_WithEntraAuth_IncludesRequestBodyAndSecuritySchemes()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOpenApi(options => options.ConfigureBasicOpenApiSpec("Test"));
        builder.Services.AddStandardAuth(
            new AuthConfiguration
            {
                DisableAuth = false,
                TenantId = "fake-tenant",
                ClientId = "fake-client",
                Scope = "fake-scope",
            }
        );
        await using var app = builder.Build();
        app.MapOpenApi();
        app.MapPost("/items", (Item item) => Results.Ok(item));
        await app.StartAsync(TestContext.Current.CancellationToken);

        using var response = await app.GetTestClient()
            .GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var document = await response.Content.ReadFromJsonAsync<JsonElement>(
            TestContext.Current.CancellationToken
        );
        document
            .GetProperty("paths")
            .GetProperty("/items")
            .GetProperty("post")
            .GetProperty("requestBody")
            .GetProperty("content")
            .TryGetProperty("application/json", out _)
            .ShouldBeTrue();
        var securitySchemes = document.GetProperty("components").GetProperty("securitySchemes");
        securitySchemes.TryGetProperty("Bearer", out _).ShouldBeTrue();
        securitySchemes.TryGetProperty("OAuth2", out _).ShouldBeTrue();
    }

    public record Item(string Name);
}
