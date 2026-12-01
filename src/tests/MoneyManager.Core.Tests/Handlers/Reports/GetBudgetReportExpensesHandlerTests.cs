using Moq;
using MoneyManager.Core.Application.Reports.Queries;
using MoneyManager.Core.Constants;
using MoneyManager.Core.Models;
using MoneyManager.Core.Models.Reports;
using MoneyManager.Core.Repositories;
using MoneyManager.Tests.Utilities;
using Xunit;

namespace MoneyManager.Core.Tests.Handlers.Reports;

public class GetBudgetReportExpensesHandlerTests : HandlerBase<GetBudgetReportExpensesHandler>
{
	private Mock<IExpenseRepository> _expenses => MockFor<IExpenseRepository>();
	private Mock<IExpenseSplitRepository> _splits => MockFor<IExpenseSplitRepository>();
	private Mock<ICategoryRepository> _categories => MockFor<ICategoryRepository>();

	protected readonly Guid _userId;
	protected readonly CancellationToken _ct;
	protected IReadOnlyList<BudgetReportExpense>? _result;

	public GetBudgetReportExpensesHandlerTests()
	{
		_userId = Fixture.Create<Guid>();
		_ct = CancellationToken.None;
	}

	public class UsdLines_Setup : GetBudgetReportExpensesHandlerTests
	{
		public UsdLines_Setup()
		{
			_expenses.Setup(r => r.ListForUser(_userId, "2026-03")).ReturnsAsync(new List<Expense>
			{
				new()
				{
					Expense_I = 1,
					Amount = 10m,
					Category = 6,
					Currency = "USD",
					ExpenseDescription = "Store",
					ExpenseDate = new DateTime(2026, 3, 2)
				},
				new()
				{
					Expense_I = 2,
					Amount = 40m,
					Category = 6,
					Currency = "COP",
					ExpenseDescription = "Mercado",
					ExpenseDate = new DateTime(2026, 3, 3)
				}
			});
			_categories.Setup(r => r.GetAll(false)).ReturnsAsync(new List<Category>
			{
				new() { Category_I = 6, Name = "Groceries" }
			});
		}

		protected override async Task ExecuteTestMethodAsync()
		{
			_result = await SubjectUnderTest.Handle(
				new GetBudgetReportExpensesQuery(_userId, "2026-03", CurrencyConstants.Default, 6, false),
				_ct);
		}
	}

	public class UsdLines : IClassFixture<UsdLines_Setup>
	{
		private readonly UsdLines_Setup _fixture;

		public UsdLines(UsdLines_Setup fixture) => _fixture = fixture;

		[Fact]
		public void ExcludesOtherCurrencies()
		{
			var line = Assert.Single(_fixture._result!);
			Assert.Equal("Store", line.Description);
			Assert.Equal(10m, line.Amount);
			Assert.Equal("Groceries", line.CategoryName);
		}

		[Fact]
		public void DoesNotLoadSplitsWhenNoneRemain()
		{
			_fixture._splits.Verify(
				r => r.ListByExpenseIds(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<int>>()),
				Times.Never);
		}
	}
}
