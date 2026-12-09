using System.Linq.Expressions;

namespace Finance.Features.Invoices;

// Filters a query by a MonthScope in the database: the rows of the cards by the invoice period of each card,
// the rows of any other account by the calendar month
public static class MonthScopeQuery
{
    public static IQueryable<T> InScope<T>(
        this IQueryable<T> query,
        MonthScope scope,
        Expression<Func<T, Guid>> account,
        Expression<Func<T, DateOnly>> date)
    {
        var row = Expression.Parameter(typeof(T), "row");
        var accountOf = new Replace(account.Parameters[0], row).Visit(account.Body);
        var dateOf = new Replace(date.Parameters[0], row).Visit(date.Body);

        Expression Between(DateOnly from, DateOnly to) => Expression.AndAlso(
            Expression.GreaterThanOrEqual(dateOf, Expression.Constant(from)),
            Expression.LessThanOrEqual(dateOf, Expression.Constant(to)));

        var filter = Between(scope.From, scope.To);
        foreach (var card in scope.Cards)
        {
            filter = Expression.AndAlso(filter, Expression.NotEqual(accountOf, Expression.Constant(card)));
        }
        foreach (var period in scope.Periods)
        {
            filter = Expression.OrElse(filter, Expression.AndAlso(
                Expression.Equal(accountOf, Expression.Constant(period.AccountId)),
                Between(period.From, period.To)));
        }

        return query.Where(Expression.Lambda<Func<T, bool>>(filter, row));
    }

    private sealed class Replace(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
    }
}
