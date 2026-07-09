using Impact.Infrastructure.Mapping;
using Shouldly;

namespace Impact.UnitTests.Mapping;

public class HtmlTextTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<p></p>")]
    public void Blank_or_tag_only_input_yields_null(string? input)
    {
        HtmlText.ToPlainText(input).ShouldBeNull();
    }

    [Fact]
    public void Strips_tags_decodes_entities_and_collapses_whitespace()
    {
        var result = HtmlText.ToPlainText("<p>Ala&nbsp;ma</p>\n\n   <em>kota</em> &amp; psa");

        result.ShouldBe("Ala ma kota & psa");
    }

    [Fact]
    public void Long_text_is_truncated_with_an_ellipsis()
    {
        var input = new string('a', 800);

        var result = HtmlText.ToPlainText(input)!;

        result.Length.ShouldBeLessThanOrEqualTo(501);
        result.ShouldEndWith("…");
    }
}
