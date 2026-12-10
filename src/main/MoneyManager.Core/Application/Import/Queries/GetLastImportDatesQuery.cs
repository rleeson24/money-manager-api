using MediatR;
using MoneyManager.Core.Models;
using MoneyManager.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace MoneyManager.Core.Application.Import.Queries
{
	public record GetLastImportDatesQuery(Guid HouseholdId, IReadOnlyList<int> PaymentMethodIds) : IRequest<IReadOnlyList<LastImportDatesForPaymentMethod>>;

	public class GetLastImportDatesHandler : IRequestHandler<GetLastImportDatesQuery, IReadOnlyList<LastImportDatesForPaymentMethod>>
	{
		private readonly IExpenseRepository _expenseRepository;
		private readonly ILogger<GetLastImportDatesHandler> _logger;

		public GetLastImportDatesHandler(IExpenseRepository expenseRepository, ILogger<GetLastImportDatesHandler> logger)
		{
			_expenseRepository = expenseRepository;
			_logger = logger;
		}

		public async Task<IReadOnlyList<LastImportDatesForPaymentMethod>> Handle(GetLastImportDatesQuery request, CancellationToken cancellationToken)
		{
			var results = await _expenseRepository.GetLastImportDates(request.HouseholdId, request.PaymentMethodIds);
			_logger.LogDebug(
				"Fetched last import dates for user {UserId} across {PaymentMethodCount} payment methods",
				request.HouseholdId, request.PaymentMethodIds.Count);
			return results;
		}
	}
}
