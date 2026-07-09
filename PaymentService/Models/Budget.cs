using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PaymentService.Models
{
    public class Budget
    {
        public int Id { get; set; }
        [Required] public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }
        public int CategoryId { get; set; }
        public Category? Category { get; set; }
        [Range(1, 12)] public int Month { get; set; }
        [Range(2000, 2100)] public int Year { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal LimitAmount { get; set; }
        public int AlertThresholdPercent { get; set; } = 80;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
