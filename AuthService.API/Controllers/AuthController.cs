using AuthService.Core.Services;
using AuthService.Data.Models;
using Microsoft.AspNetCore.Mvc;
using System.Net;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authService;
    private readonly IUserService _userService;

    public AuthController(IAuthenticationService authService, IUserService userService)
    {
        _authService = authService;
        _userService = userService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request) =>
        Ok(await _authService.LoginAsync(request));

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(string token) =>
        Ok(await _authService.RefreshTokenAsync(token));

    [HttpPost("otp-request")]
    public async Task<IActionResult> RequestOtp(OtpLoginRequest request) =>
        Ok(await _authService.SendOtpAsync(request.EmailOrPhone));

    [HttpPost("otp-login")]
    public async Task<IActionResult> OtpLogin(OtpLoginRequest request) =>
        Ok(await _authService.ValidateOtpAsync(request.EmailOrPhone, request.Code));

    [HttpPost("mfa-verify")]
    public async Task<IActionResult> VerifyMfa(MfaVerifyRequest request) =>
        Ok(await _authService.VerifyMfaAsync(request.UserId, request.Code));

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterUserRequest request)
    {
        var result = await _userService.RegisterAsync(request);

        if (!result.Succeeded)
            return BadRequest(result.Errors);

        return Ok(new { message = "User registered successfully" });
    }

    [HttpGet("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(string userId, string token)
    {
        var decodedToken = WebUtility.UrlDecode(token);
        var result = await _userService.ConfirmEmailAsync(userId, decodedToken);
        return result.Succeeded ? Ok("Email confirmed") : BadRequest("Invalid token");
    }

}