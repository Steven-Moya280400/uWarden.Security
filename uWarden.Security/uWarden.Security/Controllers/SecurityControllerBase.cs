using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Authorization;
using uWarden.Security.Authorization;
using uWarden.Security.Rules;

namespace uWarden.Security.Controllers
{
    [ApiController]
    [Authorize(Policy = AuthorizationPolicies.BackOfficeAccess)]
    [Authorize(Policy = SecuritySection.Policy)]
    public abstract class SecurityControllerBase : ControllerBase
    {
        private readonly IBackOfficeSecurityAccessor _securityAccessor;

        protected SecurityControllerBase(IBackOfficeSecurityAccessor securityAccessor)
            => _securityAccessor = securityAccessor;

        protected Guid UserKey => _securityAccessor.BackOfficeSecurity?.CurrentUser?.Key ?? Guid.Empty;

        protected ObjectResult Failure(RuleError error)
        {
            var statusCode = error.Code switch
            {
                nameof(RuleError.NotFound) => StatusCodes.Status404NotFound,
                nameof(RuleError.Conflict) => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest,
            };

            var problem = new ProblemDetails { Status = statusCode, Title = error.Code, Detail = error.Detail, Type = "Error" };
            problem.Extensions["operationStatus"] = error.Code;
            problem.Extensions["field"] = error.Field;

            return new ObjectResult(problem) { StatusCode = statusCode };
        }
    }
}
