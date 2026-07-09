using Impact.Infrastructure.Mapping;
using Impact.Infrastructure.WolneLektury;
using Shouldly;

namespace Impact.UnitTests.Mapping;

public class BookMapperTests
{
    private static readonly BookMapper Mapper = new(new WolneLekturyOptions
    {
        MediaBaseUrl = "https://wolnelektury.pl/media/",
    });

    [Fact]
    public void ToDto_from_list_item_trims_titles_and_splits_authors()
    {
        var upstream = new UpstreamBook
        {
            Slug = "lalka",
            Title = "\n  Lalka  ",
            Url = "https://wolnelektury.pl/katalog/lektura/lalka/",
            Author = "Bolesław Prus, Aleksander Głowacki",
            SimpleThumb = "https://wolnelektury.pl/media/thumb.jpg",
        };

        var dto = Mapper.ToDto(upstream);

        dto.Id.ShouldBe("lalka");
        dto.Title.ShouldBe("Lalka");
        dto.Description.ShouldBeNull(); // list items have no description
        dto.Authors.Select(a => a.Name).ShouldBe(["Bolesław Prus", "Aleksander Głowacki"]);
        dto.Authors[0].Id.ShouldBe("bolesław-prus");
        dto.Thumbnail.ShouldBe("https://wolnelektury.pl/media/thumb.jpg");
    }

    [Fact]
    public void Relative_cover_thumb_is_absolutized_against_the_media_base()
    {
        var upstream = new UpstreamBook
        {
            Slug = "x",
            Title = "X",
            CoverThumb = "book/cover_thumb/x.jpg", // relative
            SimpleThumb = null,
        };

        var dto = Mapper.ToDto(upstream);

        dto.Thumbnail.ShouldBe("https://wolnelektury.pl/media/book/cover_thumb/x.jpg");
    }

    [Fact]
    public void ToDto_from_detail_populates_description_and_real_author_slugs()
    {
        var detail = new UpstreamBookDetail
        {
            Title = "Lalka, tom pierwszy",
            Url = "https://wolnelektury.pl/katalog/lektura/lalka-tom-pierwszy/",
            Authors = [new UpstreamRef { Name = "Bolesław Prus", Slug = "boleslaw-prus" }],
            Epochs = [new UpstreamRef { Name = "Pozytywizm", Slug = "pozytywizm" }],
            Genres = [new UpstreamRef { Name = "Powieść", Slug = "powiesc" }],
            Kinds = [new UpstreamRef { Name = "Epika", Slug = "epika" }],
            FragmentData = new UpstreamFragment { Html = "<p>Ala ma kota</p>" },
        };

        var dto = Mapper.ToDto("lalka-tom-pierwszy", detail);

        dto.Id.ShouldBe("lalka-tom-pierwszy");
        dto.Description.ShouldBe("Ala ma kota");
        dto.Epoch.ShouldBe("Pozytywizm");
        dto.Genre.ShouldBe("Powieść");
        dto.Kind.ShouldBe("Epika");
        dto.Authors[0].Id.ShouldBe("boleslaw-prus"); // real slug, not derived
    }
}
