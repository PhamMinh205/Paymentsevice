using Microsoft.AspNetCore.Mvc;
using PaymentService.DTOs.Recurring;
using PaymentService.Services.Recurring;

namespace PaymentService.Controllers.Api
{
    public class RecurringTransactionsController : BaseApiController
    {
        private readonly IRecurringTransactionService _recurring;

        public RecurringTransactionsController(IRecurringTransactionService recurring) => _recurring = recurring;

        [HttpGet]
        public async Task<ActionResult<List<RecurringTransactionResponse>>> Get() => await _recurring.GetAsync(CurrentUserId);

        [HttpGet("{id:int}")]
        public async Task<ActionResult> GetById(int id) => FromResult(await _recurring.GetByIdAsync(id, CurrentUserId));

        [HttpPost]
        public async Task<ActionResult> Create(CreateRecurringTransactionRequest request) => FromResult(await _recurring.CreateAsync(CurrentUserId, request));

        [HttpPut("{id:int}")]
        public async Task<ActionResult> Update(int id, UpdateRecurringTransactionRequest request) => FromResult(await _recurring.UpdateAsync(id, CurrentUserId, request));

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Delete(int id) => FromResult(await _recurring.DeleteAsync(id, CurrentUserId));

        [HttpPost("run")]
        public async Task<ActionResult<object>> Run() => Ok(new { generated = await _recurring.RunDueAsync(DateTime.Now) });
    }
}
