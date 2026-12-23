using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Subscriptions.DTOs;
using Subscriptions.Models;
using Subscriptions.Services;

namespace Subscriptions.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/subscriptions/{subscriptionId}/payments")]
    public class PaymentsController : ControllerBase
    {
        private readonly PaymentService _paymentService;

        public PaymentsController(PaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost]
        public async Task<ActionResult<PaymentResponse>> Create(
            int subscriptionId,
            [FromBody] PaymentInput input)
        {
            var response = await _paymentService.CreateAsync(
                GetUserId(),
                subscriptionId,
                input);

            return StatusCode(
                StatusCodes.Status201Created,
                response);
        }

        [HttpGet]
        public async Task<ActionResult<List<PaymentResponse>>> GetAll(
            int subscriptionId)
        {
            var response = await _paymentService.GetAllAsync(
                GetUserId(),
                subscriptionId);

            return Ok(response);
        }

        private int GetUserId()
        {
            var subject = User.FindFirst("sub")?.Value;

            if (!int.TryParse(subject, out var userId) || userId <= 0)
            {
                throw new ServiceException(
                    401,
                    "Не удалось определить пользователя.");
            }

            return userId;
        }
    }
}
