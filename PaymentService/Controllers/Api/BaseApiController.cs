using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentService.Common;
using System.Security.Claims;

namespace PaymentService.Controllers.Api
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public abstract class BaseApiController : ControllerBase
    {
        protected string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        protected ActionResult FromResult<T>(ServiceResult<T> result)
        {
            if (result.Succeeded)
                return Ok(result.Value);

            var response = new ApiErrorResponse { Message = result.Error ?? "Yêu cầu không hợp lệ." };

            return result.ErrorType switch
            {
                ServiceErrorType.NotFound => NotFound(response),
                ServiceErrorType.Forbidden => Forbid(),
                ServiceErrorType.Conflict => Conflict(response),
                _ => BadRequest(response)
            };
        }
    }
}
