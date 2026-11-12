using ERP.Application.Repositories.Expenses;
using ERP.Domain.Entities.Expenses;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Repositories.Expenses;

/// <summary>
/// EF Core implementation of <see cref="IExpenseCategoryRepository"/>.
/// </summary>
public sealed class ExpenseCategoryRepository
    : GenericRepository<ExpenseCategory>, IExpenseCategoryRepository
{
    public ExpenseCategoryRepository(FinoraDbContext context) : base(context)
    {
    }
}
