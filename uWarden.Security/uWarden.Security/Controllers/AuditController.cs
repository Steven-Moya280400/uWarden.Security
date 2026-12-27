using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Routing;
using uWarden.Security.Auditing;

namespace uWarden.Security.Controllers
{
    [BackOfficeRoute("uwarden-security/api/v1/audit")]
    public class AuditController : SecurityControllerBase
    {
        private const int MaxPageSize = 100;

        private readonly IAuditService _service;

        public AuditController(IAuditService service, IBackOfficeSecurityAccessor securityAccessor)
            : base(securityAccessor)
            => _service = service;

        [HttpGet]
        [ProducesResponseType(typeof(PagedAuditResponseModel), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll(int skip = 0, int take = 50)
        {
            var (items, total) = await _service.GetPagedAsync(Math.Max(skip, 0), Math.Clamp(take, 1, MaxPageSize));
            return Ok(new PagedAuditResponseModel { Total = total, Items = items });
        }
    }

    public class PagedAuditResponseModel
    {
        public required long Total { get; init; }

        public required IEnumerable<AuditEntry> Items { get; init; }
    }
}
