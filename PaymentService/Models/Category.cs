using System.ComponentModel.DataAnnotations;

namespace PaymentService.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Icon { get; set; } = "💰";

        [MaxLength(20)]
        public string Color { get; set; } = "#6c757d";

        public CategoryType Type { get; set; } = CategoryType.Expense;

        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }

    public enum CategoryType
    {
        Expense = 0,
        Income = 1
    }
}
