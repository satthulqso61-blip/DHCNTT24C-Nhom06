using ClinicHub.Domain.Entities;

namespace ClinicHub.Application.Common.Interfaces;

public interface IMedicalRecordRepository
{
    Task<MedicalRecord?> GetByIdWithDetailsAsync(long id, CancellationToken cancellationToken = default);
    Task<MedicalRecord?> GetByAppointmentIdWithDetailsAsync(long appointmentId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<MedicalRecord> Items, int TotalCount)> GetFinalizedByPatientPagedAsync(
        long patientId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(MedicalRecord record, CancellationToken cancellationToken = default);
}
