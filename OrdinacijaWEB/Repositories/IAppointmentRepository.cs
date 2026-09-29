using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Repositories
{
    public interface IAppointmentRepository
    {
        Task<PagedResult<AppointmentViewModel>> GetFilteredAppointmentsAsync(AppointmentFilterModel filter);
        Task<List<AppointmentViewModel>> GetAllFilteredAppointmentsAsync(AppointmentFilterModel filter);
        Task<AppointmentViewModel?> GetByIdAsync(int id);
        Task<bool> CreateAsync(AppointmentCreateViewModel model);
        Task<bool> UpdateAsync(AppointmentViewModel model);
        Task<bool> DeleteAsync(int id);
        Task<IEnumerable<Doctor>> GetDoctorsAsync();
        Task<IEnumerable<Patient>> GetPatientsAsync();
        Task<IEnumerable<string>> GetSpecialtiesAsync();
        Task<bool> CreatePatientAsync(Patient patient);
        Task<List<string>> GetOccupiedSlotsAsync(int doctorId, DateTime date, int? ignoreAppointmentId = null);
        Task<List<AppointmentViewModel>> GetDailyScheduleAsync(int doctorId, DateTime date, CancellationToken ct = default);
        Task<Doctor?> GetDoctorByIdAsync(int id, CancellationToken ct = default);
        Task<List<AppointmentViewModel>> GetDeletedAsync();
        Task<bool> RestoreAsync(int id);
        Task<bool> PermanentDeleteAsync(int id);
    }
}