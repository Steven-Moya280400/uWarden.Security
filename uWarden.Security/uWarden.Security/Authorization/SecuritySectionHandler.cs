using Microsoft.AspNetCore.Authorization;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Security.Authorization;
using Umbraco.Cms.Core.Services;

namespace uWarden.Security.Authorization
{
    internal sealed class SecuritySectionRequirement : IAuthorizationRequirement
    { }

    internal sealed class SecuritySectionHandler : AuthorizationHandler<SecuritySectionRequirement>
    {
        private readonly IAuthorizationHelper _authorizationHelper;
        private readonly IUserGroupService _userGroupService;

        public SecuritySectionHandler(IAuthorizationHelper authorizationHelper, IUserGroupService userGroupService)
        {
            _authorizationHelper = authorizationHelper;
            _userGroupService = userGroupService;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, SecuritySectionRequirement requirement)
        {
            if (GetUser(context) is not { IsApproved: true, IsLockedOut: false } user)
                return;

            var groups = user.Groups.Select(x => x.Alias).ToArray();

            if (groups.Length > 0
                && (await _userGroupService.GetAsync(groups)).Any(x => x.AllowedSections.Contains(SecuritySection.Alias, StringComparer.OrdinalIgnoreCase)))
                context.Succeed(requirement);
        }

        private IUser? GetUser(AuthorizationHandlerContext context)
        {
            if (context.User.Identity?.IsAuthenticated != true)
                return null;

            try
            {
                return _authorizationHelper.GetUmbracoUser(context.User);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }
}
