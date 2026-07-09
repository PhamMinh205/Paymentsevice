using PaymentService.Models;
using System.ComponentModel.DataAnnotations;

namespace PaymentService.DTOs.Categories
{
    public class CreateCategoryRequest
    {
        [Required, StringLength(50)] public string Name { get; set; } = string.Empty;
        [StringLength(20)] public string Icon { get; set; } = "💰";
        [StringLength(20)] public string Color { get; set; } = "#6c757d";
        public CategoryType Type { get; set; } = CategoryType.Expense;
    }
    public class UpdateCategoryRequest : CreateCategoryRequest { }
    public class CategoryResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public CategoryType Type { get; set; }
        public bool IsSystem { get; set; }
    }
}
