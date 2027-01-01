using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Routing;
using uCommons.Core.Authorization;
using uCommons.Core.Controllers;
using uWarden.Security.Authorization;
using uWarden.Security.Routing;

namespace uWarden.Security.Controllers
{
    [ExtensionSection(SecuritySection.Alias)]
    [BackOfficeRoute("uwarden-security/api/v1/route-rules")]
    public class RouteRulesController : ExtensionControllerBase
    {
        private const int MaxPageSize = 500;

        private readonly IRouteRuleService _service;

        public RouteRulesController(IRouteRuleService service, IBackOfficeSecurityAccessor securityAccessor)
            : base(securityAccessor)
            => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(PagedRouteRuleResponseModel), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll(int skip = 0, int take = 100, string? filter = null)
        {
            var (items, total) = await _service.GetPagedAsync(Math.Max(skip, 0), Math.Clamp(take, 1, MaxPageSize), filter);

            return Ok(new PagedRouteRuleResponseModel
            {
                Total = total,
                Items = items.Select(x => new RouteRuleResponseModel(x)),
            });
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(RouteRuleResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Get(Guid id)
            => await _service.GetAsync(id) is { } rule
                ? Ok(new RouteRuleResponseModel(rule))
                : Failure(RouteRuleOperationStatus.NotFound);

        [HttpPost]
        [ProducesResponseType(typeof(RouteRuleResponseModel), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create(RouteRuleRequestModel model)
        {
            var result = await _service.CreateAsync(model.ToRule(), UserKey);

            return result.Rule is { } rule
                ? CreatedAtAction(nameof(Get), new { id = rule.Id }, new RouteRuleResponseModel(rule))
                : Failure(result.Status);
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(typeof(RouteRuleResponseModel), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Update(Guid id, RouteRuleRequestModel model)
        {
            var result = await _service.UpdateAsync(model.ToRule(id), UserKey);

            return result.Rule is { } rule ? Ok(new RouteRuleResponseModel(rule)) : Failure(result.Status);
        }

        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id)
        {
            var status = await _service.DeleteAsync(id, UserKey);
            return status == RouteRuleOperationStatus.Success ? NoContent() : Failure(status);
        }

        private ObjectResult Failure(RouteRuleOperationStatus status)
        {
            var (statusCode, detail) = status switch
            {
                RouteRuleOperationStatus.NotFound => (StatusCodes.Status404NotFound, "The rule does not exist."),
                RouteRuleOperationStatus.Conflict => (StatusCodes.Status409Conflict, "Somebody else changed the rule. Load it again before saving."),
                RouteRuleOperationStatus.InvalidName => (StatusCodes.Status400BadRequest, "The name is required and cannot exceed 200 characters."),
                RouteRuleOperationStatus.InvalidAction => (StatusCodes.Status400BadRequest, "The action must be Redirect or Block."),
                RouteRuleOperationStatus.InvalidPattern => (StatusCodes.Status400BadRequest, "The pattern must be a path that starts with / or *, without domain or query string, and have up to 20 wildcards."),
                RouteRuleOperationStatus.ProtectedPath => (StatusCodes.Status400BadRequest, "The rule would affect the backoffice."),
                RouteRuleOperationStatus.InvalidTarget => (StatusCodes.Status400BadRequest, "The target must be a path that starts with / or a full http(s) URL, with no more wildcards than the pattern."),
                RouteRuleOperationStatus.InvalidStatusCode => (StatusCodes.Status400BadRequest, "Use 301, 302, 307 or 308 to redirect and 400 to 599 to block."),
                RouteRuleOperationStatus.InvalidMethods => (StatusCodes.Status400BadRequest, "One of the HTTP methods is not supported."),
                RouteRuleOperationStatus.RedirectLoop => (StatusCodes.Status400BadRequest, "Together with the other active rules, this redirect never ends."),
                _ => (StatusCodes.Status500InternalServerError, "Unexpected error."),
            };

            var problem = new ProblemDetails { Status = statusCode, Title = status.ToString(), Detail = detail, Type = "Error" };
            problem.Extensions["operationStatus"] = status.ToString();

            return new ObjectResult(problem) { StatusCode = statusCode };
        }
    }
}
