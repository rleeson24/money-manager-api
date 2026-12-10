namespace MoneyManager.Core.Models
{
	public class HouseholdMember
	{
		public Guid ObjectId { get; set; }
		public Guid HouseholdId { get; set; }
		public string? Email { get; set; }
	}
}
