using System.ComponentModel.DataAnnotations;

namespace PaymentService.DTOs.Budgets
{
    public class CreateBudgetRequest
    {
        [Range(1, int.MaxValue)] public int CategoryId { get; set; }
        [Range(1, 12)] public int Month { get; set; }
        [Range(2000, 2100)] public int Year { get; set; }
        [Range(0.01, double.MaxValue)] public decimal LimitAmount { get; set; }
        [Range(1, 100)] public int AlertThresholdPercent { get; set; } = 80;
    }

    public class UpdateBudgetRequest : CreateBudgetRequest { }

    public class BudgetResponse
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int Month { get; set; }
        public int Year { get; set; }
        public decimal LimitAmount { get; set; }
        public int AlertThresholdPercent { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class BudgetStatusResponse : BudgetResponse
    {
        public decimal Spent { get; set; }
        public decimal Remaining { get; set; }
        public decimal Percent { get; set; }
        public bool IsOver { get; set; }
        public bool IsNearLimit { get; set; }
    }
}
