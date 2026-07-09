using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PaymentService.Models
{
    public class Wallet
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required, MaxLength(80)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(30)]
        public string Type { get; set; } = "Cash"; // Cash, Bank, EWallet, Savings, CreditCard

        [Column(TypeName = "decimal(18,2)")]
        public decimal InitialBalance { get; set; }

        [MaxLength(10)]
        public string Currency { get; set; } = "VND";

        [MaxLength(20)]
        public string Icon { get; set; } = "👛";

        [MaxLength(20)]
        public string Color { get; set; } = "#0d6efd";

        public bool IsArchived { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}
