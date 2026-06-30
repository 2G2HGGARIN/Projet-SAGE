namespace Sage100.Integration.Core.Sources;

/// <summary>
/// Lit une source hétérogène et la normalise en <see cref="SourceTable"/>.
/// Implémentations : texte délimité (tabulation / point-virgule), Excel, SQL externe.
/// </summary>
public interface ISourceReader
{
    /// <summary>Lit l'intégralité de la source en mémoire.</summary>
    SourceTable Read();
}
