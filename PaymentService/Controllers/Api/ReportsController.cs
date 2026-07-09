using Microsoft.AspNetCore.Mvc;
using PaymentService.DTOs.Reports;
using PaymentService.Models;
using PaymentService.Services.Reports;

namespace PaymentService.Controllers.Api
{
    public class ReportsController : BaseApiController
    {
        private readonly IReportService _reports;

        public ReportsController(IReportService reports) => _reports = reports;

        [HttpGet("summary")]
        public async Task<ActionResult<ReportSummaryResponse>> Summary([FromQuery] DateTime? from, [FromQuery] DateTime? to) =>
            await _reports.GetSummaryAsync(CurrentUserId, new ReportFilter { From = from, To = to });

        [HttpGet("category-breakdown")]
        public async Task<ActionResult<List<CategoryBreakdownItem>>> CategoryBreakdown([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] CategoryType? type) =>
            await _reports.GetCategoryBreakdownAsync(CurrentUserId, new ReportFilter { From = from, To = to, Type = type });

        [HttpGet("daily")]
        public async Task<ActionResult<List<DailyTotalItem>>> Daily([FromQuery] DateTime? from, [FromQuery] DateTime? to) =>
            await _reports.GetDailyTotalsAsync(CurrentUserId, new ReportFilter { From = from, To = to });

        [HttpGet("top-expenses")]
        public async Task<ActionResult<List<TopExpenseItem>>> TopExpenses([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int limit = 10) =>
            await _reports.GetTopExpensesAsync(CurrentUserId, new ReportFilter { From = from, To = to }, limit);

        [HttpGet("export.csv")]
        public async Task<IActionResult> ExportCsv([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? categoryId, [FromQuery] int? walletId, [FromQuery] CategoryType? type)
        {
            var bytes = await _reports.ExportTransactionsCsvAsync(CurrentUserId, new ReportFilter { From = from, To = to, CategoryId = categoryId, WalletId = walletId, Type = type });
            return File(bytes, "text/csv; charset=utf-8", $"transactions-{DateTime.Now:yyyyMMddHHmmss}.csv");
        }
    }
}
