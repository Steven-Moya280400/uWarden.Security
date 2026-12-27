namespace uWarden.Security.Rules
{
    public sealed record RuleError(string Code, string Detail, string? Field = null)
    {
        public static readonly RuleError NotFound = new("NotFound", "The rule does not exist.");

        public static readonly RuleError Conflict =
            new("Conflict", "Somebody else made changes. Load them again before saving.");
    }

    public sealed record RuleResult<TModel>(TModel? Rule, RuleError? Error)
        where TModel : class
    {
        public static implicit operator RuleResult<TModel>(TModel rule) => new(rule, null);

        public static implicit operator RuleResult<TModel>(RuleError error) => new(null, error);
    }
}
