using System.ComponentModel.DataAnnotations;
using PaymentService.Models;

namespace PaymentService.DTOs.Recurring
{
    public class CreateRecurringTransactionRequest
    {
        [Range(1, int.MaxValue)] public int WalletId { get; set; }
        [Range(1, int.MaxValue)] public int CategoryId { get; set; }
        [Range(0.01, double.MaxValue)] public decimal Amount { get; set; }
        [Required, StringLength(255)] public string Description { get; set; } = string.Empty;
        [StringLength(500)] public string? Note { get; set; }
        public RecurringFrequency Frequency { get; set; }
        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime NextRunDate { get; set; } = DateTime.Today;
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateRecurringTransactionRequest : CreateRecurringTransactionRequest { }

    public class RecurringTransactionResponse
    {
        public int Id { get; set; }
        public int WalletId { get; set; }
        public string WalletName { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? Note { get; set; }
        public RecurringFrequency Frequency { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime NextRunDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastGeneratedDate { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
