using System.Collections.Generic;
using MoneyManager.Core.Models;
using MoneyManager.Core.Models.Input;

namespace MoneyManager.Core.Repositories
{
	public interface IExpenseRepository
	{
		Task<Expense?> Get(int id, Guid householdId);
		Task<IReadOnlyList<Expense>> ListForUser(Guid householdId, string? month = null);
		Task<IReadOnlyList<Expense>> ListForUserWithFilters(Guid householdId, int? paymentMethod = null, bool? datePaidNull = null, string? currency = null);
		Task<Expense?> Create(Guid householdId, Guid userId, CreateExpenseModel model);
		Task<UpdateExpenseResult> Update(int id, Guid householdId, Expense expense);
		Task<UpdateExpenseResult> Patch(int id, Guid householdId, Dictionary<string, object?> updates, DateTime? expectedModifiedDateTime);
		Task<bool> Delete(int id, Guid householdId);
		Task<bool> BulkUpdate(IEnumerable<int> ids, Guid householdId, Dictionary<string, object?> updates);
		Task<bool> BulkDelete(IEnumerable<int> ids, Guid householdId);
		/// <summary>
		/// Expenses whose calendar date is between <paramref name="fromDate"/> and <paramref name="toDate"/>, inclusive.
		/// A time on <c>ExpenseDate</c> still counts for that calendar day.
		/// </summary>
		Task<IReadOnlyList<Expense>> ListForUserInDateRange(Guid householdId, DateTime fromDate, DateTime toDate, int? paymentMethodId = null);
		Task<IReadOnlyList<Expense>> SearchForUser(
			Guid householdId,
			DateTime fromDate,
			DateTime toDate,
			string? search,
			IReadOnlyList<int>? categoryIds);
		Task<IReadOnlyList<LastImportDatesForPaymentMethod>> GetLastImportDates(Guid householdId, IReadOnlyList<int> paymentMethodIds);
	}
}
