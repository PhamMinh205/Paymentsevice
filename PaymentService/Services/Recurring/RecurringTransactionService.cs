using PaymentService.Common;
using PaymentService.Data;
using PaymentService.DTOs.Recurring;
using PaymentService.Models;
using PaymentService.Repositories.Categories;
using PaymentService.Repositories.Recurring;
using PaymentService.Repositories.Wallets;

namespace PaymentService.Services.Recurring
{
    public interface IRecurringTransactionService
    {
        Task<List<RecurringTransactionResponse>> GetAsync(string userId);
        Task<ServiceResult<RecurringTransactionResponse>> GetByIdAsync(int id, string userId);
        Task<ServiceResult<RecurringTransactionResponse>> CreateAsync(string userId, CreateRecurringTransactionRequest request);
        Task<ServiceResult<RecurringTransactionResponse>> UpdateAsync(int id, string userId, UpdateRecurringTransactionRequest request);
        Task<ServiceResult<bool>> DeleteAsync(int id, string userId);
        Task<int> RunDueAsync(DateTime asOf);
    }

    public class RecurringTransactionService : IRecurringTransactionService
    {
        private readonly IRecurringTransactionRepository _recurring;
        private readonly IWalletRepository _wallets;
        private readonly ICategoryRepository _categories;
        private readonly PaymentDbContext _db;

        public RecurringTransactionService(IRecurringTransactionRepository recurring, IWalletRepository wallets, ICategoryRepository categories, PaymentDbContext db)
        {
            _recurring = recurring;
            _wallets = wallets;
            _categories = categories;
            _db = db;
        }

        public async Task<List<RecurringTransactionResponse>> GetAsync(string userId) =>
            (await _recurring.GetByUserAsync(userId)).Select(Map).ToList();

        public async Task<ServiceResult<RecurringTransactionResponse>> GetByIdAsync(int id, string userId)
        {
            var item = await _recurring.GetByIdForUserAsync(id, userId);
            return item == null ? ServiceResult<RecurringTransactionResponse>.NotFound("Không tìm thấy giao dịch định kỳ.") : ServiceResult<RecurringTransactionResponse>.Success(Map(item));
        }

        public async Task<ServiceResult<RecurringTransactionResponse>> CreateAsync(string userId, CreateRecurringTransactionRequest request)
        {
            var validation = await ValidateAsync(userId, request.WalletId, request.CategoryId, request.StartDate, request.NextRunDate, request.EndDate);
            if (validation != null) return ServiceResult<RecurringTransactionResponse>.Validation(validation);

            var item = Apply(new RecurringTransaction { UserId = userId, CreatedAt = DateTime.UtcNow }, request);
            await _recurring.AddAsync(item);
            await _recurring.SaveChangesAsync();
            item = await _recurring.GetByIdForUserAsync(item.Id, userId) ?? item;
            return ServiceResult<RecurringTransactionResponse>.Success(Map(item));
        }

        public async Task<ServiceResult<RecurringTransactionResponse>> UpdateAsync(int id, string userId, UpdateRecurringTransactionRequest request)
        {
            var item = await _recurring.GetByIdForUserAsync(id, userId);
            if (item == null) return ServiceResult<RecurringTransactionResponse>.NotFound("Không tìm thấy giao dịch định kỳ.");

            var validation = await ValidateAsync(userId, request.WalletId, request.CategoryId, request.StartDate, request.NextRunDate, request.EndDate);
            if (validation != null) return ServiceResult<RecurringTransactionResponse>.Validation(validation);

            Apply(item, request);
            _recurring.Update(item);
            await _recurring.SaveChangesAsync();
            item = await _recurring.GetByIdForUserAsync(id, userId) ?? item;
            return ServiceResult<RecurringTransactionResponse>.Success(Map(item));
        }

        public async Task<ServiceResult<bool>> DeleteAsync(int id, string userId)
        {
            var item = await _recurring.GetByIdForUserAsync(id, userId);
            if (item == null) return ServiceResult<bool>.NotFound("Không tìm thấy giao dịch định kỳ.");

            _recurring.Delete(item);
            await _recurring.SaveChangesAsync();
            return ServiceResult<bool>.Success(true);
        }

        public async Task<int> RunDueAsync(DateTime asOf)
        {
            var dueItems = await _recurring.GetDueAsync(asOf);
            var generated = 0;

            foreach (var item in dueItems)
            {
                _db.Transactions.Add(new Transaction
                {
                    UserId = item.UserId,
                    WalletId = item.WalletId,
                    CategoryId = item.CategoryId,
                    Amount = item.Amount,
                    Description = item.Description,
                    Note = item.Note,
                    TransactionDate = item.NextRunDate,
                    CreatedAt = DateTime.UtcNow
                });

                item.LastGeneratedDate = item.NextRunDate;
                item.NextRunDate = GetNextRunDate(item.NextRunDate, item.Frequency);
                if (item.EndDate.HasValue && item.NextRunDate > item.EndDate.Value)
                    item.IsActive = false;

                generated++;
            }

            await _db.SaveChangesAsync();
            return generated;
        }

        private async Task<string?> ValidateAsync(string userId, int walletId, int categoryId, DateTime startDate, DateTime nextRunDate, DateTime? endDate)
        {
            if (await _wallets.GetByIdForUserAsync(walletId, userId) == null) return "Ví không hợp lệ.";
            if (await _categories.GetVisibleByIdAsync(categoryId, userId) == null) return "Danh mục không hợp lệ.";
            if (endDate.HasValue && endDate.Value < startDate) return "Ngày kết thúc không được nhỏ hơn ngày bắt đầu.";
            if (nextRunDate < startDate) return "Ngày chạy tiếp theo không được nhỏ hơn ngày bắt đầu.";
            return null;
        }

        private static RecurringTransaction Apply(RecurringTransaction item, CreateRecurringTransactionRequest request)
        {
            item.WalletId = request.WalletId;
            item.CategoryId = request.CategoryId;
            item.Amount = request.Amount;
            item.Description = request.Description.Trim();
            item.Note = request.Note;
            item.Frequency = request.Frequency;
            item.StartDate = request.StartDate;
            item.NextRunDate = request.NextRunDate;
            item.EndDate = request.EndDate;
            item.IsActive = request.IsActive;
            return item;
        }

        private static DateTime GetNextRunDate(DateTime date, RecurringFrequency frequency) => frequency switch
        {
            RecurringFrequency.Daily => date.AddDays(1),
            RecurringFrequency.Weekly => date.AddDays(7),
            RecurringFrequency.Monthly => date.AddMonths(1),
            RecurringFrequency.Yearly => date.AddYears(1),
            _ => date.AddMonths(1)
        };

        private static RecurringTransactionResponse Map(RecurringTransaction item) => new()
        {
            Id = item.Id,
            WalletId = item.WalletId,
            WalletName = item.Wallet?.Name ?? string.Empty,
            CategoryId = item.CategoryId,
            CategoryName = item.Category?.Name ?? string.Empty,
            Amount = item.Amount,
            Description = item.Description,
            Note = item.Note,
            Frequency = item.Frequency,
            StartDate = item.StartDate,
            NextRunDate = item.NextRunDate,
            EndDate = item.EndDate,
            IsActive = item.IsActive,
            LastGeneratedDate = item.LastGeneratedDate,
            CreatedAt = item.CreatedAt
        };
    }
}
