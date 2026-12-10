using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoneyManager.API.Configuration;
using MoneyManager.API.Filters;
using MoneyManager.API.Infrastructure;
using MoneyManager.Core.Application.Reports.Queries;
using MoneyManager.Core.Constants;

namespace MoneyManager.API.Controllers
{
	[ApiController]
	[Authorize(AuthenticationSchemes = AuthSchemes.Microsoft)]
	[RequireUserId]
	[Route("api/reports")]
	public class ReportsController : ControllerBase
	{
		private readonly IMediator _mediator;

		public ReportsController(IMediator mediator)
		{
			_mediator = mediator;
		}

		[HttpGet("budget")]
		public async Task<IActionResult> GetBudgetReport([FromQuery] string? month, CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var report = await _mediator.Send(
				new GetBudgetReportQuery(householdId, month ?? string.Empty, CurrencyConstants.Default),
				cancellationToken);
			return Ok(report);
		}

		[HttpGet("budget/expenses")]
		public async Task<IActionResult> GetBudgetExpenses(
			[FromQuery] string? month,
			[FromQuery] int? categoryId,
			[FromQuery] bool includeChildren = false,
			CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var lines = await _mediator.Send(
				new GetBudgetReportExpensesQuery(
					householdId,
					month ?? string.Empty,
					CurrencyConstants.Default,
					categoryId,
					includeChildren),
				cancellationToken);
			return Ok(lines);
		}

		[HttpGet("cop")]
		public async Task<IActionResult> GetCopBudgetReport([FromQuery] string? month, CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var report = await _mediator.Send(
				new GetBudgetReportQuery(householdId, month ?? string.Empty, CurrencyConstants.Cop),
				cancellationToken);
			return Ok(report);
		}

		[HttpGet("cop/expenses")]
		public async Task<IActionResult> GetCopBudgetExpenses(
			[FromQuery] string? month,
			[FromQuery] int? categoryId,
			[FromQuery] bool includeChildren = false,
			CancellationToken cancellationToken = default)
		{
			var householdId = HouseholdIdHttpContext.GetRequired(HttpContext);
			var lines = await _mediator.Send(
				new GetBudgetReportExpensesQuery(
					householdId,
					month ?? string.Empty,
					CurrencyConstants.Cop,
					categoryId,
					includeChildren),
				cancellationToken);
			return Ok(lines);
		}
	}
}
