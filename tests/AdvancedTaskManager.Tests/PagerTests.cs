using AdvancedTaskManager.Features.AdvancedTask;
using AdvancedTaskManager.Infrastructure.Configuration;
using Xunit;

namespace AdvancedTaskManager.Tests;

public class PagerTests
{
    private static AdvancedTaskIndexViewData Create(int totalItems, int pageNumber, int pageSize = 30)
    {
        return new AdvancedTaskIndexViewData(new List<LanguageBranchOption>(), new AdvancedTaskManagerOptions { PageSize = pageSize })
        {
            TotalItemsCount = totalItems,
            PageNumber = pageNumber
        };
    }

    [Fact]
    public void Pages_in_the_middle_show_a_small_window_with_gaps()
    {
        // Regression: the window used PageSize, so a page size of 30 produced ~60 links.
        var model = Create(totalItems: 3000, pageNumber: 50);

        Assert.Equal(new[] { 1, 0, 48, 49, 50, 51, 52, 0, 100 }, model.Pages);
    }

    [Fact]
    public void Pages_at_the_start_have_no_leading_gap()
    {
        var model = Create(totalItems: 300, pageNumber: 1);

        Assert.Equal(new[] { 1, 2, 3, 0, 10 }, model.Pages);
    }

    [Fact]
    public void Pages_at_the_end_have_no_trailing_gap()
    {
        var model = Create(totalItems: 300, pageNumber: 10);

        Assert.Equal(new[] { 1, 0, 8, 9, 10 }, model.Pages);
    }

    [Fact]
    public void Pages_never_exceeds_the_window_regardless_of_page_size()
    {
        var model = Create(totalItems: 100_000, pageNumber: 500, pageSize: 200);

        Assert.True(model.Pages.Count() <= 2 * AdvancedTaskIndexViewData.PageWindow + 5);
    }

    [Fact]
    public void Item_range_is_reported_for_the_current_page()
    {
        var model = Create(totalItems: 95, pageNumber: 4);

        Assert.Equal(91, model.MinIndexOfItem);
        Assert.Equal(95, model.MaxIndexOfItem);
        Assert.Equal(4, model.TotalPagesCount);
    }
}