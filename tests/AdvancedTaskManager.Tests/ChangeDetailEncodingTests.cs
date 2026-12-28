using AdvancedTaskManager.Features.AdvancedTask;
using AdvancedTaskManager.Infrastructure.Cms.ChangeApproval;
using Xunit;

namespace AdvancedTaskManager.Tests;

public class ChangeDetailEncodingTests
{
    [Fact]
    public void Expiration_values_are_html_encoded_because_the_view_renders_them_raw()
    {
        var model = new ChangeTaskViewModel
        {
            CurrentSettingsJson = "{\"PageArchiveLink\":\"<img src=x onerror=alert(1)>\"}",
            NewSettingsJson = "{\"PageArchiveLink\":\"<b>new</b>\"}"
        };

        var details = new ExpirationChangeDetails().GetExpirationCommandChangeDetails(model).ToList();

        var item = Assert.Single(details);
        Assert.Equal("&lt;img src=x onerror=alert(1)&gt;", item.OldValue);
        Assert.Equal("&lt;b&gt;new&lt;/b&gt;", item.NewValue);
    }

    [Fact]
    public void Expiration_handles_a_missing_new_value_without_throwing()
    {
        var model = new ChangeTaskViewModel
        {
            CurrentSettingsJson = "{\"PageArchiveLink\":\"1\"}",
            NewSettingsJson = "{}"
        };

        var details = new ExpirationChangeDetails().GetExpirationCommandChangeDetails(model).ToList();

        Assert.Single(details);
        Assert.Equal(string.Empty, details[0].NewValue);
    }
}