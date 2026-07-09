using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PaymentService.Models;

public class ExpenseRoom
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
    [MaxLength(500)] public string? Description { get; set; }
    [MaxLength(20)] public string Icon { get; set; } = "🏠";
    [MaxLength(20)] public string Color { get; set; } = "#7457ff";
    [Required] public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser? CreatedByUser { get; set; }
    [Required, MaxLength(12)] public string InviteCode { get; set; } = string.Empty;
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<RoomMember> Members { get; set; } = [];
    public ICollection<RoomDeposit> Deposits { get; set; } = [];
    public ICollection<RoomExpense> Expenses { get; set; } = [];
    public ICollection<RoomActivity> Activities { get; set; } = [];
}

public class RoomMember
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public ExpenseRoom? Room { get; set; }
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }
    [Required, MaxLength(100)] public string DisplayName { get; set; } = string.Empty;
    [MaxLength(256)] public string? Email { get; set; }
    public RoomMemberRole Role { get; set; } = RoomMemberRole.Member;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}

public class RoomDeposit
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public ExpenseRoom? Room { get; set; }
    public int MemberId { get; set; }
    public RoomMember? Member { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
    [MaxLength(300)] public string? Note { get; set; }
    [Required] public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime DepositedAt { get; set; } = DateTime.Now;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}

public class RoomExpense
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public ExpenseRoom? Room { get; set; }
    [Required, MaxLength(180)] public string Title { get; set; } = string.Empty;
    [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
    public RoomPaymentSource PaymentSource { get; set; }
    public int? PaidByMemberId { get; set; }
    public RoomMember? PaidByMember { get; set; }
    [MaxLength(60)] public string Category { get; set; } = "Chi tiêu chung";
    [MaxLength(500)] public string? Note { get; set; }
    public DateTime SpentAt { get; set; } = DateTime.Now;
    [Required] public string CreatedByUserId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public ICollection<RoomExpenseShare> Shares { get; set; } = [];
}

public class RoomExpenseShare
{
    public int Id { get; set; }
    public int ExpenseId { get; set; }
    public RoomExpense? Expense { get; set; }
    public int MemberId { get; set; }
    public RoomMember? Member { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
}

public class RoomActivity
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public ExpenseRoom? Room { get; set; }
    [Required] public string ActorUserId { get; set; } = string.Empty;
    public ApplicationUser? ActorUser { get; set; }
    public RoomActivityAction Action { get; set; }
    [Required, MaxLength(50)] public string EntityType { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    [Required, MaxLength(500)] public string Description { get; set; } = string.Empty;
    public string? SnapshotJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class RoomNotification
{
    public int Id { get; set; }
    public int RoomId { get; set; }
    public ExpenseRoom? Room { get; set; }
    [Required] public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
    [Required, MaxLength(300)] public string Message { get; set; } = string.Empty;
    [MaxLength(300)] public string? Link { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum RoomMemberRole { Member = 0, Owner = 1 }
public enum RoomPaymentSource { RoomFund = 0, Member = 1 }
public enum RoomActivityAction { Created = 0, Updated = 1, Deleted = 2, Deposited = 3, MemberAdded = 4 }
