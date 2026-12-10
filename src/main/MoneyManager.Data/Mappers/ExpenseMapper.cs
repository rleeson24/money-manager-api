using System.Data.Common;
using MoneyManager.Core.Constants;
using MoneyManager.Data.Models;

namespace MoneyManager.Data.Mappers
{
	public class ExpenseMapper : IExpenseMapper
	{
		public async ValueTask<DbExpense> FromDbReader(DbDataReader reader)
		{
			var paymentMethodOrdinal = reader.GetOrdinal("PaymentMethod");
			var categoryOrdinal = reader.GetOrdinal("Category");
			var currencyOrdinal = reader.GetOrdinal("Currency");
			var createdByOrdinal = reader.GetOrdinal("CreatedBy");
			var createdBy = reader.GetString(createdByOrdinal);
			return new DbExpense
			{
				Expense_I = reader.GetInt32(reader.GetOrdinal("Expense_I")),
				ExpenseDate = reader.GetDateTime(reader.GetOrdinal("ExpenseDate")),
				Expense = reader.GetString(reader.GetOrdinal("Expense")),
				Amount = reader.GetDecimal(reader.GetOrdinal("Amount")),
				Currency = reader.IsDBNull(currencyOrdinal) ? CurrencyConstants.Default : reader.GetString(currencyOrdinal),
				PaymentMethod = reader.IsDBNull(paymentMethodOrdinal) ? null : reader.GetInt32(paymentMethodOrdinal),
				Category = reader.IsDBNull(categoryOrdinal) ? null : reader.GetInt32(categoryOrdinal),
				DatePaid = reader.IsDBNull(reader.GetOrdinal("DatePaid")) ? null : reader.GetDateTime(reader.GetOrdinal("DatePaid")),
				UserId = reader.GetGuid(reader.GetOrdinal("UserId")),
				HouseholdId = reader.GetGuid(reader.GetOrdinal("HouseholdId")),
				CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate")),
				ModifiedDate = reader.GetDateTime(reader.GetOrdinal("ModifiedDate")),
				IsSplit = reader.GetBoolean(reader.GetOrdinal("IsSplit")),
				ExcludeFromCredit = reader.GetBoolean(reader.GetOrdinal("ExcludeFromCredit")),
				CreatedBy = createdBy
			};
		}
	}
}
