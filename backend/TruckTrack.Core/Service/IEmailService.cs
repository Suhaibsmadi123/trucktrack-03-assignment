using TruckTrack.Core.Entities;

namespace TruckTrack.Core.Service;
public interface IEmailService
{
    // send the email
    Task SendAsync(string toEmail, string toName, string subject, string htmlBody);
    Task SendPasswordResetAsync(User user, string token);
    // send email it's started
    Task SendTripStartedAsync(Trip trip);
    // send email it's delivered
    Task SendTripDeliveredAsync(Trip trip);
}