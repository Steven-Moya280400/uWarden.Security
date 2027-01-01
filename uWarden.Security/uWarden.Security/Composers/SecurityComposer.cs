using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Web.Common.ApplicationBuilder;
using uCommons.Core.Extensions;
using uWarden.Security.Caching;
using uWarden.Security.Configuration;
using uWarden.Security.Cookies;
using uWarden.Security.Cors;
using uWarden.Security.Headers;
using uWarden.Security.Middlewares;
using uWarden.Security.Models;
using uWarden.Security.Routing;
using uWarden.Security.Settings;

namespace uWarden.Security.Composers
{
    public class SecurityComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<SecurityMiddlewareOptions>(
                builder.Config.GetSection(SecurityMiddlewareOptions.SectionName));

            builder.Services.TryAddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<ISecurityConfigurationStore, DatabaseSecurityConfigurationStore>();
            builder.Services.AddSingleton<SecuritySnapshotFactory>();
            builder.Services.AddSingleton<SecurityConfigurationProvider>();
            builder.Services.AddSingleton<IRouteRuleService, RouteRuleService>();
            builder.Services.AddSingleton<ISecuritySettingsService, SecuritySettingsService>();

            builder.AddExtension<SecurityExtension>()
                .AddRules<HeaderRuleModel, HeaderRuleDefinition>()
                .AddRules<CacheRuleModel, CacheRuleDefinition>()
                .AddRules<CorsPolicyModel, CorsPolicyDefinition>()
                .AddRules<CookieRuleModel, CookieRuleDefinition>();

            builder.Services.Configure<UmbracoPipelineOptions>(options =>
                options.AddFilter(new UmbracoPipelineFilter(nameof(SecurityMiddleware))
                {
                    PrePipeline = app => app.UseMiddleware<SecurityMiddleware>(),
                }));
        }
    }
}
