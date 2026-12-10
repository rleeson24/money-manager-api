using System;
using System.Collections.Generic;
using System.Linq;
using MoneyManager.Core.Models;
using MoneyManager.Core.Models.Input;
using MoneyManager.Core.Repositories;

namespace MoneyManager.Data.Repositories
{
	public class InMemoryExpenseSplitRepository : IExpenseSplitRepository
	{
		private readonly InMemoryStore _store;

		public InMemoryExpenseSplitRepository(InMemoryStore store)
		{
			_store = store;
		}

		public Task<IReadOnlyList<ExpenseSplit>> GetByExpenseId(int expense_I, Guid householdId) =>
			Task.FromResult(_store.GetSplitsByExpenseId(expense_I, householdId));

		public Task<IReadOnlyList<ExpenseSplit>> ListByExpenseIds(Guid householdId, IReadOnlyList<int> expenseIds) =>
			Task.FromResult(_store.GetSplitsByExpenseIds(expenseIds, householdId));

		public Task<ExpenseSplit?> Get(int id, Guid householdId) =>
			Task.FromResult(_store.GetSplitById(id, householdId));

		public Task<ExpenseSplit?> Create(Guid householdId, Guid userId, CreateOrUpdateExpenseSplitModel model)
		{
			if (!_store.ExpenseOwnedBy(model.Expense_I, householdId))
				return Task.FromResult<ExpenseSplit?>(null);

			var split = new ExpenseSplit
			{
				Id = 0,
				Expense_I = model.Expense_I,
				Description = model.Description,
				Amount = model.Amount,
				Category = model.Category,
				CreatedDateTime = DateTime.UtcNow,
				UserId = userId
			};
			var added = _store.AddSplit(model.Expense_I, householdId, split);
			return Task.FromResult<ExpenseSplit?>(added);
		}

		public Task<ExpenseSplit?> Update(int id, Guid householdId, CreateOrUpdateExpenseSplitModel model)
		{
			var existing = _store.GetSplitById(id, householdId);
			if (existing == null) return Task.FromResult<ExpenseSplit?>(null);
			if (!_store.ExpenseOwnedBy(model.Expense_I, householdId))
				return Task.FromResult<ExpenseSplit?>(null);

			var updated = new ExpenseSplit
			{
				Id = existing.Id,
				Expense_I = model.Expense_I,
				Description = model.Description,
				Amount = model.Amount,
				Category = model.Category,
				CreatedDateTime = existing.CreatedDateTime,
				UserId = existing.UserId
			};
			if (!_store.UpdateSplit(id, householdId, updated))
				return Task.FromResult<ExpenseSplit?>(null);
			return Task.FromResult<ExpenseSplit?>(updated);
		}

		public Task<bool> Delete(int id, Guid householdId) =>
			Task.FromResult(_store.RemoveSplit(id, householdId));

		public Task<ReplaceSplitsResult> ReplaceByExpenseId(int expense_I, Guid householdId, Guid userId, decimal parentAmount, IReadOnlyList<ReplaceExpenseSplitItemModel> items)
		{
			if (!_store.ExpenseOwnedBy(expense_I, householdId))
				return Task.FromResult(ReplaceSplitsResult.Failure("Expense not found."));

			var sum = items.Aggregate(0m, (a, i) => a + i.Amount);
			if (items.Count > 0 && Math.Abs(sum - parentAmount) > 0.005m)
				return Task.FromResult(ReplaceSplitsResult.Failure("Split amounts must add up to the expense total."));

			_store.RemoveSplitsByExpenseId(expense_I, householdId);
			var now = DateTime.UtcNow;
			var created = new List<ExpenseSplit>();
			foreach (var item in items)
			{
				var split = _store.AddSplit(expense_I, householdId, new ExpenseSplit
				{
					Id = 0,
					Expense_I = expense_I,
					Description = item.Description,
					Amount = item.Amount,
					Category = item.Category,
					CreatedDateTime = now,
					UserId = userId
				});
				created.Add(split);
			}
			return Task.FromResult(ReplaceSplitsResult.Success(created));
		}
	}
}
