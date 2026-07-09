using Impact.Core.Pagination;
using Shouldly;

namespace Impact.UnitTests.Pagination;

public class PageRequestTests
{
    [Theory]
    [InlineData(null, null, 1, 20)]      // defaults
    [InlineData(0, 0, 1, 20)]            // below-range coerced to defaults
    [InlineData(-5, -5, 1, 20)]          // negatives coerced
    [InlineData(3, 50, 3, 50)]           // honored as-is
    [InlineData(2, 1000, 2, 100)]        // page size capped at max
    public void Create_coerces_values_into_safe_bounds(int? page, int? size, int expPage, int expSize)
    {
        var request = PageRequest.Create(page, size);

        request.Page.ShouldBe(expPage);
        request.PageSize.ShouldBe(expSize);
    }

    [Theory]
    [InlineData(1, 20, 0)]
    [InlineData(2, 20, 20)]
    [InlineData(5, 10, 40)]
    public void Skip_is_computed_from_page_and_size(int page, int size, int expectedSkip)
    {
        PageRequest.Create(page, size).Skip.ShouldBe(expectedSkip);
    }
}
