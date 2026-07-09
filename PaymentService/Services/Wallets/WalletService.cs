using PaymentService.Common;
using PaymentService.DTOs.Wallets;
using PaymentService.Models;
using PaymentService.Repositories.Wallets;

namespace PaymentService.Services.Wallets
{
    public interface IWalletService
    {
        Task<List<WalletResponse>> GetAsync(string userId, bool includeArchived);
        Task<ServiceResult<WalletResponse>> GetByIdAsync(int id, string userId);
        Task<ServiceResult<WalletResponse>> CreateAsync(string userId, CreateWalletRequest request);
        Task<ServiceResult<WalletResponse>> UpdateAsync(int id, string userId, UpdateWalletRequest request);
        Task<ServiceResult<bool>> DeleteAsync(int id, string userId);
        Task<ServiceResult<WalletResponse>> ArchiveAsync(int id, string userId, bool archived);
        Task<ServiceResult<decimal>> GetBalanceAsync(int id, string userId);
    }

    public class WalletService : IWalletService
    {
        private readonly IWalletRepository _wallets;

        public WalletService(IWalletRepository wallets) => _wallets = wallets;

        public async Task<List<WalletResponse>> GetAsync(string userId, bool includeArchived)
        {
            var wallets = await _wallets.GetByUserAsync(userId, includeArchived);
            var result = new List<WalletResponse>();
            foreach (var wallet in wallets)
                result.Add(await MapAsync(wallet, userId));
            return result;
        }

        public async Task<ServiceResult<WalletResponse>> GetByIdAsync(int id, string userId)
        {
            var wallet = await _wallets.GetByIdForUserAsync(id, userId);
            if (wallet == null) return ServiceResult<WalletResponse>.NotFound("Không tìm thấy ví.");
            return ServiceResult<WalletResponse>.Success(await MapAsync(wallet, userId));
        }

        public async Task<ServiceResult<WalletResponse>> CreateAsync(string userId, CreateWalletRequest request)
        {
            var wallet = new Wallet
            {
                UserId = userId,
                Name = request.Name.Trim(),
                Type = request.Type.Trim(),
                InitialBalance = request.InitialBalance,
                Currency = request.Currency.Trim(),
                Icon = request.Icon.Trim(),
                Color = request.Color.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await _wallets.AddAsync(wallet);
            await _wallets.SaveChangesAsync();

            return ServiceResult<WalletResponse>.Success(await MapAsync(wallet, userId));
        }

        public async Task<ServiceResult<WalletResponse>> UpdateAsync(int id, string userId, UpdateWalletRequest request)
        {
            var wallet = await _wallets.GetByIdForUserAsync(id, userId);
            if (wallet == null) return ServiceResult<WalletResponse>.NotFound("Không tìm thấy ví.");

            wallet.Name = request.Name.Trim();
            wallet.Type = request.Type.Trim();
            wallet.InitialBalance = request.InitialBalance;
            wallet.Currency = request.Currency.Trim();
            wallet.Icon = request.Icon.Trim();
            wallet.Color = request.Color.Trim();
            wallet.IsArchived = request.IsArchived;

            _wallets.Update(wallet);
            await _wallets.SaveChangesAsync();

            return ServiceResult<WalletResponse>.Success(await MapAsync(wallet, userId));
        }

        public async Task<ServiceResult<bool>> DeleteAsync(int id, string userId)
        {
            var wallet = await _wallets.GetByIdForUserAsync(id, userId);
            if (wallet == null) return ServiceResult<bool>.NotFound("Không tìm thấy ví.");

            if (await _wallets.HasTransactionsAsync(id, userId))
            {
                wallet.IsArchived = true;
                _wallets.Update(wallet);
            }
            else
            {
                _wallets.Delete(wallet);
            }

            await _wallets.SaveChangesAsync();
            return ServiceResult<bool>.Success(true);
        }

        public async Task<ServiceResult<WalletResponse>> ArchiveAsync(int id, string userId, bool archived)
        {
            var wallet = await _wallets.GetByIdForUserAsync(id, userId);
            if (wallet == null) return ServiceResult<WalletResponse>.NotFound("Không tìm thấy ví.");

            wallet.IsArchived = archived;
            _wallets.Update(wallet);
            await _wallets.SaveChangesAsync();

            return ServiceResult<WalletResponse>.Success(await MapAsync(wallet, userId));
        }

        public async Task<ServiceResult<decimal>> GetBalanceAsync(int id, string userId)
        {
            var wallet = await _wallets.GetByIdForUserAsync(id, userId);
            if (wallet == null) return ServiceResult<decimal>.NotFound("Không tìm thấy ví.");

            return ServiceResult<decimal>.Success(await _wallets.GetBalanceAsync(id, userId));
        }

        private async Task<WalletResponse> MapAsync(Wallet wallet, string userId) => new()
        {
            Id = wallet.Id,
            Name = wallet.Name,
            Type = wallet.Type,
            InitialBalance = wallet.InitialBalance,
            Balance = await _wallets.GetBalanceAsync(wallet.Id, userId),
            Currency = wallet.Currency,
            Icon = wallet.Icon,
            Color = wallet.Color,
            IsArchived = wallet.IsArchived,
            CreatedAt = wallet.CreatedAt
        };
    }
}
