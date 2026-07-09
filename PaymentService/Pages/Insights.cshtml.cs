using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Filters;
using PaymentService.Models;
using PaymentService.Services;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;

namespace PaymentService.Pages
{
    [RequireLogin]
    public class InsightsModel : PageModel
    {
        private readonly PaymentDbContext _db;
        private readonly IAiService _ai;

        public InsightsModel(PaymentDbContext db, IAiService ai)
        {
            _db = db;
            _ai = ai;
        }

        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int TxCount { get; set; }
        public decimal Income { get; set; }
        public decimal Expense { get; set; }
        public string? Insight { get; set; }
        public string InsightHtml { get; set; } = string.Empty;

        public async Task OnGetAsync(DateTime? from, DateTime? to)
        {
            From = from ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            To = to ?? DateTime.Today;
            await LoadStatsAsync();
        }

        public async Task<IActionResult> OnPostAsync(DateTime? from, DateTime? to)
        {
            From = from ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            To = to ?? DateTime.Today;

            await LoadStatsAsync();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var txs = await _db.Transactions
                .Include(t => t.Category)
                .Where(t => t.UserId == userId && t.TransactionDate >= From && t.TransactionDate <= To)
                .ToListAsync();

            Insight = await _ai.GenerateInsightAsync(txs);
            InsightHtml = SimpleMarkdown(Insight);
            return Page();
        }

        private async Task LoadStatsAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var txs = await _db.Transactions
                .Include(t => t.Category)
                .Where(t => t.UserId == userId && t.TransactionDate >= From && t.TransactionDate <= To)
                .ToListAsync();

            TxCount = txs.Count;
            Income = txs.Where(t => t.Category!.Type == CategoryType.Income).Sum(t => t.Amount);
            Expense = txs.Where(t => t.Category!.Type == CategoryType.Expense).Sum(t => t.Amount);
        }

        private static string SimpleMarkdown(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var encoded = HtmlEncoder.Default.Encode(text);

            encoded = Regex.Replace(encoded, @"(?m)^####\s+(.+)$", "<h6>$1</h6>");
            encoded = Regex.Replace(encoded, @"(?m)^###\s+(.+)$", "<h5>$1</h5>");
            encoded = Regex.Replace(encoded, @"(?m)^##\s+(.+)$", "<h4>$1</h4>");
            encoded = Regex.Replace(encoded, @"(?m)^#\s+(.+)$", "<h3>$1</h3>");
            encoded = Regex.Replace(encoded, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
            encoded = Regex.Replace(encoded, @"`(.+?)`", "<code>$1</code>");

            var sb = new StringBuilder();
            bool inList = false;
            foreach (var line in encoded.Split('\n'))
            {
                var trimmed = line.TrimStart();
                if (trimmed.StartsWith("- ") || trimmed.StartsWith("* "))
                {
                    if (!inList) { sb.Append("<ul>"); inList = true; }
                    sb.Append("<li>").Append(trimmed.Substring(2)).Append("</li>");
                }
                else
                {
                    if (inList) { sb.Append("</ul>"); inList = false; }
                    sb.Append(line).Append("<br/>");
                }
            }
            if (inList) sb.Append("</ul>");
            return sb.ToString();
        }
    }
}
