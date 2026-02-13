using AppsSquareTask.Context;
using AppsSquareTask.Dtos;
using AppsSquareTask.Models;
using AppsSquareTask.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;

namespace AppsSquareTask.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly ITokenService _tokenService;

        public AuthController(UserManager<ApplicationUser> userManager,ApplicationDbContext context,ITokenService tokenService)
        {
            _userManager = userManager;
            _context = context;
            _tokenService = tokenService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            var user = new ApplicationUser
            {
                Email = dto.Email,
                UserName = dto.Email,
                UserType = dto.UserType,
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok("User registered successfully");
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null ||
                !await _userManager.CheckPasswordAsync(user, dto.Password))
                return Unauthorized();

            var accessToken = await _tokenService.GenerateAccessToken(user);
            var refreshToken = _tokenService.GenerateRefreshToken();

            var entity = new RefreshToken
            {
                TokenHash = _tokenService.HashToken(refreshToken),
                Created = DateTime.UtcNow,
                Expires = DateTime.UtcNow.AddDays(7),
                UserId = user.Id
            };

            _context.RefreshTokens.Add(entity);
            await _context.SaveChangesAsync();

            return Ok(new { accessToken, refreshToken });
        }
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(RefreshDto dto)
        {
            var hashed = _tokenService.HashToken(dto.RefreshToken);

            var stored = await _context.RefreshTokens
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.TokenHash == hashed);

            if (stored == null || !stored.IsActive)
                return Unauthorized();

            stored.Revoked = DateTime.UtcNow;

            var newRefresh = _tokenService.GenerateRefreshToken();

            _context.RefreshTokens.Add(new RefreshToken
            {
                TokenHash = _tokenService.HashToken(newRefresh),
                Created = DateTime.UtcNow,
                Expires = DateTime.UtcNow.AddDays(7),
                UserId = stored.UserId
            });

            var newAccess = await _tokenService.GenerateAccessToken(stored.User);

            await _context.SaveChangesAsync();

            return Ok(new { accessToken = newAccess, refreshToken = newRefresh });
        }
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(RefreshDto dto)
        {
            var hashed = _tokenService.HashToken(dto.RefreshToken);

            var token = await _context.RefreshTokens
                .FirstOrDefaultAsync(x => x.TokenHash == hashed);

            if (token == null)
                return NotFound();

            token.Revoked = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok("Logged out successfully");
        }
        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOtp(string email)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return BadRequest();

            var code = new Random().Next(100000, 999999).ToString();

            _context.EmailOtps.Add(new EmailOtp
            {
                Email = email,
                Code = code,
                ExpiryDate = DateTime.UtcNow.AddMinutes(5),
                IsUsed = false
            });

            await _context.SaveChangesAsync();

            return Ok(new { otp = code }); // في الواقع يتبعت Email
        }
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            var otp = await _context.EmailOtps
                .FirstOrDefaultAsync(x =>
                    x.Email == dto.Email &&
                    x.Code == dto.Otp &&
                    !x.IsUsed &&
                    x.ExpiryDate > DateTime.UtcNow);

            if (otp == null)
                return BadRequest("Invalid or expired OTP");

            var user = await _userManager.FindByEmailAsync(dto.Email);

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var result = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            otp.IsUsed = true;
            await _context.SaveChangesAsync();

            return Ok("Password reset successfully");
        }
    }
}
