using System;
using System.Collections.Generic;
using System.Linq;
using MoneyManager.Core.Constants;
using MoneyManager.Core.Models;
using MoneyManager.Core.Models.Input;
using MoneyManager.Core.Repositories;
using MoneyManager.Core.Utilities;
using Microsoft.Extensions.Options;

namespace MoneyManager.Data.Repositories
{
	/// <summary>
	/// In-memory mutable store for development. Seeded from MockData; all mutations are process-local.
	/// Thread-safe for concurrent requests. Expenses and splits are scoped by household id.
	/// </summary>
	public class InMemoryStore
	{
		private readonly object _lock = new();
		private readonly List<Expense> _expenses;
		private readonly Dictionary<int, Guid> _expenseOwners;
		private readonly List<ExpenseSplit> _expenseSplits;
		private readonly List<Category> _categories;
		private readonly List<HouseholdMember> _householdMembers = new();
		private readonly ICategoryTreeService _categoryTreeService;
		private int _nextExpenseId;
		private int _nextSplitId;
		private int _nextCategoryId;

		public InMemoryStore(IOptions<DataOptions> dataOptions, ICategoryTreeService categoryTreeService)
		{
			_categoryTreeService = categoryTreeService;
			var seedUserId = ResolveSeedUserId(dataOptions.Value.AspireSeedUserId);
			_expenses = MockData.Expenses.Select(e => new Expense
			{
				Expense_I = e.Expense_I,
				ExpenseDate = e.ExpenseDate,
				ExpenseDescription = e.ExpenseDescription,
				Amount = e.Amount,
				Currency = e.Currency,
				PaymentMethod = e.PaymentMethod,
				Category = e.Category,
				DatePaid = e.DatePaid,
				CreatedDateTime = e.CreatedDateTime,
				ModifiedDateTime = e.ModifiedDateTime,
				IsSplit = e.IsSplit,
				ExcludeFromCredit = e.ExcludeFromCredit,
				CreatedBy = e.CreatedBy,
				UserId = seedUserId
			}).ToList();
			_expenseOwners = new Dictionary<int, Guid>();
			foreach (var e in _expenses)
				_expenseOwners[e.Expense_I] = seedUserId;

			_categories = LegacyCategorySeed.Categories.Select(c => new Category
			{
				Category_I = c.Category_I,
				Name = c.Name,
				ParentCategory_I = c.ParentCategory_I,
				Required = c.Required,
				Archived = c.Archived
			}).ToList();
			_nextCategoryId = _categories.Count > 0 ? _categories.Max(c => c.Category_I) + 1 : 1;

			_nextExpenseId = _expenses.Count > 0 ? _expenses.Count + 1 : 1;
			foreach (var e in _expenses)
			{
				if (e.Expense_I >= _nextExpenseId)
					_nextExpenseId = e.Expense_I + 1;
			}
			_expenseSplits = MockData.ExpenseSplits.Select(s => new ExpenseSplit
			{
				Id = s.Id,
				Expense_I = s.Expense_I,
				Description = s.Description,
				Amount = s.Amount,
				Category = s.Category,
				CreatedDateTime = s.CreatedDateTime,
				UserId = seedUserId
			}).ToList();
			_nextSplitId = _expenseSplits.Count > 0 ? _expenseSplits.Count + 1 : 1;
			foreach (var s in _expenseSplits)
			{
				if (s.Id >= _nextSplitId)
					_nextSplitId = s.Id + 1;
			}
		}

		private static Guid ResolveSeedUserId(string? configured) =>
			Guid.TryParse(configured, out var parsed) ? parsed : Guid.Parse(AspireConstants.DefaultSeedUserId);

		public IReadOnlyList<Category> GetCategories()
		{
			lock (_lock)
				return FinalizeCategories(_categories);
		}

		public Category? GetCategoryById(int id)
		{
			lock (_lock)
				return FinalizeCategories(_categories).FirstOrDefault(c => c.Category_I == id);
		}

		public CategoryMutationResult CreateCategory(CreateCategoryModel model)
		{
			lock (_lock)
			{
				var id = _nextCategoryId++;
				var cat = new Category
				{
					Category_I = id,
					Name = model.Name.Trim(),
					ParentCategory_I = model.ParentCategory_I,
					Required = model.Required,
					Archived = false
				};
				_categories.Add(cat);
				return CategoryMutationResult.Success(FinalizeCategories(_categories).First(c => c.Category_I == id));
			}
		}

