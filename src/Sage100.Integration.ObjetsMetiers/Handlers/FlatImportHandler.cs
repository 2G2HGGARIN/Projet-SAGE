using System;
using System.Runtime.InteropServices;
using Sage100.Integration.Contracts;
using Sage100.Integration.ObjetsMetiers.Com;

namespace Sage100.Integration.ObjetsMetiers.Handlers;

/// <summary>
/// Base des domaines « plats » (un objet métier par ligne : article, tiers).
/// Gère le canevas commun : récupérer la factory, tester l'existence par clé,
/// créer ou relire, affecter les propriétés, <c>Write()</c>, et router les erreurs
/// COM vers le rapport. Les spécificités d'un domaine se réduisent aux quelques
/// propriétés abstraites ci-dessous.
/// </summary>
public abstract class FlatImportHandler : IImportHandler
{
    public abstract SageDomain Domain { get; }

    /// <summary>Nom de la propriété factory sur l'objet Application (ex. <c>FactoryArticle</c>).</summary>
    protected abstract string FactoryProperty { get; }

    /// <summary>Propriété servant de clé d'identité (ex. <c>AR_Ref</c>).</summary>
    protected abstract string KeyProperty { get; }

    /// <summary>Méthode factory de test d'existence par clé (ex. <c>ExistReference</c>).</summary>
    protected abstract string ExistMethod { get; }

    /// <summary>Méthode factory de relecture par clé (ex. <c>ReadReference</c>).</summary>
    protected abstract string ReadMethod { get; }

    /// <summary>Sélectionne l'objet Application porteur de la factory (comptable ou commerciale).</summary>
    protected abstract object? ResolveApplication(SageSession session);

    public ImportRowResult Import(SageSession session, ImportRow row, ImportOptions options)
    {
        var result = new ImportRowResult { RowNumber = row.RowNumber };

        try
        {
            var app = ResolveApplication(session);
            if (app is null)
            {
                result.Errors.Add($"Base requise non ouverte pour le domaine {Domain}.");
                return result;
            }

            if (!row.Fields.TryGetValue(KeyProperty, out var keyValue) || keyValue is null
                || string.IsNullOrWhiteSpace(keyValue.ToString()))
            {
                result.Errors.Add($"Clé « {KeyProperty} » absente de la ligne.");
                return result;
            }

            var key = keyValue.ToString()!;
            result.Identifier = key;

            var factory = ComLateBinding.Get(app, FactoryProperty)
                ?? throw new InvalidOperationException($"Factory « {FactoryProperty} » introuvable.");

            bool exists = Convert.ToBoolean(ComLateBinding.Invoke(factory, ExistMethod, key));
            object businessObject;

            if (exists)
            {
                if (!options.UpdateExisting)
                {
                    result.Errors.Add($"« {key} » existe déjà (mise à jour désactivée).");
                    return result;
                }
                businessObject = ComLateBinding.Invoke(factory, ReadMethod, key)
                    ?? throw new InvalidOperationException($"Relecture de « {key} » impossible.");
            }
            else
            {
                businessObject = ComLateBinding.Invoke(factory, "Create")
                    ?? throw new InvalidOperationException("Création de l'objet impossible.");
            }

            foreach (var (property, value) in row.Fields)
                ComLateBinding.Set(businessObject, property, value);

            if (!options.DryRun)
                ComLateBinding.Invoke(businessObject, "Write");

            result.Success = true;
            return result;
        }
        catch (COMException ex)
        {
            result.Errors.Add($"Erreur Sage (HRESULT 0x{ex.HResult:X8}) : {ex.Message}");
            return result;
        }
        catch (Exception ex)
        {
            // Les erreurs de liaison tardive remontent souvent encapsulées.
            var inner = ex.InnerException ?? ex;
            result.Errors.Add(inner.Message);
            return result;
        }
    }
}
