using System.ComponentModel.DataAnnotations;

namespace PaymentService.DTOs;

public class WalletDTO
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên ví")]
    [StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Type { get; set; } = "Cash";

    [Range(0, double.MaxValue, ErrorMessage = "Số dư không thể là số âm")]
    public decimal InitialBalance { get; set; }

    [StringLength(10)]
    public string Currency { get; set; } = "VND";

    [StringLength(20)]
    public string Icon { get; set; } = "👛";

    [StringLength(20)]
    public string Color { get; set; } = "#7457ff";
}
