using AdvancedTaskManager.Infrastructure.Cms;
using Xunit;

namespace AdvancedTaskManager.Tests;

public class NotificationContentMatcherTests
{
    [Fact]
    public void GetContentId_reads_the_content_id_from_the_content_link()
    {
        var json = "{\"contentLink\":\"123_456\",\"status\":7}";

        // Regression: a SQL LIKE with "_" matched any character, so content 12 also matched content 123.
        Assert.Equal(123, NotificationContentMatcher.GetContentId(json));
        Assert.NotEqual(12, NotificationContentMatcher.GetContentId(json));
    }

    [Fact]
    public void GetContentId_tolerates_whitespace()
    {
        Assert.Equal(42, NotificationContentMatcher.GetContentId("{ \"contentLink\" : \"42_7\" }"));
    }

    [Theory]
    [InlineData("{\"ApprovalID\": 45, \"x\": 1}", 45)]
    [InlineData("{\"ApprovalID\":45,\"x\":1}", 45)]
    [InlineData("{\"x\":1,\"ApprovalID\":45}", 45)]
    public void GetApprovalId_reads_the_approval_id(string json, int expected)
    {
        Assert.Equal(expected, NotificationContentMatcher.GetApprovalId(json));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json at all")]
    [InlineData("{\"contentLink\":\"abc_1\"}")]
    public void Returns_null_when_there_is_nothing_to_match(string? json)
    {
        Assert.Null(NotificationContentMatcher.GetContentId(json));
        Assert.Null(NotificationContentMatcher.GetApprovalId(json));
    }
}