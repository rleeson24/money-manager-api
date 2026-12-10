using MoneyManager.Core.Models.Input;
using MoneyManager.Data.Repositories;
using Xunit;

namespace MoneyManager.Data.Tests.Repositories;

public class HouseholdAccessTests
{
	[Fact]
	public async Task FindHouseholdId_MatchesObjectIdThenEmail()
	{
		var store = new InMemoryRepositoryFixture().CreateStore();
		var householdId = Guid.NewGuid();
		var objectId = Guid.NewGuid();
		store.AddHouseholdMember(objectId, householdId, "Spouse@Example.com");
		var members = new InMemoryHouseholdMemberRepository(store);

		Assert.Equal(householdId, await members.FindHouseholdId(objectId, null));
		Assert.Equal(householdId, await members.FindHouseholdId(Guid.NewGuid(), "spouse@example.com"));
		Assert.Null(await members.FindHouseholdId(Guid.NewGuid(), "other@example.com"));
	}

	[Fact]
	public async Task MembersShareExpensesAndSplits_OutsiderCannot_CreatorIsKept()
	{
		var fixture = new InMemoryRepositoryFixture();
		var store = fixture.CreateStore();
		var householdId = Guid.NewGuid();
		var owner = Guid.NewGuid();
		var spouse = Guid.NewGuid();
		var outsider = Guid.NewGuid();
		store.AddHouseholdMember(owner, householdId);
		store.AddHouseholdMember(spouse, householdId);

		var expenses = fixture.CreateExpenseRepository(store);
		var splits = fixture.CreateExpenseSplitRepository(store);
		var created = await expenses.Create(householdId, owner, new CreateExpenseModel
		{
			ExpenseDate = new DateTime(2026, 4, 1),
			Expense = "Shared groceries",
			Amount = 40m,
			Currency = "USD",
			IsSplit = true
		});

		Assert.NotNull(created);
		Assert.Equal(owner, created.UserId);

		var split = await splits.Create(householdId, spouse, new CreateOrUpdateExpenseSplitModel
		{
			Expense_I = created.Expense_I,
			Description = "Half",
			Amount = 40m,
			Category = 6
		});
		Assert.NotNull(split);
		Assert.Equal(spouse, split.UserId);

		var seenBySpouse = await expenses.Get(created.Expense_I, householdId);
		Assert.NotNull(seenBySpouse);
		Assert.Equal(owner, seenBySpouse.UserId);
		var sharedSplits = await splits.GetByExpenseId(created.Expense_I, householdId);
		Assert.Single(sharedSplits);

		seenBySpouse.ExpenseDescription = "Updated by spouse";
		var updated = await expenses.Update(created.Expense_I, householdId, seenBySpouse);
		Assert.True(updated.IsSuccess);
		Assert.Equal(owner, updated.Updated!.UserId);
		Assert.Equal("Updated by spouse", updated.Updated.ExpenseDescription);

		Assert.Null(await expenses.Get(created.Expense_I, outsider));
		Assert.Empty(await splits.GetByExpenseId(created.Expense_I, outsider));
		Assert.Null(await splits.Create(outsider, outsider, new CreateOrUpdateExpenseSplitModel
		{
			Expense_I = created.Expense_I,
			Description = "Not allowed",
			Amount = 1m,
			Category = 6
		}));
	}
}
