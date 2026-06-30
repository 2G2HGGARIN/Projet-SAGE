using System.Linq;
using Sage100.Integration.Contracts;
using Sage100.Integration.Core.Mapping;
using Sage100.Integration.Core.Sources;
using Xunit;

namespace Sage100.Integration.Core.Tests;

public class MappingEngineTests
{
    private static SourceTable Articles()
    {
        var text = "Reference;Designation;PrixVente\nART001;Vis M6;1,50\nART002;;0,80\n";
        return DelimitedTextSourceReader.Parse(text, ';');
    }

    private static MappingProfile ArticleProfile() => new()
    {
        Name = "Articles",
        Domain = SageDomain.Article,
        HeaderMappings =
        {
            new FieldMapping("AR_Ref", "Reference", SageValueType.String, required: true),
            new FieldMapping("AR_Design", "Designation", SageValueType.String, required: true),
            new FieldMapping("AR_PrixVen", "PrixVente", SageValueType.Decimal)
        }
    };

    [Fact]
    public void Build_Flat_MapsColumnsToSageProperties_AndConvertsTypes()
    {
        var outcome = new MappingEngine().Build(Articles(), ArticleProfile());

        Assert.Single(outcome.Request.Rows); // ART002 rejeté (désignation requise vide)
        var row = outcome.Request.Rows[0];
        Assert.Equal("ART001", row.Fields["AR_Ref"]);
        Assert.Equal("Vis M6", row.Fields["AR_Design"]);
        Assert.Equal(1.50m, row.Fields["AR_PrixVen"]);
    }

    [Fact]
    public void Build_Flat_ReportsMissingRequiredField()
    {
        var outcome = new MappingEngine().Build(Articles(), ArticleProfile());

        var issue = Assert.Single(outcome.Issues);
        Assert.Equal(2, issue.RowNumber);
        Assert.Contains("AR_Design", issue.Message);
    }

    [Fact]
    public void Build_AppliesDefaultValueWhenSourceMissing()
    {
        var table = DelimitedTextSourceReader.Parse("Reference;Designation\nART001;Vis\n", ';');
        var profile = ArticleProfile();
        profile.HeaderMappings.Add(new FieldMapping("AR_Type", sourceColumn: null,
            SageValueType.Integer, required: false, defaultValue: "0"));

        var outcome = new MappingEngine().Build(table, profile);

        Assert.Equal(0, outcome.Request.Rows[0].Fields["AR_Type"]);
    }

    [Fact]
    public void Build_Documents_GroupsLinesByKey()
    {
        var text = "Piece;Client;Ref;Qte\nFA01;CL1;ART1;2\nFA01;CL1;ART2;3\nFA02;CL2;ART1;1\n";
        var table = DelimitedTextSourceReader.Parse(text, ';');
        var profile = new MappingProfile
        {
            Domain = SageDomain.DocumentVente,
            DocumentKeyColumn = "Piece",
            HeaderMappings =
            {
                new FieldMapping("DO_Piece", "Piece", required: true),
                new FieldMapping("DO_Tiers", "Client", required: true)
            },
            LineMappings =
            {
                new FieldMapping("AR_Ref", "Ref", required: true),
                new FieldMapping("DL_Qte", "Qte", SageValueType.Decimal, required: true)
            }
        };

        var outcome = new MappingEngine().Build(table, profile);

        Assert.Equal(2, outcome.Request.Rows.Count);
        var fa01 = outcome.Request.Rows.First(r => (string)r.Fields["DO_Piece"]! == "FA01");
        Assert.Equal(2, fa01.Lines.Count);
        Assert.Equal(3m, fa01.Lines[1].Fields["DL_Qte"]);
    }
}
