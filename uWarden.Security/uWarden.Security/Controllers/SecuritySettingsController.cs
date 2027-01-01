using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Routing;
using uCommons.Core.Authorization;
using uCommons.Core.Controllers;
using uWarden.Security.Authorization;
using uWarden.Security.Settings;

namespace uWarden.Security.Controllers
{
    [ExtensionSection(SecuritySection.Alias)]
    [BackOfficeRoute("uwarden-security/api/v1/settings")]
    public class SecuritySettingsController : ExtensionControllerBase
    {
        private readonly ISecuritySettingsService _service;

        public SecuritySettingsController(ISecuritySettingsService service, IBackOfficeSecurityAccessor securityAccessor)
            : base(securityAccessor)
            => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(SecuritySettingsApiModel), StatusCodes.Status200OK)]
        public async Task<IActionResult> Get() => Ok(ToApiModel(await _service.GetAsync()));

        [HttpPut]
        [ProducesResponseType(typeof(SecuritySettingsApiModel), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Save(SecuritySettingsApiModel model)
        {
            var caller = new SettingsCaller(UserKey, HttpContext.Connection.RemoteIpAddress, Request.IsHttps);
            var result = await _service.SaveAsync(model.Values, model.Version, caller);

            return result.Settings is { } settings ? Ok(ToApiModel(settings)) : Failure(result.Error!);
        }

        private static SecuritySettingsApiModel ToApiModel(SecuritySettings settings)
            => new() { Values = settings.Values, Version = settings.Version };
    }
}
