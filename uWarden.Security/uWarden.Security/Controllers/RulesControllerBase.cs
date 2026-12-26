using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Security;
using uWarden.Security.Models.Entities;
using uWarden.Security.Rules;

namespace uWarden.Security.Controllers
{
    public abstract class RulesControllerBase<TModel, TApiModel> : SecurityControllerBase
        where TModel : SecurityUpdatedEntity, IVersionedEntity
        where TApiModel : RuleApiModel
    {
        private readonly IRuleService<TModel> _service;

        protected RulesControllerBase(IRuleService<TModel> service, IBackOfficeSecurityAccessor securityAccessor)
            : base(securityAccessor)
            => _service = service;

        protected abstract TApiModel ToApiModel(TModel rule);

        protected abstract TModel ToRule(TApiModel model);

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll() => Ok((await _service.GetAllAsync()).Select(Convert).ToArray());

        [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(Guid id)
            => await _service.GetAsync(id) is { } rule ? Ok(Convert(rule)) : Failure(RuleError.NotFound);

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create(TApiModel model)
        {
            var result = await _service.CreateAsync(ToRule(model), UserKey);

            return result.Rule is { } rule
                ? CreatedAtAction(nameof(Get), new { id = rule.Id }, Convert(rule))
                : Failure(result.Error!);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Update(Guid id, TApiModel model)
        {
            var updated = ToRule(model);
            updated.Id = id;
            updated.Version = model.Version;

            var result = await _service.UpdateAsync(updated, UserKey);
            return result.Rule is { } rule ? Ok(Convert(rule)) : Failure(result.Error!);
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id)
            => await _service.DeleteAsync(id, UserKey) is { } error ? Failure(error) : NoContent();

        private TApiModel Convert(TModel rule)
        {
            var model = ToApiModel(rule);
            model.Id = rule.Id;
            model.Version = rule.Version;
            return model;
        }
    }
}
