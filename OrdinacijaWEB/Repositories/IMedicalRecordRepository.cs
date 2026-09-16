using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Repositories
{
    public interface IMedicalRecordRepository
    {
        Task<MedicalRecordViewModel?> GetByIdAsync(int id);
        Task<MedicalRecordViewModel?> GetByAppointmentIdAsync(int appointmentId);
        Task<bool> AddAsync(MedicalRecordViewModel model);
    }
}