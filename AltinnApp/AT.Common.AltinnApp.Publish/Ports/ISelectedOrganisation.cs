namespace Arbeidstilsynet.Common.AltinnApp.Ports;

/// <summary>
/// Provides the organisation selected by the currently authenticated user in Altinn.
/// </summary>
public interface ISelectedOrganisation
{
    /// <summary>
    /// Gets the selected organisation's number after validating that the user can represent it.
    /// </summary>
    /// <returns>The organisation number, or null if no verified organisation is selected.</returns>
    Task<string?> GetOrgNumber();
}
