namespace Sage100.Integration.Contracts;

/// <summary>
/// Client Sage (tiers de type client) lu dans la table F_COMPTET. Modèle de consultation
/// (lecture SQL) : aucune écriture ne passe par ce type.
/// </summary>
public sealed class SageClient
{
    /// <summary>CT_Num — numéro de compte tiers.</summary>
    public string Numero { get; set; } = string.Empty;

    /// <summary>CT_Intitule — intitulé / raison sociale du client.</summary>
    public string Intitule { get; set; } = string.Empty;

    /// <summary>CT_Adresse.</summary>
    public string? Adresse { get; set; }

    /// <summary>CT_Complement — complément d'adresse.</summary>
    public string? Complement { get; set; }

    /// <summary>CT_CodePostal.</summary>
    public string? CodePostal { get; set; }

    /// <summary>CT_Ville.</summary>
    public string? Ville { get; set; }

    /// <summary>CT_Pays.</summary>
    public string? Pays { get; set; }

    /// <summary>CT_Siret.</summary>
    public string? Siret { get; set; }

    /// <summary>CT_Ape — code APE/NAF.</summary>
    public string? Ape { get; set; }

    /// <summary>CT_Identifiant — identifiant TVA.</summary>
    public string? IdentifiantTva { get; set; }

    /// <summary>Adresse complète sur une ligne (pour géocodage / itinéraire).</summary>
    public string AdresseComplete
    {
        get
        {
            var parts = new[] { Adresse, Complement, CodePostal, Ville, Pays };
            return string.Join(", ", System.Array.FindAll(parts, p => !string.IsNullOrWhiteSpace(p)));
        }
    }
}
