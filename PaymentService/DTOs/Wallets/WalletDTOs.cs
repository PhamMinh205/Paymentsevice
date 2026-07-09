using System.ComponentModel.DataAnnotations;

namespace PaymentService.DTOs.Wallets
{
    public class CreateWalletRequest
    {
        [Required(ErrorMessage = "Vui lòng nhập tên ví")]
        [StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Type { get; set; } = "Cash";

        public decimal InitialBalance { get; set; }

        [StringLength(10)]
        public string Currency { get; set; } = "VND";

        [StringLength(20)]
        public string Icon { get; set; } = "👛";

        [StringLength(20)]
        public string Color { get; set; } = "#0d6efd";
    }

    public class UpdateWalletRequest : CreateWalletRequest
    {
        public bool IsArchived { get; set; }
    }

    public class WalletResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal InitialBalance { get; set; }
        public decimal Balance { get; set; }
        public string Currency { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public bool IsArchived { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
