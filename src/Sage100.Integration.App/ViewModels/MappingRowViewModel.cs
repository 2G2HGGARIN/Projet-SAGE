using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Sage100.Integration.Core.Mapping;

namespace Sage100_Integration_App.ViewModels;

/// <summary>
/// Ligne éditable de l'écran de mapping : associe une colonne source à une propriété
/// Objet Métier, avec son type, son caractère obligatoire et une valeur par défaut.
/// </summary>
public sealed partial class MappingRowViewModel : ObservableObject
{
    /// <summary>Colonnes disponibles dans la source (partagées entre toutes les lignes).</summary>
    public ObservableCollection<string> AvailableColumns { get; }

    /// <summary>Types cibles proposés dans la liste déroulante (instance pour x:Bind en DataTemplate).</summary>
    public Array ValueTypes { get; } = Enum.GetValues(typeof(SageValueType));

    [ObservableProperty]
    public partial string SageProperty { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? SourceColumn { get; set; }

    [ObservableProperty]
    public partial SageValueType ValueType { get; set; } = SageValueType.String;

    [ObservableProperty]
    public partial bool Required { get; set; }

    [ObservableProperty]
    public partial string? DefaultValue { get; set; }

    public MappingRowViewModel(ObservableCollection<string> availableColumns)
    {
        AvailableColumns = availableColumns;
    }

    /// <summary>Projette la ligne d'UI vers le modèle de mapping du moteur Core.</summary>
    public FieldMapping ToFieldMapping() => new(
        sageProperty: SageProperty.Trim(),
        sourceColumn: string.IsNullOrWhiteSpace(SourceColumn) ? null : SourceColumn,
        valueType: ValueType,
        required: Required,
        defaultValue: string.IsNullOrWhiteSpace(DefaultValue) ? null : DefaultValue);
}
