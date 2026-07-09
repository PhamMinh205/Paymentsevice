using System.ComponentModel.DataAnnotations;
using PaymentService.Models;

namespace PaymentService.DTOs.Transactions
{
    public class TransactionFilter { public DateTime? From { get; set; } public DateTime? To { get; set; } public int? CategoryId { get; set; } public int? WalletId { get; set; } public CategoryType? Type { get; set; } }
    public class CreateTransactionRequest { [Required, Range(0.01, double.MaxValue)] public decimal Amount { get; set; } [Required, StringLength(255)] public string Description { get; set; } = string.Empty; [StringLength(500)] public string? Note { get; set; } [Range(1, int.MaxValue)] public int CategoryId { get; set; } [Range(1, int.MaxValue)] public int WalletId { get; set; } public DateTime TransactionDate { get; set; } = DateTime.Now; }
    public class UpdateTransactionRequest : CreateTransactionRequest { }
    public class TransactionResponse { public int Id { get; set; } public int WalletId { get; set; } public string WalletName { get; set; } = string.Empty; public int CategoryId { get; set; } public string CategoryName { get; set; } = string.Empty; public CategoryType Type { get; set; } public decimal Amount { get; set; } public string Description { get; set; } = string.Empty; public string? Note { get; set; } public DateTime TransactionDate { get; set; } public DateTime CreatedAt { get; set; } }
}
