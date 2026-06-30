using Sage100.Integration.Contracts;
using Sage100.Integration.ObjetsMetiers.Com;

namespace Sage100.Integration.ObjetsMetiers.Handlers;

/// <summary>
/// Importe une ligne (objet métier) d'un domaine donné dans la base Sage ouverte.
/// Une implémentation par domaine (article, tiers, document…).
/// </summary>
public interface IImportHandler
{
    SageDomain Domain { get; }

    /// <summary>
    /// Crée (ou met à jour) l'objet métier correspondant à la ligne et l'enregistre.
    /// Ne doit pas lever : toute erreur est capturée dans le <see cref="ImportRowResult"/>.
    /// </summary>
    ImportRowResult Import(SageSession session, ImportRow row, ImportOptions options);
}
