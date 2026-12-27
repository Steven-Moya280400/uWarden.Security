using uWarden.Security.Models;

namespace uWarden.Security.Routing
{
    internal static class RouteRuleOrder
    {
        public static IEnumerable<RouteRuleModel> Sort(IEnumerable<RouteRuleModel> rules)
            => rules.OrderBy(x => x.SortOrder).ThenBy(x => x.Id);
    }
}
