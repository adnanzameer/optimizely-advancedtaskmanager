using AdvancedTaskManager.Infrastructure.Configuration;
using EPiServer.Security;
using Xunit;

namespace AdvancedTaskManager.Tests
{
    public class ApproveAccessTests
    {
        [Fact]
        public void Default_keeps_the_old_behaviour_of_no_access_check()
        {
            var options = new AdvancedTaskManagerOptions();

            Assert.Equal(ApproveAccessRequirement.None, options.ApproveAccess);
            Assert.Null(options.ApproveAccess.ToAccessLevel());
        }

        [Theory]
        [InlineData(ApproveAccessRequirement.Administer, AccessLevel.Administer)]
        [InlineData(ApproveAccessRequirement.Publish, AccessLevel.Publish)]
        [InlineData(ApproveAccessRequirement.Edit, AccessLevel.Edit)]
        public void Maps_the_option_to_the_cms_access_level(ApproveAccessRequirement requirement, AccessLevel expected)
        {
            Assert.Equal(expected, requirement.ToAccessLevel());
        }

        [Fact]
        public void Unknown_value_means_no_check()
        {
            Assert.Null(((ApproveAccessRequirement)99).ToAccessLevel());
        }
    }
}