		public CategoryMutationResult UpdateCategory(int id, UpdateCategoryModel model)
		{
			lock (_lock)
			{
				var idx = _categories.FindIndex(c => c.Category_I == id);
				if (idx < 0)
					return CategoryMutationResult.NotFound();

				var cat = _categories[idx];
				if (model.Name != null)
					cat.Name = model.Name.Trim();
				if (model.ClearParent == true)
					cat.ParentCategory_I = null;
				else if (model.ParentCategory_I.HasValue)
					cat.ParentCategory_I = model.ParentCategory_I;
				if (model.Required.HasValue)
					cat.Required = model.Required.Value;
				if (model.Archived.HasValue)
					cat.Archived = model.Archived.Value;

				return CategoryMutationResult.Success(FinalizeCategories(_categories).First(c => c.Category_I == id));
			}
		}

		public CategoryDeleteResult DeleteCategory(int id)
		{
			lock (_lock)
			{
				var idx = _categories.FindIndex(c => c.Category_I == id);
				if (idx < 0)
					return CategoryDeleteResult.NotFound();

				_categories.RemoveAt(idx);
				return CategoryDeleteResult.Ok();
			}
		}

		public bool IsCategoryInUse(int categoryId)
		{
			lock (_lock)
				return _expenses.Any(e => e.Category == categoryId)
					|| _expenseSplits.Any(s => s.Category == categoryId);
		}

		private IReadOnlyList<Category> FinalizeCategories(List<Category> categories) =>
			_categoryTreeService.PrepareForDisplay(categories);

		public Guid? FindHouseholdId(Guid objectId, string? normalizedEmail)
		{
			lock (_lock)
			{
				var byObjectId = _householdMembers.Find(m => m.ObjectId == objectId);
				if (byObjectId != null)
					return byObjectId.HouseholdId;
				if (string.IsNullOrWhiteSpace(normalizedEmail))
					return null;
				return _householdMembers.Find(m => string.Equals(m.Email, normalizedEmail, StringComparison.Ordinal))?.HouseholdId;
			}
		}

		public void AddHouseholdMember(Guid objectId, Guid householdId, string? email = null)
		{
			lock (_lock)
			{
				_householdMembers.RemoveAll(m => m.ObjectId == objectId);
				_householdMembers.Add(new HouseholdMember
				{
					ObjectId = objectId,
					HouseholdId = householdId,
					Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant()
				});
			}
		}

		public IReadOnlyList<PaymentMethod> PaymentMethods => MockData.PaymentMethods;

		public IReadOnlyList<Expense> GetExpensesForUser(Guid householdId)
		{
			lock (_lock)
				return _expenses.Where(e => IsOwnedBy(e.Expense_I, householdId)).ToList();
		}

		public Expense? GetExpenseById(int id, Guid householdId)
		{
			lock (_lock)
			{
				if (!IsOwnedBy(id, householdId))
					return null;
				return _expenses.Find(e => e.Expense_I == id);
			}
		}

		public bool ExpenseOwnedBy(int expenseId, Guid householdId)
		{
			lock (_lock)
				return IsOwnedBy(expenseId, householdId);
		}

		public List<Expense> GetExpensesFiltered(Guid householdId, string? month, int? paymentMethod, bool? datePaidNull, string? currency = null)
		{
			lock (_lock)
			{
				var list = _expenses.Where(e => IsOwnedBy(e.Expense_I, householdId));
				if (!string.IsNullOrEmpty(month))
					list = list.Where(e => e.ExpenseDate.ToString("yyyy-MM") == month);
				if (paymentMethod.HasValue)
					list = list.Where(e => e.PaymentMethod == paymentMethod.Value);
				if (datePaidNull == true)
					list = list.Where(e => e.DatePaid == null);
				if (!string.IsNullOrWhiteSpace(currency))
					list = list.Where(e => string.Equals(e.Currency ?? CurrencyConstants.Default, currency, StringComparison.OrdinalIgnoreCase));
				return list.OrderBy(e => e.ExpenseDate).ToList();
			}
		}

		public Expense AddExpense(Guid householdId, Expense expense)
		{
			lock (_lock)
			{
				int id;
				if (expense.Expense_I > 0)
				{
					id = expense.Expense_I;
					_expenses.Add(expense);
					_expenseOwners[id] = householdId;
					return expense;
				}
				id = _nextExpenseId++;
				var added = new Expense
				{
					Expense_I = id,
					ExpenseDate = expense.ExpenseDate,
					ExpenseDescription = expense.ExpenseDescription,
					Amount = expense.Amount,
					PaymentMethod = expense.PaymentMethod,
					Category = expense.Category,
					DatePaid = expense.DatePaid,
					CreatedDateTime = expense.CreatedDateTime,
					ModifiedDateTime = expense.ModifiedDateTime,
					IsSplit = expense.IsSplit,
					ExcludeFromCredit = expense.ExcludeFromCredit,
					UserId = expense.UserId,
					CreatedBy = expense.CreatedBy
				};
				_expenses.Add(added);
				_expenseOwners[id] = householdId;
				return added;
			}
		}

