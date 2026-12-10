using MoneyManager.Core.Models;
using MoneyManager.Core.Repositories;
using MoneyManager.Data.Utilities;
using Microsoft.Data.SqlClient;

namespace MoneyManager.Data.Repositories
{
	public class HouseholdMemberRepository : IHouseholdMemberRepository
	{
		private readonly DbExecutor _db;

		public HouseholdMemberRepository(DbExecutor db)
		{
			_db = db;
		}

		public async Task<Guid?> FindHouseholdId(Guid objectId, string? normalizedEmail)
		{
			var byObjectId = await ReadHouseholdId(
				"SELECT HouseholdId FROM HouseholdMembers WHERE ObjectId = @ObjectId",
				[new SqlParameter("@ObjectId", objectId)]);
			if (byObjectId.HasValue)
				return byObjectId;

			if (string.IsNullOrWhiteSpace(normalizedEmail))
				return null;

			return await ReadHouseholdId(
				"SELECT HouseholdId FROM HouseholdMembers WHERE Email = @Email",
				[new SqlParameter("@Email", normalizedEmail)]);
		}

		private async Task<Guid?> ReadHouseholdId(string sql, SqlParameter[] parameters)
		{
			Guid? householdId = null;
			await _db.ExecuteReader(sql, parameters, async reader =>
			{
				if (await reader.ReadAsync())
					householdId = reader.GetGuid(0);
			});
			return householdId;
		}
	}
}
