namespace MoneyManager.Core.Repositories
{
	public interface IHouseholdMemberRepository
	{
		/// <summary>
		/// Household for the object id, or for <paramref name="normalizedEmail"/> when the object id is not a member.
		/// </summary>
		Task<Guid?> FindHouseholdId(Guid objectId, string? normalizedEmail);
	}
}
