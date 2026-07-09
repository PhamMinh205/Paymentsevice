using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PaymentService.Models;

namespace PaymentService.Data
{
    public class PaymentDbContext : IdentityDbContext<ApplicationUser>
    {
        public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Wallet> Wallets => Set<Wallet>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
        public DbSet<Budget> Budgets => Set<Budget>();
        public DbSet<RecurringTransaction> RecurringTransactions => Set<RecurringTransaction>();
        public DbSet<ExpenseRoom> ExpenseRooms => Set<ExpenseRoom>();
        public DbSet<RoomMember> RoomMembers => Set<RoomMember>();
        public DbSet<RoomDeposit> RoomDeposits => Set<RoomDeposit>();
        public DbSet<RoomExpense> RoomExpenses => Set<RoomExpense>();
        public DbSet<RoomExpenseShare> RoomExpenseShares => Set<RoomExpenseShare>();
        public DbSet<RoomActivity> RoomActivities => Set<RoomActivity>();
        public DbSet<RoomNotification> RoomNotifications => Set<RoomNotification>();
        public DbSet<DebtRecord> DebtRecords => Set<DebtRecord>();
        public DbSet<DebtPayment> DebtPayments => Set<DebtPayment>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.Transactions)
                .WithOne(t => t.User)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Wallet>()
                .HasOne(w => w.User)
                .WithMany()
                .HasForeignKey(w => w.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Wallet)
                .WithMany(w => w.Transactions)
                .HasForeignKey(t => t.WalletId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Category)
                .WithMany(c => c.Transactions)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.ChatMessages)
                .WithOne(m => m.User)
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Category>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Category>()
                .HasIndex(c => c.UserId);

            modelBuilder.Entity<Budget>()
                .HasOne(b => b.User)
                .WithMany()
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Budget>()
                .HasOne(b => b.Category)
                .WithMany()
                .HasForeignKey(b => b.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Budget>()
                .HasIndex(b => new { b.UserId, b.CategoryId, b.Year, b.Month })
                .IsUnique();

            modelBuilder.Entity<RecurringTransaction>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RecurringTransaction>()
                .HasOne(r => r.Wallet)
                .WithMany()
                .HasForeignKey(r => r.WalletId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<RecurringTransaction>()
                .HasOne(r => r.Category)
                .WithMany()
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExpenseRoom>()
                .HasOne(room => room.CreatedByUser)
                .WithMany()
                .HasForeignKey(room => room.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExpenseRoom>()
                .HasIndex(room => room.InviteCode)
                .IsUnique();

            modelBuilder.Entity<RoomMember>()
                .HasOne(member => member.Room)
                .WithMany(room => room.Members)
                .HasForeignKey(member => member.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RoomMember>()
                .HasOne(member => member.User)
                .WithMany()
                .HasForeignKey(member => member.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<RoomMember>()
                .HasIndex(member => new { member.RoomId, member.UserId })
                .IsUnique()
                .HasFilter("[UserId] IS NOT NULL");

            modelBuilder.Entity<RoomDeposit>()
                .HasOne(deposit => deposit.Room)
                .WithMany(room => room.Deposits)
                .HasForeignKey(deposit => deposit.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RoomDeposit>()
                .HasOne(deposit => deposit.Member)
                .WithMany()
                .HasForeignKey(deposit => deposit.MemberId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<RoomExpense>()
                .HasOne(expense => expense.Room)
                .WithMany(room => room.Expenses)
                .HasForeignKey(expense => expense.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RoomExpense>()
                .HasOne(expense => expense.PaidByMember)
                .WithMany()
                .HasForeignKey(expense => expense.PaidByMemberId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<RoomExpenseShare>()
                .HasOne(share => share.Expense)
                .WithMany(expense => expense.Shares)
                .HasForeignKey(share => share.ExpenseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RoomExpenseShare>()
                .HasOne(share => share.Member)
                .WithMany()
                .HasForeignKey(share => share.MemberId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<RoomActivity>()
                .HasOne(activity => activity.Room)
                .WithMany(room => room.Activities)
                .HasForeignKey(activity => activity.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RoomActivity>()
                .HasOne(activity => activity.ActorUser)
                .WithMany()
                .HasForeignKey(activity => activity.ActorUserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<RoomNotification>()
                .HasOne(notification => notification.User)
                .WithMany()
                .HasForeignKey(notification => notification.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DebtRecord>()
                .HasOne(debt => debt.User)
                .WithMany()
                .HasForeignKey(debt => debt.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<DebtRecord>()
                .HasIndex(debt => new { debt.UserId, debt.IsClosed });

            modelBuilder.Entity<DebtPayment>()
                .HasOne(payment => payment.DebtRecord)
                .WithMany(debt => debt.Payments)
                .HasForeignKey(payment => payment.DebtRecordId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Ăn uống",     Icon = "🍔", Color = "#ff6b6b", Type = CategoryType.Expense, UserId = null },
                new Category { Id = 2, Name = "Di chuyển",   Icon = "🚗", Color = "#4ecdc4", Type = CategoryType.Expense, UserId = null },
                new Category { Id = 3, Name = "Mua sắm",     Icon = "🛍️", Color = "#ffe66d", Type = CategoryType.Expense, UserId = null },
                new Category { Id = 4, Name = "Giải trí",    Icon = "🎮", Color = "#a78bfa", Type = CategoryType.Expense, UserId = null },
                new Category { Id = 5, Name = "Hóa đơn",     Icon = "📄", Color = "#fb923c", Type = CategoryType.Expense, UserId = null },
                new Category { Id = 6, Name = "Sức khỏe",    Icon = "💊", Color = "#34d399", Type = CategoryType.Expense, UserId = null },
                new Category { Id = 7, Name = "Giáo dục",    Icon = "📚", Color = "#60a5fa", Type = CategoryType.Expense, UserId = null },
                new Category { Id = 8, Name = "Khác",        Icon = "📦", Color = "#9ca3af", Type = CategoryType.Expense, UserId = null },
                new Category { Id = 9, Name = "Lương",       Icon = "💵", Color = "#10b981", Type = CategoryType.Income, UserId = null },
                new Category { Id = 10, Name = "Thưởng",     Icon = "🎁", Color = "#22d3ee", Type = CategoryType.Income, UserId = null },
                new Category { Id = 11, Name = "Thu nhập khác", Icon = "💰", Color = "#84cc16", Type = CategoryType.Income, UserId = null }
            );
        }
    }
}
