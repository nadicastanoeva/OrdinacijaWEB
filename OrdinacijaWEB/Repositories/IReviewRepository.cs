using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Repositories
{
    public interface IReviewRepository
    {
        Task<(bool Success, string Message)> CreateAsync(ReviewCreateViewModel model);
        Task<List<DoctorReviewViewModel>> GetByDoctorAsync(int doctorId);
        Task<DoctorRatingSummaryViewModel> GetSummaryAsync(int doctorId);
        Task<Dictionary<int, DoctorRatingSummaryViewModel>> GetAllSummariesAsync();
        Task<HashSet<int>> GetReviewedAppointmentIdsAsync(int patientId);
        Task<bool> SoftDeleteAsync(int id);
    }
}