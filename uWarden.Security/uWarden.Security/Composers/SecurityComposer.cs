using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Web.Common.ApplicationBuilder;
using uWarden.Security.Auditing;
using uWarden.Security.Authorization;
using uWarden.Security.Caching;
using uWarden.Security.Configuration;
using uWarden.Security.Cookies;
using uWarden.Security.Cors;
using uWarden.Security.Headers;
using uWarden.Security.Middlewares;
using uWarden.Security.Models;
using uWarden.Security.Routing;
using uWarden.Security.Rules;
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
            builder.Services.AddSingleton<ISecurityConfigurationRefresher, SecurityConfigurationRefresher>();
            builder.Services.AddSingleton<IRouteRuleService, RouteRuleService>();
            builder.Services.AddSingleton<IAuditService, AuditService>();
            builder.Services.AddSingleton<ISecuritySettingsService, SecuritySettingsService>();

            builder.Services.AddSingleton<IRuleDefinition<HeaderRuleModel>, HeaderRuleDefinition>();
            builder.Services.AddSingleton<IRuleDefinition<CacheRuleModel>, CacheRuleDefinition>();
            builder.Services.AddSingleton<IRuleDefinition<CorsPolicyModel>, CorsPolicyDefinition>();
            builder.Services.AddSingleton<IRuleDefinition<CookieRuleModel>, CookieRuleDefinition>();
            builder.Services.AddSingleton(typeof(IRuleService<>), typeof(RuleService<>));

            builder.Services.AddTransient<IAuthorizationHandler, SecuritySectionHandler>();
            builder.Services.Configure<AuthorizationOptions>(options =>
                options.AddPolicy(SecuritySection.Policy, policy => policy
                    .RequireAuthenticatedUser()
                    .AddRequirements(new SecuritySectionRequirement())));

            builder.Services.Configure<UmbracoPipelineOptions>(options =>
                options.AddFilter(new UmbracoPipelineFilter(nameof(SecurityMiddleware))
                {
                    PrePipeline = app => app.UseMiddleware<SecurityMiddleware>(),
                }));
        }
    }
}
