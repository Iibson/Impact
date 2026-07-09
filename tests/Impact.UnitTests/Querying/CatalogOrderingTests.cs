using Impact.Core.Contracts;
using Impact.Core.Querying;
using Shouldly;
using SortDirection = Impact.Core.Querying.SortDirection;

namespace Impact.UnitTests.Querying;

public class CatalogOrderingTests
{
    private static BookDto Book(string id, string title, string? epoch = null, params string[] authors) => new()
    {
        Id = id,
        Title = title,
        Url = $"https://example/{id}",
        Epoch = epoch,
        Authors = authors.Select(a => new AuthorDto { Id = a.ToLowerInvariant(), Name = a }).ToArray(),
    };

    [Fact]
    public void OrderBooks_by_title_ascending_is_case_insensitive()
    {
        var books = new[] { Book("b", "banan"), Book("a", "Ananas"), Book("c", "cebula") };

        var ordered = books.OrderBooks(BookSortField.Title, SortDirection.Ascending);

        ordered.Select(b => b.Title).ShouldBe(["Ananas", "banan", "cebula"]);
    }

    [Fact]
    public void OrderBooks_by_title_descending()
    {
        var books = new[] { Book("a", "Ananas"), Book("b", "banan"), Book("c", "cebula") };

        var ordered = books.OrderBooks(BookSortField.Title, SortDirection.Descending);

        ordered.Select(b => b.Title).ShouldBe(["cebula", "banan", "Ananas"]);
    }

    [Fact]
    public void OrderBooks_by_author_uses_first_author_name()
    {
        var books = new[]
        {
            Book("1", "X", authors: "Żeromski"),
            Book("2", "Y", authors: "Adam Mickiewicz"),
            Book("3", "Z", authors: "Bolesław Prus"),
        };

        var ordered = books.OrderBooks(BookSortField.Author, SortDirection.Ascending);

        ordered.Select(b => b.Authors[0].Name).ShouldBe(["Adam Mickiewicz", "Bolesław Prus", "Żeromski"]);
    }

    [Fact]
    public void OrderBooks_is_stable_by_id_when_keys_tie()
    {
        var books = new[] { Book("z", "Same"), Book("a", "Same"), Book("m", "Same") };

        var ordered = books.OrderBooks(BookSortField.Title, SortDirection.Ascending);

        ordered.Select(b => b.Id).ShouldBe(["a", "m", "z"]);
    }

    [Fact]
    public void OrderAuthors_by_name_descending()
    {
        var authors = new[]
        {
            new AuthorDto { Id = "1", Name = "Adam" },
            new AuthorDto { Id = "2", Name = "Zofia" },
            new AuthorDto { Id = "3", Name = "Bruno" },
        };

        var ordered = authors.OrderAuthors(AuthorSortField.Name, SortDirection.Descending);

        ordered.Select(a => a.Name).ShouldBe(["Zofia", "Bruno", "Adam"]);
    }
}
