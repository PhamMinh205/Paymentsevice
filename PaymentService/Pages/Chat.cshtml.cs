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

namespace PaymentService.Pages
{
    [RequireLogin]
    public class ChatModel : PageModel
    {
        private readonly PaymentDbContext _db;
        private readonly IAiService _ai;

        public ChatModel(PaymentDbContext db, IAiService ai)
        {
            _db = db;
            _ai = ai;
        }

        public List<ChatMessage> History { get; set; } = new();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            History = await _db.ChatMessages
                .Where(m => m.UserId == userId)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();
        }

        public async Task<IActionResult> OnPostAsync(string message)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            if (string.IsNullOrWhiteSpace(message))
                return RedirectToPage();

            var history = await _db.ChatMessages
                .Where(m => m.UserId == userId)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            // Lưu user message
            var userMsg = new ChatMessage
            {
                UserId = userId,
                Role = "user",
                Content = message.Trim(),
                CreatedAt = DateTime.UtcNow
            };
            _db.ChatMessages.Add(userMsg);
            await _db.SaveChangesAsync();

            // Lấy giao dịch gần đây để feed AI
            var transactions = await _db.Transactions
                .Include(t => t.Category)
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.TransactionDate)
                .Take(100)
                .ToListAsync();

            var reply = await _ai.ChatAsync(userMsg.Content, transactions, history);

            _db.ChatMessages.Add(new ChatMessage
            {
                UserId = userId,
                Role = "assistant",
                Content = reply,
                CreatedAt = DateTime.UtcNow.AddMilliseconds(1)
            });
            await _db.SaveChangesAsync();

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostClearAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var msgs = _db.ChatMessages.Where(m => m.UserId == userId);
            _db.ChatMessages.RemoveRange(msgs);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã xoá lịch sử chat.";
            return RedirectToPage();
        }

        /// <summary>
        /// Render markdown đơn giản: **bold**, *italic*, `code`, # heading, - bullet, xuống dòng.
        /// </summary>
        public string RenderMarkdown(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var encoded = HtmlEncoder.Default.Encode(text);

            // headings
            encoded = System.Text.RegularExpressions.Regex.Replace(encoded, @"(?m)^####\s+(.+)$", "<h6>$1</h6>");
            encoded = System.Text.RegularExpressions.Regex.Replace(encoded, @"(?m)^###\s+(.+)$", "<h5>$1</h5>");
            encoded = System.Text.RegularExpressions.Regex.Replace(encoded, @"(?m)^##\s+(.+)$", "<h4>$1</h4>");
            encoded = System.Text.RegularExpressions.Regex.Replace(encoded, @"(?m)^#\s+(.+)$", "<h3>$1</h3>");

            // bold / italic / code
            encoded = System.Text.RegularExpressions.Regex.Replace(encoded, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
            encoded = System.Text.RegularExpressions.Regex.Replace(encoded, @"`(.+?)`", "<code>$1</code>");
            encoded = System.Text.RegularExpressions.Regex.Replace(encoded, @"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)", "<em>$1</em>");

            // bullets: dòng bắt đầu bằng "- " hoặc "* "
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
