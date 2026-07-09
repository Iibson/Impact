using Impact.Core.Pagination;
using Shouldly;

namespace Impact.UnitTests.Pagination;

public class PagedResultTests
{
    private static readonly IReadOnlyList<int> Fifty = Enumerable.Range(1, 50).ToArray();

    [Fact]
    public void ToPagedResult_returns_the_requested_slice()
    {
        var page = Fifty.ToPagedResult(PageRequest.Create(page: 2, pageSize: 10));

        page.Items.ShouldBe(Enumerable.Range(11, 10));
        page.Page.ShouldBe(2);
        page.PageSize.ShouldBe(10);
        page.TotalItems.ShouldBe(50);
    }

    [Fact]
    public void TotalPages_rounds_up_partial_pages()
    {
        var page = Fifty.ToPagedResult(PageRequest.Create(1, 7));

        page.TotalPages.ShouldBe(8); // ceil(50 / 7)
    }

    [Fact]
    public void HasPrevious_and_HasNext_reflect_position()
    {
        var first = Fifty.ToPagedResult(PageRequest.Create(1, 10));
        var middle = Fifty.ToPagedResult(PageRequest.Create(3, 10));
        var last = Fifty.ToPagedResult(PageRequest.Create(5, 10));

        first.HasPrevious.ShouldBeFalse();
        first.HasNext.ShouldBeTrue();
        middle.HasPrevious.ShouldBeTrue();
        middle.HasNext.ShouldBeTrue();
        last.HasPrevious.ShouldBeTrue();
        last.HasNext.ShouldBeFalse();
    }

    [Fact]
    public void Paging_beyond_the_end_yields_an_empty_page_but_keeps_the_total()
    {
        var page = Fifty.ToPagedResult(PageRequest.Create(99, 10));

        page.Items.ShouldBeEmpty();
        page.TotalItems.ShouldBe(50);
        page.HasNext.ShouldBeFalse();
    }

    [Fact]
    public void Map_projects_items_and_preserves_paging_metadata()
    {
        var page = Fifty.ToPagedResult(PageRequest.Create(1, 5));

        var mapped = page.Map(x => x.ToString());

        mapped.Items.ShouldBe(["1", "2", "3", "4", "5"]);
        mapped.TotalItems.ShouldBe(50);
        mapped.Page.ShouldBe(1);
    }
}
