using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Repositories
{
    public interface IDoctorWorkingHoursRepository
    {
        Task<List<DoctorWorkingHours>> GetByDoctorAndRangeAsync(int doctorId, DateTime fromDate, DateTime toDate);
        Task<bool> UpsertAsync(DoctorWorkingHours entry);
        Task<bool> DeleteAsync(int doctorId, DateTime date);
        Task<List<DoctorWorkingHours>> GetDeletedAsync(int doctorId);
        Task<bool> RestoreAsync(int id);
        Task<bool> PermanentDeleteAsync(int id);
    }
}