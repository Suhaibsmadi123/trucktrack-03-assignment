using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TruckTrack.Core.DTOs;
using TruckTrack.Core.Exceptions;
using TruckTrack.Core.Service;
using TruckTrack.Core.Entities;

namespace TruckTrack.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(IAuthService authService) : ControllerBase
    {
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login(LoginRequestDto dto)
        {
            return Ok(await authService.LoginAsync(dto));
        }

        [AllowAnonymous]
        [HttpPost("register")]
        [ProducesResponseType(typeof(RegisterResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<RegisterResponseDto>> Register(RegisterRequestDto dto)
        {
            var account = await authService.RegisterAsync(dto);
            return StatusCode(StatusCodes.Status201Created, account);
        }

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        [ProducesResponseType(typeof(PasswordResetResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PasswordResetResponseDto>> ForgotPassword(ForgotPasswordRequestDto dto)
        {
            await authService.ForgotPasswordAsync(dto);
            return Ok(new PasswordResetResponseDto("If an account exists for this email, you will receive a password reset link."));
        }

        [AllowAnonymous]
        [HttpPost("reset-password")]
        [ProducesResponseType(typeof(PasswordResetResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PasswordResetResponseDto>> ResetPassword(ResetPasswordRequestDto dto)
        {
            await authService.ResetPasswordAsync(dto);
            return Ok(new PasswordResetResponseDto("Your password has been reset. Log in with your new password."));
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost("accounts")]
        public async Task<ActionResult<CreateAccountResponseDto>> CreateAccount(CreateAccountRequestDto dto)
        {
            var account = await authService.CreateAccountAsync(dto);
            return StatusCode(StatusCodes.Status201Created, account);
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<ActionResult> ChangePassword(ChangePasswordRequestDto dto)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
                throw new UnauthorizedException("Invalid authenticated user.");

            await authService.ChangePasswordAsync(userId, dto);
            return NoContent();
        }
    }
}