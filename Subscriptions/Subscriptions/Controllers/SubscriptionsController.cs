using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Subscriptions.DTOs;
using Subscriptions.Models;
using Subscriptions.Services;

namespace Subscriptions.Controllers
{
    [ApiController]
    [Authorize] //требует действующий токен для всех методов этого контроллера
    [Route("api/subscriptions")]
    public class SubscriptionsController : ControllerBase
    {
        private readonly SubscriptionService _subscriptionService;

        public SubscriptionsController(
            SubscriptionService subscriptionService)
        {
            _subscriptionService = subscriptionService;
        }

        [HttpGet]
        public async Task<ActionResult<List<SubscriptionResponse>>> GetAll()
        {
            var response = await _subscriptionService.GetAllAsync(
                GetUserId());

            return Ok(response);
        }

        [HttpPost]
        public async Task<ActionResult<SubscriptionResponse>> Create(
            [FromBody] SubscriptionInput input)
        {
            var response = await _subscriptionService.CreateAsync(
                GetUserId(),
                input);

            return StatusCode(
                StatusCodes.Status201Created,
                response);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<SubscriptionResponse>> Update(
            int id,
            [FromBody] SubscriptionInput input)
        {
            var response = await _subscriptionService.UpdateAsync(
                GetUserId(),
                id,
                input);

            return Ok(response);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Cancel(int id)
        {
            await _subscriptionService.CancelAsync(
                GetUserId(),
                id);

            return NoContent();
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
