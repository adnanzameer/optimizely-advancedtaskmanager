using AdvancedTaskManager.Features.AdvancedTask;
using Xunit;

namespace AdvancedTaskManager.Tests;

public class TaskFiltersTests
{
    [Theory]
    [InlineData(null, "inreview")]
    [InlineData("", "inreview")]
    [InlineData("nonsense", "inreview")]
    [InlineData("inreview", "inreview")]
    [InlineData("approved", "approved")]
    [InlineData("  APPROVED ", "approved")]
    public void NormalizeStatus_only_returns_known_values(string? input, string expected)
    {
        // Regression: an empty status used to be kept as "", which showed a bogus active-filter badge.
        Assert.Equal(expected, TaskFilters.NormalizeStatus(input));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("page", "page")]
    [InlineData("BLOCK", "block")]
    [InlineData("asset", "asset")]
    [InlineData("<script>", "")]
    public void NormalizeContentType_only_returns_known_values(string? input, string expected)
    {
        Assert.Equal(expected, TaskFilters.NormalizeContentType(input));
    }

    [Fact]
    public void NormalizeText_trims_and_limits_length()
    {
        Assert.Equal("", TaskFilters.NormalizeText(null));
        Assert.Equal("", TaskFilters.NormalizeText("   "));
        Assert.Equal("abc", TaskFilters.NormalizeText("  abc  "));
        Assert.Equal(TaskFilters.MaxTextLength, TaskFilters.NormalizeText(new string('x', 1000)).Length);
    }

    [Fact]
    public void ParseIds_drops_invalid_values_and_duplicates()
    {
        Assert.Equal(new[] { 5, 7, 9 }, TaskFilters.ParseIds("5, 7,abc,,0,-3,7,9", maxCount: 100));
        Assert.Empty(TaskFilters.ParseIds(null, 100));
        Assert.Empty(TaskFilters.ParseIds("   ", 100));
    }

    [Fact]
    public void ParseIds_respects_the_maximum()
    {
        Assert.Equal(new[] { 1, 2 }, TaskFilters.ParseIds("1,2,3,4", maxCount: 2));
    }
}