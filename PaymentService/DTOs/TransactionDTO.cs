using System.ComponentModel.DataAnnotations;

namespace PaymentService.DTOs;

public class TransactionDTO
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số tiền")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Số tiền phải lớn hơn 0")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mô tả")]
    [StringLength(255)]
    public string Description { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Note { get; set; }

    public int CategoryId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn ví/tài khoản")]
    public int WalletId { get; set; }

    public DateTime TransactionDate { get; set; } = DateTime.Now;
}

public class ChatRequestDTO
{
    [Required]
    public string Message { get; set; } = string.Empty;
}

public class AiCategoryResultDTO
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Reasoning { get; set; } = string.Empty;
}
