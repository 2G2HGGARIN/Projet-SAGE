namespace Sage100_Integration_App.ViewModels;

/// <summary>Ligne d'affichage d'un compte (projection de AppUser pour l'écran Utilisateurs).</summary>
public sealed class UserRow
{
    public string UserName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
}
