using AdvancedTaskManager.Infrastructure.Configuration;
using Alloy.Business.Security;
using Alloy.Extensions;
using EPiServer.Cms.Shell;
using EPiServer.Cms.UI.AspNetIdentity;
using EPiServer.Data;
using EPiServer.Cms.UI.VisitorGroups;
using EPiServer.DependencyInjection;
using EPiServer.Scheduler;
using EPiServer.Security;
using EPiServer.ServiceLocation;
using EPiServer.Web.Routing;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Alloy;

public class Startup
{
    /// <summary>
    /// The sandbox switches to Opti ID when this setting has a value (keep the credentials in user secrets).
    /// Without it, editors sign in with ASP.NET Identity as before.
    /// </summary>
    private const string OptiIdClientIdKey = "EPiServer:Cms:OptimizelyIdentity:ClientId";

    private readonly IWebHostEnvironment _webHostingEnvironment;
    private readonly IConfiguration _configuration;

    public Startup(IWebHostEnvironment webHostingEnvironment, IConfiguration configuration)
    {
        _webHostingEnvironment = webHostingEnvironment;
        _configuration = configuration;
    }

    public void ConfigureServices(IServiceCollection services)
    {
        if (_webHostingEnvironment.IsDevelopment())
        {
            AppDomain.CurrentDomain.SetData("DataDirectory", Path.Combine(_webHostingEnvironment.ContentRootPath, "App_Data"));

            services.Configure<SchedulerOptions>(options => options.Enabled = false);
        }

        services.Configure<DataAccessOptions>(options =>
        {
            options.UpdateDatabaseCompatibilityLevel = true;
        });

        var useOptiId = !string.IsNullOrWhiteSpace(_configuration[OptiIdClientIdKey]);

        // ASP.NET Identity is always registered: it signs in site visitors, and editors too when Opti ID is not used.
        services
            .AddCmsAspNetIdentity<ApplicationUser>()
            .AddCms()
            .AddAlloy()
            .AddVisitorGroupsUI()
            .AddEmbeddedLocalization<Startup>();

        if (useOptiId)
        {
            // Editors and administrators sign in with Opti ID. It maps "Content Editors" / "Content Admins"
            // to CmsEditors / CmsAdmins itself, so no local mapping for those roles is registered in this mode.
            // Call it without useAsDefault so the public site keeps using ASP.NET Identity.
            services.AddOptimizelyIdentity();

            // Show Opti ID and ASP.NET Identity users and roles together (access rights, approval reviewers).
            services.TryAddTransient<SynchronizingRolesSecurityEntityProvider>();
            services.TryIntercept<SecurityEntityProvider>((s, inner) =>
                new CombinedSecurityEntityProvider(inner, s.GetRequiredService<SynchronizingRolesSecurityEntityProvider>()));
        }
        else
        {
            // Local groups map to the CMS virtual roles. Opti ID must not see these mappings, so they live here
            // instead of in appsettings.
            services.Configure<MappedRolesOptions>(options =>
            {
                MapRole(options, "CmsEditors", "WebEditors", "WebAdmins", "Authors");
                MapRole(options, "CmsAdmins", "WebAdmins");
            });

            // Lets you create the first administrator on an empty database.
            services.AddAdminUserRegistration();
        }

        // The add-on needs no Opti ID specific configuration: it follows the CMS edit/admin roles in both modes.
        services.AddAdvancedTaskManager(o =>
        {
            o.DeleteChangeApprovalTasks = true;
            o.AddContentApprovalDeadlineProperty = true;
            o.PageSize = 10;
            //o.DeleteContentApprovalDeadlineProperty = true;
        });

        services.AddSession(options =>
        {
            options.IdleTimeout = TimeSpan.FromSeconds(10);
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
        });
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        // Required by Wangkanai.Detection
        app.UseDetection();
        app.UseSession();

        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapContent();
        });
    }

    private static void MapRole(MappedRolesOptions options, string virtualRole, params string[] roles)
    {
        if (!options.Items.TryGetValue(virtualRole, out var mapping))
        {
            mapping = new MappedRoleOptions { ShouldMatchAll = false };
            options.Items[virtualRole] = mapping;
        }

        foreach (var role in roles)
            mapping.MappedRoles.Add(role);
    }
}
