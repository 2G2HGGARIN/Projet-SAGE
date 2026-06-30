using Sage100.Integration.Core.Sources;
using Xunit;

namespace Sage100.Integration.Core.Tests;

public class DelimitedTextSourceReaderTests
{
    [Fact]
    public void Parse_Semicolon_ReadsHeaderAndRows()
    {
        var text = "Reference;Designation;PrixVente\nART001;Vis M6;1,50\nART002;Écrou M6;0,80\n";

        var table = DelimitedTextSourceReader.Parse(text, ';');

        Assert.Equal(new[] { "Reference", "Designation", "PrixVente" }, table.Columns);
        Assert.Equal(2, table.Rows.Count);
        Assert.Equal("ART001", table.Rows[0]["Reference"]);
        Assert.Equal("Écrou M6", table.Rows[1]["Designation"]);
        Assert.Equal(1, table.Rows[0].RowNumber);
    }

    [Fact]
    public void Parse_Tab_HandlesQuotedFieldsWithDelimiterAndEscapedQuotes()
    {
        var text = "Ref\tLib\nA1\t\"contient\tune tab\"\nA2\t\"guillemet \"\"x\"\"\"\n";

        var table = DelimitedTextSourceReader.Parse(text, '\t');

        Assert.Equal(2, table.Rows.Count);
        Assert.Equal("contient\tune tab", table.Rows[0]["Lib"]);
        Assert.Equal("guillemet \"x\"", table.Rows[1]["Lib"]);
    }

    [Fact]
    public void Parse_EmptyField_BecomesNull()
    {
        var text = "A;B\nx;\n";

        var table = DelimitedTextSourceReader.Parse(text, ';');

        Assert.Equal("x", table.Rows[0]["A"]);
        Assert.Null(table.Rows[0]["B"]);
    }

    [Fact]
    public void Parse_SkipsBlankLines()
    {
        var text = "A;B\n\nx;y\n\n";

        var table = DelimitedTextSourceReader.Parse(text, ';');

        Assert.Single(table.Rows);
    }
}
