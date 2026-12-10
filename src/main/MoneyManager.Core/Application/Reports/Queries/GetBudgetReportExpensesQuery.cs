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
	public record GetBudgetReportExpensesQuery(
		Guid HouseholdId,
		string Month,
		string Currency,
		int? CategoryId,
		bool IncludeChildren) : IRequest<IReadOnlyList<BudgetReportExpense>>;

	public class GetBudgetReportExpensesHandler : IRequestHandler<GetBudgetReportExpensesQuery, IReadOnlyList<BudgetReportExpense>>
	{
		private readonly IExpenseRepository _expenses;
		private readonly IExpenseSplitRepository _splits;
		private readonly ICategoryRepository _categories;
		private readonly ILogger<GetBudgetReportExpensesHandler> _logger;

		public GetBudgetReportExpensesHandler(
			IExpenseRepository expenses,
			IExpenseSplitRepository splits,
			ICategoryRepository categories,
			ILogger<GetBudgetReportExpensesHandler> logger)
		{
			_expenses = expenses;
			_splits = splits;
			_categories = categories;
			_logger = logger;
		}

		public async Task<IReadOnlyList<BudgetReportExpense>> Handle(
			GetBudgetReportExpensesQuery request,
			CancellationToken cancellationToken)
		{
			var currency = GetBudgetReportHandler.CanonicalCurrency(request.Currency);
			var expenses = (await _expenses.ListForUser(request.HouseholdId, request.Month))
				.Where(expense => GetBudgetReportHandler.SameCurrency(expense, currency))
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
			var lines = BudgetReportBuilder.ListExpenses(
				expenses,
				splits,
				categories,
				request.CategoryId,
				request.IncludeChildren);
			_logger.LogDebug(
				"Listed {Count} {Currency} budget expenses for user {UserId} month {Month} category {CategoryId}",
				lines.Count,
				currency,
				request.HouseholdId,
				request.Month,
				request.CategoryId);
			return lines;
		}
	}

	public class GetBudgetReportExpensesQueryValidator : AbstractValidator<GetBudgetReportExpensesQuery>
	{
		public GetBudgetReportExpensesQueryValidator()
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
