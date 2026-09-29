using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Repositories
{
    public interface IMedicalRecordRepository
    {
        Task<MedicalRecordViewModel?> GetByIdAsync(int id);
        Task<MedicalRecordViewModel?> GetByAppointmentIdAsync(int appointmentId);
        Task<bool> AddAsync(MedicalRecordViewModel model);
        Task<List<MedicalRecordViewModel>> GetDeletedAsync();
        Task<bool> SoftDeleteAsync(int id);
        Task<bool> RestoreAsync(int id);
        Task<bool> PermanentDeleteAsync(int id);
    }
}