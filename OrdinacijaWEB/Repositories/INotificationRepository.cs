using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Repositories
{
    public interface INotificationRepository
    {
        Task<List<NotificationViewModel>> GetForPatientAsync(int patientId);
        Task<List<NotificationViewModel>> GetForDoctorAsync(int doctorId);
        Task<List<NotificationViewModel>> GetForUserAsync(int userId);
        Task<int> GetUnreadCountAsync(int? userId, int? patientId, int? doctorId);
        Task<bool> MarkAsReadAsync(int id);
        Task<bool> MarkAllAsReadAsync(int? userId, int? patientId, int? doctorId);
    }
}