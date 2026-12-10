using MoneyManager.Core.Repositories;

namespace MoneyManager.Data.Repositories
{
	public class InMemoryHouseholdMemberRepository : IHouseholdMemberRepository
	{
		private readonly InMemoryStore _store;

		public InMemoryHouseholdMemberRepository(InMemoryStore store)
		{
			_store = store;
		}

		public Task<Guid?> FindHouseholdId(Guid objectId, string? normalizedEmail) =>
			Task.FromResult(_store.FindHouseholdId(objectId, normalizedEmail));
	}
}
