namespace uWarden.Security
{
    public sealed class SecurityMiddlewareOptions
    {
        public bool Enabled { get; set; } = true;

        // HTTPS
        public bool EnforceHttps { get; set; }
        public bool IncludeSubDomains { get; set; }
        public bool HstsEnabled { get; set; }
        public int HstsMaxAge { get; set; } = 31536000;

        // Security Headers
        public bool XContentTypeOptionsEnabled { get; set; } = true;
        public bool XFrameOptionsEnabled { get; set; } = true;
        public string XFrameOptions { get; set; } = "SAMEORIGIN";

        public bool ReferrerPolicyEnabled { get; set; } = true;
        public string ReferrerPolicy { get; set; } = "strict-origin-when-cross-origin";

        public bool PermissionsPolicyEnabled { get; set; } = true;
        public string PermissionsPolicy { get; set; } = "camera=(), microphone=(), geolocation=()";

        // Content Security Policy
        public bool CspEnabled { get; set; }
        public bool CspReportOnly { get; set; }
        public string ContentSecurityPolicy { get; set; } = "";

        // Custom Headers
        public Dictionary<string, string> CustomHeaders { get; set; } = [];

        // Header removal
        public List<string> RemoveHeaders { get; set; } = ["X-Powered-By"];

        // IP Restrictions
        public bool IpRestrictionsEnabled { get; set; }
        public List<string> AllowedIps { get; set; } = [];
        public List<string> BlockedIps { get; set; } = [];

        // URL Restrictions
        public List<string> BlockedPaths { get; set; } = [];

        // HTTP Methods
        public bool MethodRestrictionsEnabled { get; set; }
        public List<string> AllowedMethods { get; set; } = ["GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS"];

        // Query String Filtering
        public bool QueryFilteringEnabled { get; set; }
        public List<string> BlockedQueryPatterns { get; set; } = [];

        // Request Filtering
        public long? MaxRequestBodySizeBytes { get; set; }
    }
}
