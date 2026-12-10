using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using MoneyManager.API.Utilities;
using MoneyManager.Core.Constants;
using MoneyManager.Core.Repositories;

namespace MoneyManager.API.Tests.Utilities;

public class ResolveUserIdTests
{
	private static ResolveUserId CreateSut(IConfiguration configuration, FakeHouseholdMembers? members = null) =>
		new(configuration, members ?? new FakeHouseholdMembers());

	private static IConfiguration CreateConfiguration(Dictionary<string, string?>? values = null)
	{
		return new ConfigurationBuilder()
			.AddInMemoryCollection(values ?? new Dictionary<string, string?>())
			.Build();
	}

	private static ClaimsPrincipal CreatePrincipal(params Claim[] claims) =>
		new(new ClaimsIdentity(claims, authenticationType: "test"));

	[Theory]
	[InlineData("oid")]
	[InlineData("http://schemas.microsoft.com/identity/claims/objectidentifier")]
	[InlineData(ClaimTypes.NameIdentifier)]
	[InlineData("sub")]
	public async Task Resolve_WithSupportedClaimAndNoMembership_ReturnsOwnIds(string claimType)
	{
		var userId = Guid.NewGuid();
		var sut = CreateSut(CreateConfiguration());
		var principal = CreatePrincipal(new Claim(claimType, userId.ToString()));

		var result = await sut.ResolveAsync(principal);

		Assert.NotNull(result);
		Assert.Equal(userId, result.Value.UserId);
		Assert.Equal(userId, result.Value.HouseholdId);
	}

	[Fact]
	public async Task Resolve_WhenObjectIdIsMember_ReturnsHouseholdId()
	{
		var userId = Guid.NewGuid();
		var householdId = Guid.NewGuid();
		var members = new FakeHouseholdMembers();
		members.Add(userId, householdId);
		var sut = CreateSut(CreateConfiguration(), members);

		var result = await sut.ResolveAsync(CreatePrincipal(new Claim("oid", userId.ToString())));

		Assert.NotNull(result);
		Assert.Equal(userId, result.Value.UserId);
		Assert.Equal(householdId, result.Value.HouseholdId);
	}

	[Theory]
	[InlineData("email")]
	[InlineData("preferred_username")]
	[InlineData("upn")]
	public async Task Resolve_WhenEmailMatchesMember_ReturnsHouseholdId(string claimType)
	{
		var userId = Guid.NewGuid();
		var householdId = Guid.NewGuid();
		var members = new FakeHouseholdMembers();
		members.Add(Guid.NewGuid(), householdId, "spouse@example.com");
		var sut = CreateSut(CreateConfiguration(), members);

		var result = await sut.ResolveAsync(CreatePrincipal(
			new Claim("oid", userId.ToString()),
			new Claim(claimType, "Spouse@Example.com")));

		Assert.NotNull(result);
		Assert.Equal(userId, result.Value.UserId);
		Assert.Equal(householdId, result.Value.HouseholdId);
	}

	[Fact]
	public async Task Resolve_WithInvalidGuidClaim_ReturnsNull()
	{
		var sut = CreateSut(CreateConfiguration());
		var principal = CreatePrincipal(new Claim("oid", "not-a-guid"));

		var result = await sut.ResolveAsync(principal);

		Assert.Null(result);
	}

	[Fact]
	public async Task Resolve_WhenUnauthenticatedUnderAspire_ReturnsSeedUserId()
	{
		var configuration = CreateConfiguration(new Dictionary<string, string?>
		{
			["Data:AspireOrchestrated"] = "true"
		});
		var sut = CreateSut(configuration);
		var principal = new ClaimsPrincipal(new ClaimsIdentity());

		var result = await sut.ResolveAsync(principal);

		var seed = Guid.Parse(AspireConstants.DefaultSeedUserId);
		Assert.NotNull(result);
		Assert.Equal(seed, result.Value.UserId);
		Assert.Equal(seed, result.Value.HouseholdId);
	}

	[Fact]
	public async Task Resolve_WhenUnauthenticatedUnderAspire_UsesConfiguredSeedUserId()
	{
		var customSeed = Guid.NewGuid();
		var configuration = CreateConfiguration(new Dictionary<string, string?>
		{
			["Data:AspireOrchestrated"] = "true",
			["Data:AspireSeedUserId"] = customSeed.ToString()
		});
		var sut = CreateSut(configuration);
		var principal = new ClaimsPrincipal(new ClaimsIdentity());

		var result = await sut.ResolveAsync(principal);

		Assert.NotNull(result);
		Assert.Equal(customSeed, result.Value.UserId);
		Assert.Equal(customSeed, result.Value.HouseholdId);
	}

	[Fact]
	public async Task Resolve_WhenNoClaimAndNotAspire_ReturnsNull()
	{
		var configuration = CreateConfiguration(new Dictionary<string, string?>
		{
			["Data:AspireOrchestrated"] = "false"
		});
		var sut = CreateSut(configuration);
		var principal = new ClaimsPrincipal(new ClaimsIdentity());

		var result = await sut.ResolveAsync(principal);

		Assert.Null(result);
	}

	private sealed class FakeHouseholdMembers : IHouseholdMemberRepository
	{
		private readonly Dictionary<Guid, Guid> _byObjectId = new();
		private readonly Dictionary<string, Guid> _byEmail = new(StringComparer.Ordinal);

		public void Add(Guid objectId, Guid householdId, string? email = null)
		{
			_byObjectId[objectId] = householdId;
			if (!string.IsNullOrWhiteSpace(email))
				_byEmail[email.Trim().ToLowerInvariant()] = householdId;
		}

		public Task<Guid?> FindHouseholdId(Guid objectId, string? normalizedEmail)
		{
			if (_byObjectId.TryGetValue(objectId, out var householdId))
				return Task.FromResult<Guid?>(householdId);
			if (!string.IsNullOrWhiteSpace(normalizedEmail) && _byEmail.TryGetValue(normalizedEmail, out householdId))
				return Task.FromResult<Guid?>(householdId);
			return Task.FromResult<Guid?>(null);
		}
	}
}
