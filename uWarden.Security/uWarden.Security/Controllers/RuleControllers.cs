using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Routing;
using uCommons.Core.Authorization;
using uCommons.Core.Controllers;
using uCommons.Core.Rules;
using uWarden.Security.Authorization;
using uWarden.Security.Headers;
using uWarden.Security.Models;

namespace uWarden.Security.Controllers
{
    [ExtensionSection(SecuritySection.Alias)]
    [BackOfficeRoute("uwarden-security/api/v1/header-rules")]
    public class HeaderRulesController(IRuleService<HeaderRuleModel> service, IBackOfficeSecurityAccessor securityAccessor)
        : RulesControllerBase<HeaderRuleModel, HeaderRuleApiModel>(service, securityAccessor)
    {
        protected override HeaderRuleApiModel ToApiModel(HeaderRuleModel rule) => new()
        {
            Enabled = rule.Enabled,
            SortOrder = rule.SortOrder,
            HeaderName = rule.HeaderName,
            Mode = rule.Mode,
            Value = rule.Value,
            PathPattern = rule.PathPattern,
            ContentTypePattern = rule.ContentTypePattern,
        };

        protected override HeaderRuleModel ToRule(HeaderRuleApiModel model) => new()
        {
            Enabled = model.Enabled,
            SortOrder = model.SortOrder,
            HeaderName = model.HeaderName ?? string.Empty,
            Mode = model.Mode ?? string.Empty,
            Value = model.Value ?? string.Empty,
            PathPattern = model.PathPattern ?? string.Empty,
            ContentTypePattern = model.ContentTypePattern ?? string.Empty,
        };
    }

    [ExtensionSection(SecuritySection.Alias)]
    [BackOfficeRoute("uwarden-security/api/v1/cache-rules")]
    public class CacheRulesController(IRuleService<CacheRuleModel> service, IBackOfficeSecurityAccessor securityAccessor)
        : RulesControllerBase<CacheRuleModel, CacheRuleApiModel>(service, securityAccessor)
    {
        protected override CacheRuleApiModel ToApiModel(CacheRuleModel rule) => new()
        {
            Enabled = rule.Enabled,
            SortOrder = rule.SortOrder,
            Name = rule.Name,
            PathPattern = rule.PathPattern,
            ContentTypePattern = rule.ContentTypePattern,
            Mode = rule.Mode,
            MaxAgeSeconds = rule.MaxAgeSeconds,
            Immutable = rule.Immutable,
        };

        protected override CacheRuleModel ToRule(CacheRuleApiModel model) => new()
        {
            Enabled = model.Enabled,
            SortOrder = model.SortOrder,
            Name = model.Name ?? string.Empty,
            PathPattern = model.PathPattern ?? string.Empty,
            ContentTypePattern = model.ContentTypePattern ?? string.Empty,
            Mode = model.Mode ?? string.Empty,
            MaxAgeSeconds = model.MaxAgeSeconds,
            Immutable = model.Immutable,
        };
    }

    [ExtensionSection(SecuritySection.Alias)]
    [BackOfficeRoute("uwarden-security/api/v1/cors-policies")]
    public class CorsPoliciesController(IRuleService<CorsPolicyModel> service, IBackOfficeSecurityAccessor securityAccessor)
        : RulesControllerBase<CorsPolicyModel, CorsPolicyApiModel>(service, securityAccessor)
    {
        protected override CorsPolicyApiModel ToApiModel(CorsPolicyModel rule) => new()
        {
            Enabled = rule.Enabled,
            Name = rule.Name,
            PathPattern = rule.PathPattern ?? string.Empty,
            Origins = HeaderSyntax.SplitList(rule.Origins),
            Methods = HeaderSyntax.SplitList(rule.Methods),
            Headers = HeaderSyntax.SplitList(rule.Headers),
            ExposedHeaders = HeaderSyntax.SplitList(rule.ExposedHeaders),
            AllowCredentials = rule.AllowCredentials,
            MaxAgeSeconds = rule.MaxAgeSeconds,
        };

        protected override CorsPolicyModel ToRule(CorsPolicyApiModel model) => new()
        {
            Enabled = model.Enabled,
            Name = model.Name ?? string.Empty,
            PathPattern = model.PathPattern,
            Origins = HeaderSyntax.JoinList(model.Origins) ?? string.Empty,
            Methods = HeaderSyntax.JoinList(model.Methods),
            Headers = HeaderSyntax.JoinList(model.Headers),
            ExposedHeaders = HeaderSyntax.JoinList(model.ExposedHeaders),
            AllowCredentials = model.AllowCredentials,
            MaxAgeSeconds = model.MaxAgeSeconds,
        };
    }

    [ExtensionSection(SecuritySection.Alias)]
    [BackOfficeRoute("uwarden-security/api/v1/cookie-rules")]
    public class CookieRulesController(IRuleService<CookieRuleModel> service, IBackOfficeSecurityAccessor securityAccessor)
        : RulesControllerBase<CookieRuleModel, CookieRuleApiModel>(service, securityAccessor)
    {
        protected override CookieRuleApiModel ToApiModel(CookieRuleModel rule) => new()
        {
            Enabled = rule.Enabled,
            SortOrder = rule.SortOrder,
            NamePattern = rule.NamePattern,
            Secure = rule.Secure,
            HttpOnly = rule.HttpOnly,
            SameSite = rule.SameSite,
        };

        protected override CookieRuleModel ToRule(CookieRuleApiModel model) => new()
        {
            Enabled = model.Enabled,
            SortOrder = model.SortOrder,
            NamePattern = model.NamePattern ?? string.Empty,
            Secure = model.Secure,
            HttpOnly = model.HttpOnly,
            SameSite = model.SameSite ?? string.Empty,
        };
    }
}