		public bool UpdateExpense(int id, Guid householdId, Expense expense)
		{
			lock (_lock)
			{
				if (!IsOwnedBy(id, householdId))
					return false;
				var idx = _expenses.FindIndex(e => e.Expense_I == id);
				if (idx < 0) return false;
				_expenses[idx] = expense;
				return true;
			}
		}

		public bool RemoveExpense(int id, Guid householdId)
		{
			lock (_lock)
			{
				if (!IsOwnedBy(id, householdId))
					return false;
				var idx = _expenses.FindIndex(e => e.Expense_I == id);
				if (idx < 0) return false;
				_expenses.RemoveAt(idx);
				_expenseOwners.Remove(id);
				_expenseSplits.RemoveAll(s => s.Expense_I == id);
				return true;
			}
		}

		public int RemoveExpenses(IEnumerable<int> ids, Guid householdId)
		{
			var idSet = ids.ToHashSet();
			lock (_lock)
			{
				var ownedIds = idSet.Where(id => IsOwnedBy(id, householdId)).ToHashSet();
				var removed = _expenses.RemoveAll(e => ownedIds.Contains(e.Expense_I));
				foreach (var id in ownedIds)
					_expenseOwners.Remove(id);
				_expenseSplits.RemoveAll(s => ownedIds.Contains(s.Expense_I));
				return removed;
			}
		}

		public int UpdateExpenses(IEnumerable<int> ids, Guid householdId, Action<Expense> update)
		{
			lock (_lock)
			{
				var idSet = ids.ToHashSet();
				var count = 0;
				foreach (var e in _expenses.Where(e => idSet.Contains(e.Expense_I) && IsOwnedBy(e.Expense_I, householdId)))
				{
					update(e);
					count++;
				}
				return count;
			}
		}

		public IReadOnlyList<ExpenseSplit> GetSplitsByExpenseId(int expense_I, Guid householdId)
		{
			lock (_lock)
			{
				if (!IsOwnedBy(expense_I, householdId))
					return Array.Empty<ExpenseSplit>();
				return _expenseSplits.Where(s => s.Expense_I == expense_I).OrderBy(s => s.Id).ToList();
			}
		}

		public IReadOnlyList<ExpenseSplit> GetSplitsByExpenseIds(IReadOnlyList<int> expenseIds, Guid householdId)
		{
			lock (_lock)
			{
				if (expenseIds.Count == 0)
					return Array.Empty<ExpenseSplit>();
				var idSet = expenseIds.ToHashSet();
				return _expenseSplits
					.Where(s => idSet.Contains(s.Expense_I) && IsOwnedBy(s.Expense_I, householdId))
					.OrderBy(s => s.Id)
					.ToList();
			}
		}

		public ExpenseSplit? GetSplitById(int id, Guid householdId)
		{
			lock (_lock)
			{
				var split = _expenseSplits.FirstOrDefault(s => s.Id == id);
				if (split == null || !IsOwnedBy(split.Expense_I, householdId))
					return null;
				return split;
			}
		}

		public ExpenseSplit AddSplit(int expense_I, Guid householdId, ExpenseSplit split)
		{
			lock (_lock)
			{
				if (!IsOwnedBy(expense_I, householdId))
					throw new InvalidOperationException("Cannot add split for expense not owned by user.");
				var id = split.Id > 0 ? split.Id : _nextSplitId++;
				var s = new ExpenseSplit
				{
					Id = id,
					Expense_I = expense_I,
					Description = split.Description,
					Amount = split.Amount,
					Category = split.Category,
					CreatedDateTime = split.CreatedDateTime,
					UserId = split.UserId
				};
				_expenseSplits.Add(s);
				if (id >= _nextSplitId) _nextSplitId = id + 1;
				return s;
			}
		}

		public bool UpdateSplit(int id, Guid householdId, ExpenseSplit split)
		{
			lock (_lock)
			{
				var existing = _expenseSplits.FirstOrDefault(s => s.Id == id);
				if (existing == null || !IsOwnedBy(existing.Expense_I, householdId))
					return false;
				var idx = _expenseSplits.FindIndex(s => s.Id == id);
				_expenseSplits[idx] = split;
				return true;
			}
		}

		public bool RemoveSplit(int id, Guid householdId)
		{
			lock (_lock)
			{
				var existing = _expenseSplits.FirstOrDefault(s => s.Id == id);
				if (existing == null || !IsOwnedBy(existing.Expense_I, householdId))
					return false;
				return _expenseSplits.RemoveAll(s => s.Id == id) > 0;
			}
		}

		public bool RemoveSplitsByExpenseId(int expense_I, Guid householdId)
		{
			lock (_lock)
			{
				if (!IsOwnedBy(expense_I, householdId))
					return false;
				_expenseSplits.RemoveAll(s => s.Expense_I == expense_I);
				return true;
			}
		}

		private bool IsOwnedBy(int expenseId, Guid householdId) =>
			_expenseOwners.TryGetValue(expenseId, out var owner) && owner == householdId;
	}
}
