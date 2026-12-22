using Altinn.App.Core.Features.Auth;
using Altinn.Platform.Register.Enums;
using Arbeidstilsynet.Common.AltinnApp.Ports;

namespace Arbeidstilsynet.Common.AltinnApp.Implementation;

internal sealed class SelectedOrganisation(IAuthenticationContext authenticationContext)
    : ISelectedOrganisation
{
    public async Task<string?> GetOrgNumber()
    {
        if (authenticationContext.Current is not Authenticated.User user)
            return null;

        return GetOrgNumber(await user.LoadDetails(validateSelectedParty: true));
    }

    internal static string? GetOrgNumber(Authenticated.User.Details details) =>
        details.CanRepresent == true
        && details.SelectedParty?.PartyTypeName == PartyType.Organisation
            ? details.SelectedParty.Organization?.OrgNumber
            : null;
}
