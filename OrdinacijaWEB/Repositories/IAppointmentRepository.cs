using OrdinacijaWEB.Models;

namespace OrdinacijaWeb.Repositories
{
    public interface IAppointmentRepository
    {
        Task<IEnumerable<AppointmentViewModel>> GetFilteredAppointmentsAsync(AppointmentFilterModel filter);
        Task<bool> CreateAsync(AppointmentCreateViewModel model);
        Task<bool> DeleteAsync(int id);
        Task<IEnumerable<Doctor>> GetDoctorsAsync();
        Task<IEnumerable<Patient>> GetPatientsAsync();
        Task<IEnumerable<string>> GetSpecialtiesAsync();
    }
}