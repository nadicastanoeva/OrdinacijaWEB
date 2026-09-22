using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Repositories
{
    public interface IDoctorWorkingHoursRepository
    {
        Task<List<DoctorWorkingHours>> GetByDoctorAndRangeAsync(int doctorId, DateTime fromDate, DateTime toDate);
        Task<bool> UpsertAsync(DoctorWorkingHours entry);
        Task<bool> DeleteAsync(int doctorId, DateTime date);
    }
}