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
        Task<List<NotificationViewModel>> GetDeletedAsync();
        Task<bool> SoftDeleteAsync(int id);
        Task<bool> RestoreAsync(int id);
        Task<bool> PermanentDeleteAsync(int id);
    }
}