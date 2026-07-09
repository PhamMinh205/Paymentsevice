using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PaymentService.Models
{
    public class RecurringTransaction
    {
        public int Id { get; set; }
        [Required] public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }
        public int WalletId { get; set; }
        public Wallet? Wallet { get; set; }
        public int CategoryId { get; set; }
        public Category? Category { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
        [Required, MaxLength(255)] public string Description { get; set; } = string.Empty;
        [MaxLength(500)] public string? Note { get; set; }
        public RecurringFrequency Frequency { get; set; }
        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime NextRunDate { get; set; } = DateTime.Today;
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? LastGeneratedDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public enum RecurringFrequency
    {
        Daily = 0,
        Weekly = 1,
        Monthly = 2,
        Yearly = 3
    }
}
