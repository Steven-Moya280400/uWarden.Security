using uCommons.Core.Entities;

namespace uWarden.Security.Rules
{
    internal static class RuleOrder
    {
        public static IEnumerable<TModel> Sort<TModel>(IEnumerable<TModel> rules)
            where TModel : Entity, ISortedEntity
            => rules.OrderBy(x => x.SortOrder).ThenBy(x => x.Id);
    }
}
