using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoneyManager.API.Configuration;
using MoneyManager.API.Filters;
using MoneyManager.API.Infrastructure;
using MoneyManager.Core.Application.Expenses.Commands;
using MoneyManager.Core.Application.Expenses.Queries;
using MoneyManager.Core.Models;
using MoneyManager.Core.Models.Input;
using System.Text.Json;

namespace MoneyManager.API.Controllers
{
	[ApiController]
	[Authorize(AuthenticationSchemes = AuthSchemes.Microsoft)]
	[RequireUserId]
	[Route("api/expenses")]
	public class ExpensesController : ControllerBase
	{
		private readonly IMediator _mediator;

		public ExpensesController(IMediator mediator)
		{
			_mediator = mediator;
		}

		[HttpGet]
		public async Task<IActionResult> GetExpenses(
			[FromQuery] string? month = null,
			[FromQuery] int? paymentMethod = null,
			[FromQuery] bool? datePaidNull = null,
			[FromQuery] string? currency = null,
			[FromQuery] DateTime? fromDate = null,
			[FromQuery] DateTime? toDate = null,
			[FromQuery] string? search = null,
			[FromQuery] int? category = null,
			[FromQuery] bool includeChildCategories = false,
			CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var expenses = await _mediator.Send(
				new GetExpensesQuery(
					householdId,
					month,
					paymentMethod,
					datePaidNull,
					currency,
					fromDate,
					toDate,
					search,
					category,
					includeChildCategories),
				cancellationToken);

			return Ok(expenses);
		}

		[HttpGet("{id}")]
		public async Task<IActionResult> GetExpense(int id, CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var expense = await _mediator.Send(new GetExpenseQuery(id, householdId), cancellationToken);
			if (expense != null)
				return Ok(expense);
			return ApiResults.NotFound("Expense not found.");
		}

		[HttpPost]
		public async Task<IActionResult> CreateExpense([FromBody] CreateExpenseModel model, CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var userId = UserIdHttpContext.GetRequired(HttpContext);
			var expense = await _mediator.Send(new CreateExpenseCommand(householdId, userId, model), cancellationToken);
			if (expense != null)
				return CreatedAtAction(nameof(GetExpense), new { id = expense.Expense_I }, expense);
			return ApiResults.UnexpectedFailure();
		}

		[HttpPut("{id}")]
		public async Task<IActionResult> UpdateExpense(int id, [FromBody] Expense model, CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var result = await _mediator.Send(new UpdateExpenseCommand(id, householdId, model), cancellationToken);
			if (result.IsSuccess)
				return Ok(result.Updated);
			if (result.IsConflict)
				return ApiResults.Conflict("The expense was modified by another request.", result.ConflictCurrent);
			return ApiResults.NotFound("Expense not found.");
		}

		[HttpPatch("{id}")]
		public async Task<IActionResult> PatchExpense(int id, [FromBody] JsonElement jsonElement, CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);

			var result = await _mediator.Send(
				new PatchExpenseCommand(id, householdId, jsonElement),
				cancellationToken);
			if (result.IsSuccess)
				return Ok(result.Updated);
			if (result.IsConflict)
				return ApiResults.Conflict("The expense was modified by another request.", result.ConflictCurrent);
			return ApiResults.NotFound("Expense not found.");
		}

		[HttpDelete("{id}")]
		public async Task<IActionResult> DeleteExpense(int id, CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var success = await _mediator.Send(new DeleteExpenseCommand(id, householdId), cancellationToken);
			if (success)
				return Ok();
			return ApiResults.NotFound("Expense not found.");
		}

		[HttpPatch("bulk")]
		public async Task<IActionResult> BulkUpdateExpenses([FromBody] BulkUpdateRequest request, CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var success = await _mediator.Send(
				new BulkUpdateExpensesCommand(householdId, request),
				cancellationToken);
			if (success)
				return Ok();
			return ApiResults.UnexpectedFailure();
		}

		[HttpDelete("bulk")]
		public async Task<IActionResult> BulkDeleteExpenses([FromBody] BulkDeleteRequest request, CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var success = await _mediator.Send(new BulkDeleteExpensesCommand(request.Ids, householdId), cancellationToken);
			if (success)
				return Ok();
			return ApiResults.UnexpectedFailure();
		}
	}
}
