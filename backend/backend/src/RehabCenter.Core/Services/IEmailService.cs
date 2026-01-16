namespace RehabCenter.Core.Services;

public interface IEmailService
{
    Task SendAppointmentReminderAsync(string email, string patientName, DateTime appointmentTime, string serviceName);
    Task SendPasswordResetAsync(string email, string resetToken);
    Task SendWelcomeEmailAsync(string email, string userName);
}


