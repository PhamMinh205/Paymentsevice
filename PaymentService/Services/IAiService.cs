using PaymentService.Models;

namespace PaymentService.Services
{
    public interface IAiService
    {
        /// <summary>
        /// Gợi ý category ID phù hợp dựa vào mô tả & số tiền.
        /// Trả về null nếu AI không xác định được.
        /// </summary>
        Task<int?> SuggestCategoryAsync(string description, decimal amount, IEnumerable<Category> categories);

        /// <summary>
        /// Phân tích chi tiêu của user, đưa ra insight & gợi ý.
        /// </summary>
        Task<string> GenerateInsightAsync(IEnumerable<Transaction> transactions);

        /// <summary>
        /// Chatbot dựa trên dữ liệu giao dịch + lịch sử chat.
        /// </summary>
        Task<string> ChatAsync(string userMessage, IEnumerable<Transaction> transactions, IEnumerable<ChatMessage> history);
    }
}
