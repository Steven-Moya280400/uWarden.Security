using System.Net;
using uWarden.Security.Rules;

namespace uWarden.Security.Settings
{
    public sealed record SecuritySettings(SecurityMiddlewareOptions Values, int Version);

    public sealed record SettingsCaller(Guid UserKey, IPAddress? IpAddress, bool IsHttps);

    public sealed record SettingsResult(SecuritySettings? Settings, RuleError? Error = null);

    public interface ISecuritySettingsService
    {
        Task<SecuritySettings> GetAsync();

        Task<SettingsResult> SaveAsync(SecurityMiddlewareOptions values, int version, SettingsCaller caller);
    }
}
