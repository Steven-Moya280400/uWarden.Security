using Microsoft.AspNetCore.Http;
using uCommons.Core.Rules;
using uWarden.Security.Configuration;
using uWarden.Security.Headers;
using uWarden.Security.Models;
using uWarden.Security.Rules;

namespace uWarden.Security.Caching
{
    internal sealed class CacheRule
    {
        public const int MaxAgeLimit = 31536000;

        private const string PreviewCookie = "UMB_PREVIEW";

        private readonly WildcardPattern? _path;
        private readonly WildcardPattern? _contentType;
        private readonly string _cacheControl;
        private readonly bool _isStored;
        private readonly bool _isShared;

        private CacheRule(CacheRuleModel model, string cacheControl)
        {
            _path = PathPatterns.Compile(model.PathPattern);
            _contentType = WildcardPattern.Optional(model.ContentTypePattern);
            _cacheControl = cacheControl;
            _isShared = model.Mode == CacheRuleModes.Public;
            _isStored = _isShared || model.Mode == CacheRuleModes.Private;
        }

        public static RuleError? TryCreate(CacheRuleModel model, out CacheRule? rule)
        {
            rule = null;
            string cacheControl;

            switch (model.Mode)
            {
                case CacheRuleModes.NoStore:
                    cacheControl = "no-store";
                    break;
                case CacheRuleModes.NoCache:
                    cacheControl = "no-cache";
                    break;
                case CacheRuleModes.Public:
                case CacheRuleModes.Private:
                    if (model.MaxAgeSeconds is not (>= 0 and <= MaxAgeLimit))
                        return new RuleError("InvalidMaxAge", "The duration must be between 0 seconds and one year.", "maxAgeSeconds");

                    cacheControl = $"{model.Mode.ToLowerInvariant()}, max-age={model.MaxAgeSeconds}{(model.Immutable ? ", immutable" : "")}";
                    break;
                default:
                    return new RuleError("InvalidAction", "The mode must be Public, Private, NoCache or NoStore.", "mode");
            }

            if ((PathPatterns.Validate(model.PathPattern) ?? ContentTypes.Validate(model.ContentTypePattern ?? string.Empty)) is { } error)
                return error;

            rule = new CacheRule(model, cacheControl);
            return null;
        }

        public bool AppliesTo(HttpContext context, string path)
            => (_path is null || _path.IsMatch(path)) && ContentTypes.IsMatch(_contentType, context.Response.ContentType);

        public static bool CanApplyTo(HttpContext context, string path)
            => (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
                && context.Response.StatusCode is 200 or 206 or 304
                && !BackOfficePaths.Contains(path);

        public void Apply(HttpContext context)
        {
            var headers = context.Response.Headers;

            if (_isStored && (context.Request.Cookies.ContainsKey(PreviewCookie) || HasPersonalContent(context)))
                return;

            headers.CacheControl = _cacheControl;

            headers.Remove("Pragma");
            headers.Remove("Expires");
        }

        private bool HasPersonalContent(HttpContext context)
        {
            var current = context.Response.Headers.CacheControl.ToString();

            if (current.Contains("no-store", StringComparison.OrdinalIgnoreCase))
                return true;

            return _isShared
                && (current.Contains("private", StringComparison.OrdinalIgnoreCase)
                    || context.Response.Headers.SetCookie.Count > 0
                    || context.User.Identity?.IsAuthenticated == true);
        }
    }
}
