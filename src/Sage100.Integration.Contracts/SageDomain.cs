namespace Sage100.Integration.Contracts;

/// <summary>
/// Domaines fonctionnels d'import supportés. Chaque domaine est servi par un
/// handler dédié dans le worker (Objets Métiers) et porte son propre jeu de
/// propriétés Sage (préfixe entre parenthèses).
/// </summary>
public enum SageDomain
{
    /// <summary>Fiches articles — base commerciale, IBOArticle3 (AR_).</summary>
    Article,

    /// <summary>Tiers / clients-fournisseurs — IBOTiers3 / IBOClient3 (CT_).</summary>
    Tiers,

    /// <summary>Documents de vente — IBODocumentVente3 + lignes (DO_).</summary>
    DocumentVente,

    /// <summary>Documents d'achat — IBODocumentAchat3 + lignes (DO_).</summary>
    DocumentAchat,

    /// <summary>Documents de stock — mouvements d'entrée/sortie (DO_).</summary>
    DocumentStock,

    /// <summary>Documents internes — IBODocumentInterne (DO_).</summary>
    DocumentInterne,

    /// <summary>Écritures comptables — base comptable, IBOEcriture3 (EC_).</summary>
    EcritureComptable
}
