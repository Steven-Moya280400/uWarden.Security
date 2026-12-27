using uWarden.Security.Models;
using uWarden.Security.Routing;

namespace uWarden.Security.Controllers
{
    public class RouteRuleRequestModel
    {
        public string? Name { get; set; }

        public bool Enabled { get; set; }

        public string? Action { get; set; }

        public string? Pattern { get; set; }

        public string? Target { get; set; }

        public int? StatusCode { get; set; }

        public string[]? Methods { get; set; }

        public int SortOrder { get; set; }

        public int Version { get; set; }

        internal RouteRuleModel ToRule(Guid id = default) => new()
        {
            Id = id,
            Name = Name ?? string.Empty,
            Enabled = Enabled,
            Action = Action ?? string.Empty,
            Pattern = Pattern ?? string.Empty,
            Target = Target,
            StatusCode = StatusCode,
            Methods = Methods is null ? null : string.Join(',', Methods),
            SortOrder = SortOrder,
            Version = Version,
        };
    }

    public class RouteRuleResponseModel
    {
        internal RouteRuleResponseModel(RouteRuleModel rule)
        {
            Id = rule.Id;
            Name = rule.Name;
            Enabled = rule.Enabled;
            Action = rule.Action;
            Pattern = rule.Pattern;
            Target = rule.Target;
            StatusCode = rule.StatusCode;
            Methods = RouteRule.SplitMethods(rule.Methods);
            SortOrder = rule.SortOrder;
            Version = rule.Version;
        }

        public Guid Id { get; }
        public string Name { get; }
        public bool Enabled { get; }
        public string Action { get; }
        public string Pattern { get; }
        public string? Target { get; }
        public int? StatusCode { get; }
        public string[] Methods { get; }
        public int SortOrder { get; }
        public int Version { get; }
    }

    public class PagedRouteRuleResponseModel
    {
        public required long Total { get; init; }

        public required IEnumerable<RouteRuleResponseModel> Items { get; init; }
    }
}
