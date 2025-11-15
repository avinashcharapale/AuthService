using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Core.Services
{
    public interface IEmailService
    {
        Task SendAsync(string to, string subject, string body);
    }
    public class EmailService : IEmailService
    {
        public Task SendAsync(string to, string subject, string body)
        {
            Console.WriteLine($"Sending email to {to}: {subject}\n{body}");
            return Task.CompletedTask;
        }
    }
}
