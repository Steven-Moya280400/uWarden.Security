namespace uWarden.Security.Routing
{
    public enum RouteRuleOperationStatus
    {
        Success,
        NotFound,

        Conflict,
        InvalidName,
        InvalidAction,
        InvalidPattern,

        ProtectedPath,
        InvalidTarget,
        InvalidStatusCode,
        InvalidMethods,

        RedirectLoop,
    }
}
