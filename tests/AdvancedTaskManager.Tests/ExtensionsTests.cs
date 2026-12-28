using AdvancedTaskManager.Infrastructure.Helpers;
using Xunit;

namespace AdvancedTaskManager.Tests;

public class ExtensionsTests
{
    [Theory]
    [InlineData("yyyy-MM-dd HH:mm")]
    [InlineData("MMM dd, yyyy, h:mm:ss tt")]
    [InlineData("dd/MM/yyyy")]
    public void TryGetValidDateFormat_returns_the_format_when_it_round_trips(string format)
    {
        // Regression: this used to return null for every format, so custom formats were never applied.
        Assert.Equal(format, Extensions.TryGetValidDateFormat(format));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("%")]
    public void TryGetValidDateFormat_returns_null_for_missing_or_invalid_formats(string? format)
    {
        Assert.Null(Extensions.TryGetValidDateFormat(format!));
    }

    [Fact]
    public void ToObject_ignores_embedded_type_names()
    {
        // A "$type" entry must never make the deserializer instantiate an arbitrary type.
        var json = "{\"$type\":\"System.IO.FileInfo, System.IO.FileSystem\",\"Name\":\"x\"}";

        var result = json.ToObject<Dictionary<string, object>>();

        Assert.NotNull(result);
        Assert.Equal("x", result!["Name"]);
    }
}