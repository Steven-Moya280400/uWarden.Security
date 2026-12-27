using uWarden.Security.Models.Entities;

namespace uWarden.Security.Rules
{
    public interface IRuleService<TModel>
        where TModel : SecurityUpdatedEntity, IVersionedEntity
    {
        Task<IReadOnlyCollection<TModel>> GetAllAsync();

        Task<TModel?> GetAsync(Guid id);

        Task<RuleResult<TModel>> CreateAsync(TModel rule, Guid userKey);

        Task<RuleResult<TModel>> UpdateAsync(TModel rule, Guid userKey);

        Task<RuleError?> DeleteAsync(Guid id, Guid userKey);
    }
}
