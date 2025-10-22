using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace TaskFlow.Web.Services
{
    public class GmailEmailSender : IEmailSender
    {
        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var fromAddress = Environment.GetEnvironmentVariable("EMAIL_USERNAME");
            var password = Environment.GetEnvironmentVariable("EMAIL_PASSWORD");
            if (string.IsNullOrEmpty(fromAddress) || string.IsNullOrEmpty(password))
            {
                Console.WriteLine($"[EMAIL MOCK] To: {email}\nSubject: {subject}\n\n{htmlMessage}");
                return;
            }

            using var smtp = new SmtpClient("smtp.gmail.com")
            {
                Port = 587,
                Credentials = new NetworkCredential(fromAddress, password),
                EnableSsl = true
            };

            var mail = new MailMessage(fromAddress, email, subject, htmlMessage)
            {
                IsBodyHtml = true
            };
            Console.WriteLine($"[EMAIL DEBUG] Sending email to {email} via {fromAddress}");
            await smtp.SendMailAsync(mail);
        }
    }
}