using ERP.Application.Repositories.Expenses;
using ERP.Domain.Entities.Expenses;
using ERP.Infrastructure.Persistence.Context;

namespace ERP.Infrastructure.Persistence.Repositories.Expenses;

/// <summary>
/// EF Core implementation of <see cref="IExpenseRepository"/>.
/// </summary>
public sealed class ExpenseRepository : GenericRepository<Expense>, IExpenseRepository
{
    public ExpenseRepository(FinoraDbContext context) : base(context)
    {
    }
}
