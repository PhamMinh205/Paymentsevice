using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PaymentService.Models;

public class DebtRecord
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    public DebtDirection Direction { get; set; }
    [Required, MaxLength(120)] public string PersonName { get; set; } = string.Empty;
    [MaxLength(100)] public string? Contact { get; set; }
    [Required, MaxLength(180)] public string Title { get; set; } = string.Empty;
    [Column(TypeName = "decimal(18,2)")] public decimal OriginalAmount { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal PaidAmount { get; set; }
    [MaxLength(10)] public string Currency { get; set; } = "VND";
    public DateTime StartedAt { get; set; } = DateTime.Today;
    public DateTime? DueAt { get; set; }
    [MaxLength(500)] public string? Note { get; set; }
    public bool IsClosed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public ICollection<DebtPayment> Payments { get; set; } = [];
    [NotMapped] public decimal RemainingAmount => Math.Max(0, OriginalAmount - PaidAmount);
}

public class DebtPayment
{
    public int Id { get; set; }
    public int DebtRecordId { get; set; }
    public DebtRecord? DebtRecord { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; } = DateTime.Today;
    [MaxLength(300)] public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum DebtDirection
{
    ILoaned = 0,
    IBorrowed = 1
}
