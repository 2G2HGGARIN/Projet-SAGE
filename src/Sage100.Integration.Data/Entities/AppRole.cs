namespace Sage100.Integration.Data.Entities;

/// <summary>
/// Rôle d'un compte de l'outil. Détermine l'accès aux fonctions d'administration.
/// Les droits fins par module (écriture/modification/suppression) viendront compléter
/// ce rôle pour les comptes <see cref="User"/> (phase P3.2).
/// </summary>
public enum AppRole
{
    /// <summary>Accès total, y compris la consultation du référentiel Sage. Réservé.</summary>
    SuperAdmin = 0,

    /// <summary>Administre l'outil (comptes, bases, paramètres) mais PAS le référentiel Sage.</summary>
    Admin = 1,

    /// <summary>Utilisateur courant : droits attribués par module.</summary>
    User = 2
}
