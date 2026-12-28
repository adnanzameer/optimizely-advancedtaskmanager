using System;
using System.Linq;
using AdvancedTaskManager.Infrastructure.Cms;
using AdvancedTaskManager.Infrastructure.Cms.ChangeApproval;
using AdvancedTaskManager.Infrastructure.Helpers;
using AdvancedTaskManager.Infrastructure.Mapper;
using AdvancedTaskManager.Infrastructure.Security;
using EPiServer.Authorization;
using EPiServer.Shell.Modules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AdvancedTaskManager.Infrastructure.Configuration
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the add-on. Access is granted to the CMS edit and admin roles
        /// (<see cref="CmsPolicyOptions.EditRoles"/> and <see cref="CmsPolicyOptions.AdminRoles"/>), so it works the same
        /// with ASP.NET Identity, Opti ID or any other identity provider.
        /// </summary>
        public static IServiceCollection AddAdvancedTaskManager(this IServiceCollection services)
        {
            return AddAdvancedTaskManager(services, _ => { }, null);
        }

        /// <inheritdoc cref="AddAdvancedTaskManager(IServiceCollection)"/>
        public static IServiceCollection AddAdvancedTaskManager(this IServiceCollection services, Action<AdvancedTaskManagerOptions> setupAction)
        {
            return AddAdvancedTaskManager(services, setupAction, null);
        }

        /// <summary>
        /// Registers the add-on with a custom authorization policy. Pass <c>null</c> for <paramref name="configurePolicy"/>
        /// to use the default policy based on the CMS edit and admin roles.
        /// </summary>
        public static IServiceCollection AddAdvancedTaskManager(this IServiceCollection services, Action<AdvancedTaskManagerOptions> setupAction, Action<AuthorizationPolicyBuilder>? configurePolicy)
        {
            services.AddTransient<IUIHelper, UIHelper>();
            services.AddTransient<IChangeTaskHelper, ChangeTaskHelper>();
            services.AddTransient<IExpirationChangeDetails, ExpirationChangeDetails>();
            services.AddSingleton<ChangeApprovalDynamicDataStoreFactory>();
            services.AddTransient<ICommandMetaDataRepository, DefaultCommandMetaDataRepository>();
            services.AddTransient<ILanguageChangeDetails, LanguageChangeDetails>();
            services.AddTransient<IApprovalCommandMapper, ApprovalCommandMapper>();
            services.AddTransient<IMovingChangeDetail, MovingChangeDetail>();
            services.AddTransient<ISecurityChangeDetail, SecurityChangeDetail>();
            services.AddTransient<IApprovalCommandService, ApprovalCommandService>();
            services.AddTransient<IApprovalCommandRepositoryBase, ApprovalCommandRepositoryBase>();
            services.AddTransient<INotificationHandler, NotificationHandler>();

            // The module is served from the protected modules path. Opti ID automatically authenticates every request
            // under that path, so no extra Opti ID configuration (such as AdditionalPaths) is needed for the add-on.
            services.Configure<ProtectedModuleOptions>(
                pm =>
                {
                    if (!pm.Items.Any(i => i.Name.Equals(Constants.ModuleName, StringComparison.OrdinalIgnoreCase)))
                    {
                        pm.Items.Add(new() { Name = Constants.ModuleName });
                    }
                });

            services.AddOptions<AdvancedTaskManagerOptions>().Configure<IConfiguration>((options, configuration) =>
            {
                setupAction(options);
                configuration.GetSection("AdvancedTaskManager").Bind(options);
            });

            services.AddAuthorization();

            if (configurePolicy != null)
            {
                services.Configure<AuthorizationOptions>(options => options.AddPolicy(Constants.PolicyName, configurePolicy));
            }
            else
            {
                // Resolved when the policy is first needed, so it follows the site's CMS role configuration
                // (including the Opti ID role mapping) instead of a hard-coded list of group names.
                services.AddOptions<AuthorizationOptions>()
                    .Configure<IOptions<CmsPolicyOptions>>((options, cmsPolicyOptions) =>
                        options.AddPolicy(Constants.PolicyName, policy =>
                            policy.RequireRole(AdvancedTaskManagerRoles.GetEditorRoles(cmsPolicyOptions.Value))));
            }

            return services;
        }
    }
}