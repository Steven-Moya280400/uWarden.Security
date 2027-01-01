using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.Common.Routing;
using uCommons.Core.Auditing;
using uCommons.Core.Authorization;
using uCommons.Core.Controllers;
using uCommons.Core.Extensions;
using uWarden.Security.Authorization;

namespace uWarden.Security.Controllers
{
    [ExtensionSection(SecuritySection.Alias)]
    [BackOfficeRoute("uwarden-security/api/v1/audit")]
    public class AuditController : AuditControllerBase
    {
        public AuditController(IAuditService service, IEnumerable<ExtensionDefinition> extensions, IBackOfficeSecurityAccessor securityAccessor)
            : base(service, extensions.OfType<SecurityExtension>().Single(), securityAccessor)
        { }
    }
}
