namespace MoneyManager.API.Infrastructure
{
	public static class HouseholdIdHttpContext
	{
		public const string ItemKey = "HouseholdId";

		public static Guid? TryGet(HttpContext httpContext) =>
			httpContext.Items.TryGetValue(ItemKey, out var value) && value is Guid householdId
				? householdId
				: null;

		public static Guid GetRequired(HttpContext httpContext) =>
			TryGet(httpContext)
				?? throw new InvalidOperationException("HouseholdId was not resolved. Apply RequireUserId to the controller or action.");
	}
}
