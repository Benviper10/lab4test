using Microsoft.AspNetCore.Mvc;
using Subscriptions.DTOs;
using Subscriptions.Services;

namespace Subscriptions.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<ActionResult<UserResponse>> Register(
            [FromBody] RegisterRequest request)
        {
            try
            {
                var response = await _authService.RegisterAsync(request);

                return StatusCode(
                    StatusCodes.Status201Created,
                    response);
            }
            catch (ServiceException ex)
            {
                return StatusCode(
                    ex.StatusCode,
                    new { message = ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<ActionResult<LoginResponse>> Login(
            [FromBody] LoginRequest request)
        {
            try
            {
                var response = await _authService.LoginAsync(request);

                return Ok(response);
            }
            catch (ServiceException ex)
            {
                return StatusCode(
                    ex.StatusCode,
                    new { message = ex.Message });
            }
        }
    }
}
