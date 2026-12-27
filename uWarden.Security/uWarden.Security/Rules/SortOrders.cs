namespace uWarden.Security.Rules
{
    internal static class SortOrders
    {
        public static int Next(IEnumerable<int> others)
            => (int)Math.Min(others.DefaultIfEmpty(0).Max() + 10L, int.MaxValue);
    }
}
