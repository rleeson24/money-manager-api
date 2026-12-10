using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using MoneyManager.Core.Constants;
using MoneyManager.Core.Models;
using MoneyManager.Core.Models.Reports;
using MoneyManager.Core.Reports;
using MoneyManager.Core.Repositories;

namespace MoneyManager.Core.Application.Reports.Queries
{
	public record GetBudgetReportQuery(Guid HouseholdId, string Month, string Currency) : IRequest<BudgetReport>;

	public class GetBudgetReportHandler : IRequestHandler<GetBudgetReportQuery, BudgetReport>
	{
		private readonly IExpenseRepository _expenses;
		private readonly IExpenseSplitRepository _splits;
		private readonly ICategoryRepository _categories;
		private readonly ILogger<GetBudgetReportHandler> _logger;

		public GetBudgetReportHandler(
			IExpenseRepository expenses,
			IExpenseSplitRepository splits,
			ICategoryRepository categories,
			ILogger<GetBudgetReportHandler> logger)
		{
			_expenses = expenses;
			_splits = splits;
			_categories = categories;
			_logger = logger;
		}

		public async Task<BudgetReport> Handle(GetBudgetReportQuery request, CancellationToken cancellationToken)
		{
			var currency = CanonicalCurrency(request.Currency);
			var expenses = (await _expenses.ListForUser(request.HouseholdId, request.Month))
				.Where(expense => SameCurrency(expense, currency))
				.ToList();
			var splitExpenseIds = expenses
				.Where(e => e.IsSplit)
				.Select(e => e.Expense_I)
				.Distinct()
				.ToList();
			var splits = splitExpenseIds.Count == 0
				? Array.Empty<ExpenseSplit>()
				: await _splits.ListByExpenseIds(request.HouseholdId, splitExpenseIds);
			var categories = await _categories.GetAll(activeOnly: false);
			var report = BudgetReportBuilder.Build(request.Month, expenses, splits, categories);
			report.Currency = currency;
			_logger.LogDebug(
				"Built {Currency} budget report for user {UserId} month {Month}: {CategoryCount} categories, spent {TotalSpent}",
				currency,
				request.HouseholdId,
				request.Month,
				report.Categories.Count,
				report.TotalSpent);
			return report;
		}

		/// <summary>Blank currency is stored as USD. Comparison ignores case.</summary>
		internal static string CanonicalCurrency(string? currency) =>
			string.Equals(currency?.Trim(), CurrencyConstants.Cop, StringComparison.OrdinalIgnoreCase)
				? CurrencyConstants.Cop
				: CurrencyConstants.Default;

		internal static bool SameCurrency(Expense expense, string currency)
		{
			var value = string.IsNullOrWhiteSpace(expense.Currency)
				? CurrencyConstants.Default
				: expense.Currency.Trim();
			return string.Equals(value, currency, StringComparison.OrdinalIgnoreCase);
		}
	}

	public class GetBudgetReportQueryValidator : AbstractValidator<GetBudgetReportQuery>
	{
		public GetBudgetReportQueryValidator()
		{
			RuleFor(x => x.HouseholdId).NotEmpty();
			RuleFor(x => x.Month)
				.NotEmpty()
				.Matches(@"^\d{4}-(0[1-9]|1[0-2])$")
				.WithMessage("Month must be yyyy-MM.");
			RuleFor(x => x.Currency)
				.Must(currency =>
					string.Equals(currency, CurrencyConstants.Default, StringComparison.OrdinalIgnoreCase)
					|| string.Equals(currency, CurrencyConstants.Cop, StringComparison.OrdinalIgnoreCase))
				.WithMessage("Currency must be USD or COP.");
		}
	}
}
