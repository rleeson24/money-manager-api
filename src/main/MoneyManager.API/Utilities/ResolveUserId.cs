using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using MoneyManager.Core.Constants;
using MoneyManager.Core.Repositories;
using MoneyManager.Data.Bootstrap;

namespace MoneyManager.API.Utilities
{
	public readonly record struct ResolvedAccess(Guid UserId, Guid HouseholdId);

	public interface IResolveUserId
	{
		Task<ResolvedAccess?> ResolveAsync(ClaimsPrincipal user);
	}

	public class ResolveUserId : IResolveUserId
	{
		private readonly IConfiguration _configuration;
		private readonly IHouseholdMemberRepository _householdMembers;

		public ResolveUserId(IConfiguration configuration, IHouseholdMemberRepository householdMembers)
		{
			_configuration = configuration;
			_householdMembers = householdMembers;
		}

		public async Task<ResolvedAccess?> ResolveAsync(ClaimsPrincipal user)
		{
			if (user.Identity?.IsAuthenticated != true && AspireOrchestrationDetector.IsRunningUnderAspire(_configuration))
			{
				var seed = _configuration["Data:AspireSeedUserId"] ?? AspireConstants.DefaultSeedUserId;
				if (Guid.TryParse(seed, out var aspireSeed))
					return new ResolvedAccess(aspireSeed, aspireSeed);
			}

			var userIdClaim = user.FindFirst("oid")?.Value
				?? user.FindFirst("http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value
				?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
				?? user.FindFirst("sub")?.Value;

			if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
				return null;

			var householdId = await _householdMembers.FindHouseholdId(userId, ReadEmail(user));
			return new ResolvedAccess(userId, householdId ?? userId);
		}

		private static string? ReadEmail(ClaimsPrincipal user)
		{
			var raw = user.FindFirst("email")?.Value
				?? user.FindFirst("preferred_username")?.Value
				?? user.FindFirst(ClaimTypes.Upn)?.Value
				?? user.FindFirst("upn")?.Value;
			return string.IsNullOrWhiteSpace(raw) ? null : raw.Trim().ToLowerInvariant();
		}
	}
}
