using System.Threading.Tasks;

namespace FormeSoap.Services
{
    public interface IEmailSender
    {
        Task SendEmailAsync(string email, string subject, string htmlMessage);
    }
}
