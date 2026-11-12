using ERP.Domain.Entities.Expenses;

namespace ERP.Application.Repositories.Expenses;

/// <summary>
/// Persistence contract for <see cref="Expense"/>.
/// </summary>
public interface IExpenseRepository : IGenericRepository<Expense>
{
}
