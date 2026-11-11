using ERP.Domain.Entities.Expenses;

namespace ERP.Application.Repositories.Expenses;

/// <summary>
/// Persistence contract for <see cref="ExpenseCategory"/>.
/// </summary>
/// <remarks>
/// The standard generic operations are sufficient here; no custom query is
/// required because filtering and sorting are expressed as expressions by the
/// application service.
/// </remarks>
public interface IExpenseCategoryRepository : IGenericRepository<ExpenseCategory>
{
}
