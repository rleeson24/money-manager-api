using System.Collections.Generic;
using MoneyManager.Core.Models;
using MoneyManager.Core.Models.Input;

namespace MoneyManager.Core.Repositories
{
	public interface IExpenseSplitRepository
	{
		Task<IReadOnlyList<ExpenseSplit>> GetByExpenseId(int expense_I, Guid householdId);
		/// <summary>Splits for the given expenses in the household. Unknown ids are ignored.</summary>
		Task<IReadOnlyList<ExpenseSplit>> ListByExpenseIds(Guid householdId, IReadOnlyList<int> expenseIds);
		Task<ExpenseSplit?> Get(int id, Guid householdId);
		Task<ExpenseSplit?> Create(Guid householdId, Guid userId, CreateOrUpdateExpenseSplitModel model);
		Task<ExpenseSplit?> Update(int id, Guid householdId, CreateOrUpdateExpenseSplitModel model);
		Task<bool> Delete(int id, Guid householdId);
		Task<ReplaceSplitsResult> ReplaceByExpenseId(int expense_I, Guid householdId, Guid userId, decimal parentAmount, IReadOnlyList<ReplaceExpenseSplitItemModel> items);
	}
}
