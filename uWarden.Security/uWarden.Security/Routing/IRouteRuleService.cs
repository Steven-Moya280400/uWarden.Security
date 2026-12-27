using uWarden.Security.Models;

namespace uWarden.Security.Routing
{
    public sealed record RouteRuleResult(RouteRuleOperationStatus Status, RouteRuleModel? Rule = null);

    public interface IRouteRuleService
    {
        Task<(IReadOnlyCollection<RouteRuleModel> Items, long Total)> GetPagedAsync(int skip, int take, string? filter = null);

        Task<RouteRuleModel?> GetAsync(Guid id);

        Task<RouteRuleResult> CreateAsync(RouteRuleModel rule, Guid userKey);

        Task<RouteRuleResult> UpdateAsync(RouteRuleModel rule, Guid userKey);

        Task<RouteRuleOperationStatus> DeleteAsync(Guid id, Guid userKey);
    }
}
