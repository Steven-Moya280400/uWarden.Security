namespace uWarden.Security
{
    public sealed class SecurityMiddlewareOptions
    {
        public const string SectionName = "uWarden:Security";

        public bool Enabled { get; set; } = true;

        public bool SafeMode { get; set; }

        public bool EnforceHttps { get; set; }
        public bool IncludeSubDomains { get; set; }
        public bool HstsEnabled { get; set; }
        public int HstsMaxAge { get; set; } = 31536000;

        public bool XContentTypeOptionsEnabled { get; set; } = true;
        public bool XFrameOptionsEnabled { get; set; } = true;
        public string XFrameOptions { get; set; } = "SAMEORIGIN";

        public bool ReferrerPolicyEnabled { get; set; } = true;
        public string ReferrerPolicy { get; set; } = "strict-origin-when-cross-origin";

        public bool PermissionsPolicyEnabled { get; set; } = true;
        public string PermissionsPolicy { get; set; } = "camera=(), microphone=(), geolocation=()";

        public bool CspEnabled { get; set; }
        public bool CspReportOnly { get; set; }
        public string ContentSecurityPolicy { get; set; } = "";

        public bool CspIncludesBackOffice { get; set; }

        public Dictionary<string, string> CustomHeaders { get; set; } = [];

        public List<string> RemoveHeaders { get; set; } = ["X-Powered-By"];

        public bool IpRestrictionsEnabled { get; set; }
        public List<string> AllowedIps { get; set; } = [];
        public List<string> BlockedIps { get; set; } = [];

        public List<string> BlockedPaths { get; set; } = [];

        public bool MethodRestrictionsEnabled { get; set; }
        public List<string> AllowedMethods { get; set; } = [];

        internal static readonly string[] DefaultAllowedMethods = ["GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS"];

        public bool QueryFilteringEnabled { get; set; }
        public List<string> BlockedQueryPatterns { get; set; } = [];

        public long? MaxRequestBodySizeBytes { get; set; }
    }
}
