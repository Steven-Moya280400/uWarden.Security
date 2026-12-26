using Microsoft.AspNetCore.Http;

namespace uWarden.Security.Configuration
{
    internal static class BackOfficePaths
    {
        private static readonly PathString[] Paths = ["/umbraco", "/App_Plugins"];

        private static readonly PathString[] PublicPaths = ["/umbraco/delivery", "/umbraco/surface", "/umbraco/api"];

        public static bool Contains(PathString path)
            => Paths.Any(x => path.StartsWithSegments(x, StringComparison.OrdinalIgnoreCase))
                && !PublicPaths.Any(x => path.StartsWithSegments(x, StringComparison.OrdinalIgnoreCase));
    }
}
