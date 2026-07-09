using Microsoft.AspNetCore.Mvc;
using PaymentService.DTOs.Wallets;
using PaymentService.Services.Wallets;

namespace PaymentService.Controllers.Api
{
    public class WalletsController : BaseApiController
    {
        private readonly IWalletService _wallets;

        public WalletsController(IWalletService wallets) => _wallets = wallets;

        [HttpGet]
        public async Task<ActionResult<List<WalletResponse>>> Get([FromQuery] bool includeArchived = false) =>
            await _wallets.GetAsync(CurrentUserId, includeArchived);

        [HttpGet("{id:int}")]
        public async Task<ActionResult> GetById(int id) => FromResult(await _wallets.GetByIdAsync(id, CurrentUserId));

        [HttpPost]
        public async Task<ActionResult> Create(CreateWalletRequest request) => FromResult(await _wallets.CreateAsync(CurrentUserId, request));

        [HttpPut("{id:int}")]
        public async Task<ActionResult> Update(int id, UpdateWalletRequest request) => FromResult(await _wallets.UpdateAsync(id, CurrentUserId, request));

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id) => FromResult(await _wallets.DeleteAsync(id, CurrentUserId));

        [HttpPost("{id:int}/archive")]
        public async Task<ActionResult> Archive(int id) => FromResult(await _wallets.ArchiveAsync(id, CurrentUserId, true));

        [HttpPost("{id:int}/unarchive")]
        public async Task<ActionResult> Unarchive(int id) => FromResult(await _wallets.ArchiveAsync(id, CurrentUserId, false));

        [HttpGet("{id:int}/balance")]
        public async Task<ActionResult> Balance(int id) => FromResult(await _wallets.GetBalanceAsync(id, CurrentUserId));
    }
}
