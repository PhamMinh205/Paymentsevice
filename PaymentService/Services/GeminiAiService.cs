using PaymentService.Models;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PaymentService.Services
{
    /// <summary>
    /// Calls the Gemini GenerateContent API for category suggestions, insights, and chat.
    /// </summary>
    public class GeminiAiService : IAiService
    {
        private const string BaseEndpoint = "https://generativelanguage.googleapis.com/v1beta";

        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly string _model;
        private readonly ILogger<GeminiAiService> _logger;

        public GeminiAiService(HttpClient http, IConfiguration config, ILogger<GeminiAiService> logger)
        {
            _http = http;
            _apiKey = config["Gemini:ApiKey"] ?? string.Empty;
            _model = config["Gemini:Model"] ?? "gemini-3.5-flash";
            _logger = logger;
        }

        public async Task<int?> SuggestCategoryAsync(string description, decimal amount, IEnumerable<Category> categories)
        {
            var catList = categories.ToList();
            if (catList.Count == 0) return null;

            var catText = string.Join("\n", catList.Select(c => $"- ID {c.Id}: {c.Name} ({(c.Type == CategoryType.Expense ? "Chi" : "Thu")})"));
            var prompt = $@"Bạn là AI phân loại giao dịch tài chính. Dưới đây là danh sách category có sẵn:
{catText}

Giao dịch cần phân loại:
- Mô tả: {description}
- Số tiền: {amount:N0} VND

Hãy chọn DUY NHẤT 1 category ID phù hợp nhất. Trả lời CHỈ bằng 1 con số ID, không giải thích.";

            try
            {
                var text = await SendAsync(prompt, maxTokens: 20);
                if (string.IsNullOrWhiteSpace(text)) return null;

                var match = Regex.Match(text, @"\d+");
                if (match.Success && int.TryParse(match.Value, out var id) && catList.Any(c => c.Id == id))
                    return id;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI SuggestCategory thất bại");
            }

            return null;
        }

        public async Task<string> GenerateInsightAsync(IEnumerable<Transaction> transactions)
        {
            var txList = transactions.ToList();
            if (txList.Count == 0)
                return "Chưa có dữ liệu giao dịch để phân tích. Hãy thêm vài giao dịch trước nhé.";

            var summary = BuildSummary(txList);
            var prompt = $@"Bạn là chuyên gia tư vấn tài chính cá nhân. Dưới đây là dữ liệu chi tiêu của user:

{summary}

Hãy phân tích và trả lời bằng tiếng Việt theo format markdown:
1. **Tổng quan**: thu/chi/số dư
2. **3 nhận xét** quan trọng về thói quen chi tiêu
3. **3 gợi ý cụ thể** để tiết kiệm hoặc tối ưu
4. **Cảnh báo** nếu có khoản chi bất thường

Ngắn gọn, thân thiện, đi thẳng vào vấn đề.";

            try
            {
                return await SendAsync(prompt, maxTokens: 1500);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI GenerateInsight thất bại");
                return "Không thể tạo phân tích lúc này. Vui lòng thử lại sau.";
            }
        }

        public async Task<string> ChatAsync(string userMessage, IEnumerable<Transaction> transactions, IEnumerable<ChatMessage> history)
        {
            var txList = transactions.ToList();
            var summary = txList.Count > 0 ? BuildSummary(txList) : "(Chưa có giao dịch)";

            var system = $@"Bạn là trợ lý tài chính cá nhân thông minh, thân thiện. Trả lời bằng tiếng Việt, ngắn gọn, dễ hiểu.
Bạn có quyền truy cập dữ liệu chi tiêu của user dưới đây:

{summary}

Khi user hỏi về chi tiêu, dựa trên dữ liệu này. Khi user hỏi tư vấn, đưa lời khuyên thiết thực.";

            var messages = history
                .TakeLast(10)
                .Select(msg => new GeminiMessage(ToGeminiRole(msg.Role), msg.Content))
                .Append(new GeminiMessage("user", userMessage))
                .ToList();

            try
            {
                return await SendChatAsync(system, messages, maxTokens: 1024);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI Chat thất bại");
                return "Xin lỗi, mình đang gặp lỗi. Vui lòng thử lại sau.";
            }
        }

        private Task<string> SendAsync(string prompt, int maxTokens)
            => SendChatAsync(system: null, new[] { new GeminiMessage("user", prompt) }, maxTokens);

        private async Task<string> SendChatAsync(string? system, IEnumerable<GeminiMessage> messages, int maxTokens)
        {
            if (string.IsNullOrWhiteSpace(_apiKey) || _apiKey.StartsWith("REPLACE", StringComparison.OrdinalIgnoreCase))
                return "(AI chưa được cấu hình Gemini API key - hãy điền Gemini:ApiKey trong appsettings.json hoặc user-secrets)";

            var prompt = BuildGeminiPrompt(system, messages);
            var body = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[] { new { text = prompt } }
                    }
                },
                generationConfig = new
                {
                    maxOutputTokens = maxTokens,
                    temperature = 0.35
                }
            };

            var modelPath = _model.StartsWith("models/", StringComparison.OrdinalIgnoreCase)
                ? _model
                : $"models/{_model}";
            var endpoint = $"{BaseEndpoint}/{modelPath}:generateContent?key={Uri.EscapeDataString(_apiKey)}";

            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            using var resp = await _http.SendAsync(req);
            var raw = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
            {
                var message = ExtractErrorMessage(raw);
                _logger.LogWarning("Gemini API trả về {Status}: {Body}", resp.StatusCode, raw);
                return $"Lỗi Gemini ({(int)resp.StatusCode}): {message}";
            }

            return ExtractText(raw);
        }

        private static string ExtractText(string raw)
        {
            using var doc = JsonDocument.Parse(raw);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                return string.Empty;

            var candidate = candidates[0];
            if (!candidate.TryGetProperty("content", out var content)
                || !content.TryGetProperty("parts", out var parts))
                return string.Empty;

            var sb = new StringBuilder();
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var text))
                    sb.Append(text.GetString());
            }

            return sb.ToString();
        }

        private static string BuildGeminiPrompt(string? system, IEnumerable<GeminiMessage> messages)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(system))
            {
                sb.AppendLine(system.Trim());
                sb.AppendLine();
            }

            sb.AppendLine("Cuộc trò chuyện gần đây:");
            foreach (var message in messages)
            {
                var speaker = message.Role == "model" ? "Trợ lý" : "Người dùng";
                sb.AppendLine($"{speaker}: {message.Content}");
            }

            sb.AppendLine();
            sb.AppendLine("Hãy trả lời tin nhắn cuối cùng của người dùng.");
            return sb.ToString();
        }

        private static string ExtractErrorMessage(string raw)
        {
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("error", out var error)
                    && error.TryGetProperty("message", out var message))
                {
                    var value = message.GetString();
                    if (!string.IsNullOrWhiteSpace(value))
                        return value;
                }
            }
            catch (JsonException)
            {
                // Fall through to a generic message when Gemini returns non-JSON.
            }

            return "Request bị từ chối. Hãy kiểm tra Gemini:ApiKey, Gemini:Model và việc bật Gemini API trong Google AI Studio.";
        }

        private static string ToGeminiRole(string role) =>
            string.Equals(role, "assistant", StringComparison.OrdinalIgnoreCase) ? "model" : "user";

        private static string BuildSummary(List<Transaction> txList)
        {
            decimal income = 0, expense = 0;
            foreach (var transaction in txList)
            {
                if (transaction.Category?.Type == CategoryType.Income) income += transaction.Amount;
                else expense += transaction.Amount;
            }

            var byCategory = txList
                .Where(transaction => transaction.Category?.Type == CategoryType.Expense)
                .GroupBy(transaction => transaction.Category?.Name ?? "Khác")
                .Select(group => new { Name = group.Key, Total = group.Sum(transaction => transaction.Amount) })
                .OrderByDescending(category => category.Total)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"- Tổng thu: {income:N0} VND");
            sb.AppendLine($"- Tổng chi: {expense:N0} VND");
            sb.AppendLine($"- Số dư: {income - expense:N0} VND");
            sb.AppendLine($"- Số giao dịch: {txList.Count}");
            sb.AppendLine();
            sb.AppendLine("Chi theo danh mục:");
            foreach (var category in byCategory.Take(10))
                sb.AppendLine($"  + {category.Name}: {category.Total:N0} VND");

            sb.AppendLine();
            sb.AppendLine("Giao dịch gần đây:");
            foreach (var transaction in txList.OrderByDescending(t => t.TransactionDate).Take(15))
            {
                var type = transaction.Category?.Type == CategoryType.Income ? "Thu" : "Chi";
                sb.AppendLine($"  + {transaction.TransactionDate:dd/MM/yyyy} | {type} | {transaction.Amount:N0} | {transaction.Category?.Name ?? "-"} | {transaction.Description}");
            }

            return sb.ToString();
        }

        private sealed record GeminiMessage(string Role, string Content);
    }
}
