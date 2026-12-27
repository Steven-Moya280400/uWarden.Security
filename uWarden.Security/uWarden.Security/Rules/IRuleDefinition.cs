namespace uWarden.Security.Rules
{
    internal interface IRuleDefinition<TModel>
    {
        string ModuleAlias { get; }

        string TableName { get; }

        IEnumerable<TModel> Sort(IEnumerable<TModel> rules);

        void Normalize(TModel rule);

        RuleError? Validate(TModel rule);
    }
}
