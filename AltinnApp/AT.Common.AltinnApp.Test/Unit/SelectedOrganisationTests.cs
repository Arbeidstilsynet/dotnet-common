using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using Altinn.App.Core.Features.Auth;
using Altinn.App.Core.Models;
using Altinn.Platform.Profile.Models;
using Altinn.Platform.Register.Enums;
using Altinn.Platform.Register.Models;
using AltinnCore.Authentication.Constants;
using Arbeidstilsynet.Common.AltinnApp.DependencyInjection;
using Arbeidstilsynet.Common.AltinnApp.Implementation;
using Arbeidstilsynet.Common.AltinnApp.Ports;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Arbeidstilsynet.Common.AltinnApp.Test.Unit;

public class SelectedOrganisationTests
{
    [Theory]
    [InlineData(true, PartyType.Organisation, "123456789")]
    [InlineData(false, PartyType.Organisation, null)]
    [InlineData(null, PartyType.Organisation, null)]
    [InlineData(true, PartyType.Person, null)]
    public void GetOrgNumber_RequiresRepresentableOrganisation(
        bool? canRepresent,
        PartyType partyType,
        string? expected
    )
    {
        var userParty = new Party { PartyTypeName = PartyType.Person };
        var selectedParty = new Party
        {
            PartyTypeName = partyType,
            Organization = new() { OrgNumber = "123456789" },
        };
        var details = new Authenticated.User.Details(
            userParty,
            selectedParty,
            new UserProfile { Party = userParty },
            false,
            [],
            [],
            canRepresent
        );

        SelectedOrganisation.GetOrgNumber(details).ShouldBe(expected);
    }

    [Fact]
    public void GetOrgNumber_WithoutOrganisationData_ReturnsNull()
    {
        var party = new Party { PartyTypeName = PartyType.Organisation };
        var details = new Authenticated.User.Details(
            party,
            party,
            new UserProfile { Party = party },
            false,
            [],
            [],
            true
        );

        SelectedOrganisation.GetOrgNumber(details).ShouldBeNull();
    }

    [Theory]
    [InlineData(true, "123456789")]
    [InlineData(false, null)]
    [InlineData(null, null)]
    public async Task GetOrgNumber_LoadsAndValidatesSelectedParty(
        bool? canRepresent,
        string? expected
    )
    {
        var validations = 0;
        var user = CreateUser(
            (userId, partyId) =>
            {
                userId.ShouldBe(10);
                partyId.ShouldBe(20);
                validations++;
                return Task.FromResult(canRepresent);
            }
        );
        var context = Substitute.For<IAuthenticationContext>();
        context.Current.Returns(user);

        var result = await new SelectedOrganisation(context).GetOrgNumber();

        result.ShouldBe(expected);
        validations.ShouldBe(1);
    }

    [Fact]
    public async Task GetOrgNumber_WithPreviouslyUnvalidatedDetails_ReturnsNull()
    {
        var user = CreateUser((_, _) => Task.FromResult<bool?>(true));
        await user.LoadDetails();
        var context = Substitute.For<IAuthenticationContext>();
        context.Current.Returns(user);

        (await new SelectedOrganisation(context).GetOrgNumber()).ShouldBeNull();
    }

    [Fact]
    public async Task GetOrgNumber_WithoutAuthenticatedUser_ReturnsNull()
    {
        var context = Substitute.For<IAuthenticationContext>();
        context.Current.Returns(CreateAuthentication((_, _) => throw new Exception(), false));

        (await new SelectedOrganisation(context).GetOrgNumber()).ShouldBeNull();
    }

    [Fact]
    public async Task GetOrgNumber_WhenValidationFails_PropagatesError()
    {
        var context = Substitute.For<IAuthenticationContext>();
        context.Current.Returns(
            CreateUser((_, _) => throw new InvalidOperationException("Validation failed"))
        );

        var error = await Should.ThrowAsync<InvalidOperationException>(() =>
            new SelectedOrganisation(context).GetOrgNumber()
        );
        error.Message.ShouldBe("Validation failed");
    }

    [Fact]
    public void AddSelectedOrganisation_RegistersScopedServiceOnlyOnce()
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => Substitute.For<IAuthenticationContext>());
        services.AddSelectedOrganisation().AddSelectedOrganisation();
        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }
        );
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var selected = first.ServiceProvider.GetRequiredService<ISelectedOrganisation>();
        first.ServiceProvider.GetRequiredService<ISelectedOrganisation>().ShouldBeSameAs(selected);
        second
            .ServiceProvider.GetRequiredService<ISelectedOrganisation>()
            .ShouldNotBeSameAs(selected);
        first.ServiceProvider.GetServices<ISelectedOrganisation>().Count().ShouldBe(1);
    }

    private static Authenticated.User CreateUser(
        Func<int, int, Task<bool?>> validateSelectedParty
    ) => (Authenticated.User)CreateAuthentication(validateSelectedParty, true);

    private static Authenticated CreateAuthentication(
        Func<int, int, Task<bool?>> validateSelectedParty,
        bool isAuthenticated
    )
    {
        var person = new Party { PartyId = 1, PartyTypeName = PartyType.Person };
        var organisation = new Party
        {
            PartyId = 20,
            PartyTypeName = PartyType.Organisation,
            Organization = new() { OrgNumber = "123456789" },
        };
        var token = new JwtSecurityToken(
            new JwtHeader(),
            new JwtPayload
            {
                [AltinnCoreClaimTypes.UserId] = "10",
                [AltinnCoreClaimTypes.PartyID] = "1",
                [AltinnCoreClaimTypes.AuthenticateMethod] = "idporten",
                [AltinnCoreClaimTypes.AuthenticationLevel] = "4",
            }
        );
        var parser = typeof(Authenticated).GetMethod(
            "From",
            BindingFlags.Static | BindingFlags.NonPublic
        )!;

        return (Authenticated)
            parser.Invoke(
                null,
                [
                    "test-token",
                    token,
                    isAuthenticated,
                    new ApplicationMetadata("test/app"),
                    (Func<IReadOnlyList<string>>)(() => ["20"]),
                    (Func<int, Task<UserProfile?>>)(
                        _ =>
                            Task.FromResult<UserProfile?>(
                                new UserProfile { PartyId = 1, Party = person }
                            )
                    ),
                    (Func<int, Task<Party?>>)(_ => Task.FromResult<Party?>(organisation)),
                    (Func<string, Task<Party>>)(_ => Task.FromResult(organisation)),
                    (Func<int, Task<List<Party>?>>)(
                        _ => Task.FromResult<List<Party>?>([person, organisation])
                    ),
                    validateSelectedParty,
                ]
            )!;
    }
}
