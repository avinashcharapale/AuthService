using AuthService.Data.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Core.Services
{
    public interface IOtpService
    {
        OtpToken GenerateOtp(string emailOrPhone);
        Task SendOtpAsync(string emailOrPhone, string code);
    }
    public class OtpService : IOtpService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IEmailService _emailService;

        public OtpService(ApplicationDbContext dbContext, IEmailService emailService)
        {
            _dbContext = dbContext;
            _emailService = emailService;
        }

        public OtpToken GenerateOtp(string emailOrPhone)
        {
            var code = new Random().Next(100000, 999999).ToString();
            var token = new OtpToken
            {
                Id = Guid.NewGuid(),
                EmailOrPhone = emailOrPhone,
                Code = code,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                IsUsed = false
            };

            _dbContext.OtpTokens.Add(token);
            _dbContext.SaveChanges();

            return token;
        }

        public async Task SendOtpAsync(string emailOrPhone, string code)
        {
            await _emailService.SendAsync(emailOrPhone, "Your OTP Code", $"Your OTP is: {code}");
        }
    }
}