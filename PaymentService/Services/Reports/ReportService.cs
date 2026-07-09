using CsvHelper;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.DTOs.Reports;
using PaymentService.Models;
using System.Globalization;
using System.Text;

namespace PaymentService.Services.Reports
{
    public interface IReportService
    {
        Task<ReportSummaryResponse> GetSummaryAsync(string userId, ReportFilter filter);
        Task<List<CategoryBreakdownItem>> GetCategoryBreakdownAsync(string userId, ReportFilter filter);
        Task<List<DailyTotalItem>> GetDailyTotalsAsync(string userId, ReportFilter filter);
        Task<List<TopExpenseItem>> GetTopExpensesAsync(string userId, ReportFilter filter, int limit = 10);
        Task<byte[]> ExportTransactionsCsvAsync(string userId, ReportFilter filter);
    }

    public class ReportService : IReportService
    {
        private readonly PaymentDbContext _db;

        public ReportService(PaymentDbContext db) => _db = db;

        public async Task<ReportSummaryResponse> GetSummaryAsync(string userId, ReportFilter filter)
        {
            var transactions = await Query(userId, filter).ToListAsync();
            return new ReportSummaryResponse
            {
                Income = transactions.Where(t => t.Category?.Type == CategoryType.Income).Sum(t => t.Amount),
                Expense = transactions.Where(t => t.Category?.Type == CategoryType.Expense).Sum(t => t.Amount),
                TransactionCount = transactions.Count
            };
        }

        public async Task<List<CategoryBreakdownItem>> GetCategoryBreakdownAsync(string userId, ReportFilter filter)
        {
            return await Query(userId, filter)
                .Where(t => t.Category != null)
                .GroupBy(t => new { t.CategoryId, t.Category!.Name, t.Category.Color, t.Category.Type })
                .Select(g => new CategoryBreakdownItem
                {
                    CategoryId = g.Key.CategoryId,
                    CategoryName = g.Key.Name,
                    Color = g.Key.Color,
                    Type = g.Key.Type,
                    Total = g.Sum(t => t.Amount)
                })
                .OrderByDescending(x => x.Total)
                .ToListAsync();
        }

        public async Task<List<DailyTotalItem>> GetDailyTotalsAsync(string userId, ReportFilter filter)
        {
            var transactions = await Query(userId, filter).ToListAsync();
            return transactions
                .GroupBy(t => t.TransactionDate.Date)
                .Select(g => new DailyTotalItem
                {
                    Date = g.Key,
                    Income = g.Where(t => t.Category?.Type == CategoryType.Income).Sum(t => t.Amount),
                    Expense = g.Where(t => t.Category?.Type == CategoryType.Expense).Sum(t => t.Amount)
                })
                .OrderBy(x => x.Date)
                .ToList();
        }

        public async Task<List<TopExpenseItem>> GetTopExpensesAsync(string userId, ReportFilter filter, int limit = 10)
        {
            return await Query(userId, filter)
                .Where(t => t.Category != null && t.Category.Type == CategoryType.Expense)
                .OrderByDescending(t => t.Amount)
                .Take(Math.Clamp(limit, 1, 100))
                .Select(t => new TopExpenseItem
                {
                    Id = t.Id,
                    Date = t.TransactionDate,
                    CategoryName = t.Category!.Name,
                    WalletName = t.Wallet != null ? t.Wallet.Name : string.Empty,
                    Amount = t.Amount,
                    Description = t.Description
                })
                .ToListAsync();
        }

        public async Task<byte[]> ExportTransactionsCsvAsync(string userId, ReportFilter filter)
        {
            var transactions = await Query(userId, filter).OrderBy(t => t.TransactionDate).ToListAsync();
            using var stream = new MemoryStream();
            await stream.WriteAsync(Encoding.UTF8.GetPreamble());
            await using var writer = new StreamWriter(stream, new UTF8Encoding(true), leaveOpen: true);
            await using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

            csv.WriteField("Date");
            csv.WriteField("Type");
            csv.WriteField("Category");
            csv.WriteField("Wallet");
            csv.WriteField("Amount");
            csv.WriteField("Currency");
            csv.WriteField("Description");
            csv.WriteField("Note");
            await csv.NextRecordAsync();

            foreach (var t in transactions)
            {
                csv.WriteField(t.TransactionDate.ToString("yyyy-MM-dd"));
                csv.WriteField(t.Category?.Type.ToString() ?? string.Empty);
                csv.WriteField(t.Category?.Name ?? string.Empty);
                csv.WriteField(t.Wallet?.Name ?? string.Empty);
                csv.WriteField(t.Amount);
                csv.WriteField(t.Wallet?.Currency ?? "VND");
                csv.WriteField(t.Description);
                csv.WriteField(t.Note ?? string.Empty);
                await csv.NextRecordAsync();
            }

            await writer.FlushAsync();
            return stream.ToArray();
        }

        private IQueryable<Transaction> Query(string userId, ReportFilter filter)
        {
            var query = _db.Transactions.Include(t => t.Category).Include(t => t.Wallet).Where(t => t.UserId == userId);
            if (filter.From.HasValue) query = query.Where(t => t.TransactionDate >= filter.From.Value);
            if (filter.To.HasValue) query = query.Where(t => t.TransactionDate <= filter.To.Value);
            if (filter.CategoryId.HasValue) query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
            if (filter.WalletId.HasValue) query = query.Where(t => t.WalletId == filter.WalletId.Value);
            if (filter.Type.HasValue) query = query.Where(t => t.Category != null && t.Category.Type == filter.Type.Value);
            return query;
        }
    }
}
