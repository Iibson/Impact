using Impact.Infrastructure.WolneLektury;
using Shouldly;

namespace Impact.UnitTests.WolneLektury;

public class UpstreamPathBuilderTests
{
    [Fact]
    public void Books_with_no_filters_is_the_base_path()
    {
        UpstreamPathBuilder.Books().ShouldBe("api/books/?format=json");
    }

    [Fact]
    public void Books_composes_filters_in_the_upstream_segment_order()
    {
        var path = UpstreamPathBuilder.Books(author: "boleslaw-prus", epoch: "pozytywizm", genre: "powiesc", kind: "epika");

        path.ShouldBe("api/authors/boleslaw-prus/epochs/pozytywizm/genres/powiesc/kinds/epika/books/?format=json");
    }

    [Fact]
    public void Books_omits_blank_filters()
    {
        var path = UpstreamPathBuilder.Books(epoch: "pozytywizm", kind: "  ");

        path.ShouldBe("api/epochs/pozytywizm/books/?format=json");
    }

    [Fact]
    public void Filter_values_are_url_escaped()
    {
        var path = UpstreamPathBuilder.Books(genre: "powieść przygodowa");

        path.ShouldContain("genres/powie%C5%9B%C4%87%20przygodowa/");
    }

    [Fact]
    public void BookDetail_and_Authors_paths()
    {
        UpstreamPathBuilder.BookDetail("lalka").ShouldBe("api/books/lalka/?format=json");
        UpstreamPathBuilder.Authors().ShouldBe("api/authors/?format=json");
    }
}
