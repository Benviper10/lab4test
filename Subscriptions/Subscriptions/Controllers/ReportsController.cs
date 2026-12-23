using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Subscriptions.DTOs;
using Subscriptions.Models;
using Subscriptions.Services;

namespace Subscriptions.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/reports")]
    public class ReportsController : ControllerBase
    {
        private readonly ReportService _reportService;

        public ReportsController(ReportService reportService)
        {
            _reportService = reportService;
        }

        [HttpGet("expenses")]
        public async Task<ActionResult<ExpenseReportResponse>> GetExpenses(
            [FromQuery] DateOnly? from,
            [FromQuery] DateOnly? to)
        {
            var response = await _reportService.GetExpensesAsync(
                GetUserId(),
                from,
                to);

            return Ok(response);
        }

        private int GetUserId()
        {
            var subject = User.FindFirst("sub")?.Value;

            if (!int.TryParse(subject, out var userId) || userId <= 0)
            {
                throw new ServiceException(
                    401,
                    "Не удалось определить пользователя.");
            }

            return userId;
        }
    }
}
