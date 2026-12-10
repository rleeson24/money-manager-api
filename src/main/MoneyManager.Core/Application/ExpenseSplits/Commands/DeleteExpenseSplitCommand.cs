using FluentValidation;
using MediatR;
using MoneyManager.Core.Repositories;
using Microsoft.Extensions.Logging;

namespace MoneyManager.Core.Application.ExpenseSplits.Commands
{
	public record DeleteExpenseSplitCommand(int Id, Guid HouseholdId) : IRequest<bool>;

	public class DeleteExpenseSplitHandler : IRequestHandler<DeleteExpenseSplitCommand, bool>
	{
		private readonly IExpenseSplitRepository _repository;
		private readonly ILogger<DeleteExpenseSplitHandler> _logger;

		public DeleteExpenseSplitHandler(IExpenseSplitRepository repository, ILogger<DeleteExpenseSplitHandler> logger)
		{
			_repository = repository;
			_logger = logger;
		}

		public async Task<bool> Handle(DeleteExpenseSplitCommand request, CancellationToken cancellationToken)
		{
			var deleted = await _repository.Delete(request.Id, request.HouseholdId);
			if (deleted)
				_logger.LogInformation("Deleted expense split {SplitId} for user {UserId}", request.Id, request.HouseholdId);
			return deleted;
		}
	}

	public class DeleteExpenseSplitCommandValidator : AbstractValidator<DeleteExpenseSplitCommand>
	{
		public DeleteExpenseSplitCommandValidator()
		{
			RuleFor(x => x.Id).GreaterThan(0);
			RuleFor(x => x.HouseholdId).NotEmpty();
		}
	}
}
