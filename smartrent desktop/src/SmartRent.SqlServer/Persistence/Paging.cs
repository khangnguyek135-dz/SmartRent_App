using System.Linq.Expressions;

namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit : IPageRepository
{
    private IQueryable<T> Rows<T>() where T : Entity => Database.Set<T>().AsNoTracking();

    private static IQueryable<T> Search<T>(IQueryable<T> source, string? text, Expression<Func<T, string>> fields)
    {
        foreach (var term in TextSearch.Normalize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            Expression<Func<string, bool>> matches = value =>
                EF.Functions.Collate(value.Replace("Đ", "D").Replace("đ", "d"), "Latin1_General_100_CI_AI").Contains(term);
            var body = new Substitute(matches.Parameters[0], fields.Body).Visit(matches.Body);
            source = source.Where(Expression.Lambda<Func<T, bool>>(body, fields.Parameters));
        }
        return source;
    }

    private sealed class Substitute(ParameterExpression parameter, Expression replacement) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == parameter ? replacement : base.VisitParameter(node);
    }

    private static async Task<PagedResult<TResult>> Fetch<T, TResult>(IOrderedQueryable<T> rows, ListQuery q,
        Func<T, TResult> map, CancellationToken ct)
    {
        int count = await rows.CountAsync(ct);
        int size = Math.Clamp(q.PageSize, 1, 200);
        int index = Math.Clamp(q.PageIndex, 0, Math.Max(0, (count - 1) / size));
        var page = await rows.Skip(index * size).Take(size).ToListAsync(ct);
        return new PagedResult<TResult>(page.Select(map).ToArray(), count, index, size);
    }
}
