using PaymentService.Models;

namespace PaymentService.DTOs.Reports
{
    public class ReportFilter
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int? CategoryId { get; set; }
        public int? WalletId { get; set; }
        public CategoryType? Type { get; set; }
    }

    public class ReportSummaryResponse
    {
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
        public decimal Balance => Income - Expense;
        public int TransactionCount { get; set; }
    }

    public class CategoryBreakdownItem
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public CategoryType Type { get; set; }
        public decimal Total { get; set; }
    }

    public class DailyTotalItem
    {
        public DateTime Date { get; set; }
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
    }

    public class TopExpenseItem
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string WalletName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Description { get; set; } = string.Empty;
    }
}
