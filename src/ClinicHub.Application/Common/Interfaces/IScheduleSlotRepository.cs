using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;

namespace ClinicHub.Application.Common.Interfaces;

public interface IScheduleSlotRepository
{
    Task<ScheduleSlot?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<ScheduleSlot?> GetByIdWithDoctorAsync(long id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScheduleSlot>> GetByDoctorAndDateRangeAsync(
        long doctorId,
        DateOnly fromDate,
        DateOnly toDate,
        ScheduleSlotStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<bool> HasOverlappingSlotAsync(
        long doctorId,
        DateTimeOffset startTimeUtc,
        DateTimeOffset endTimeUtc,
        long? excludeSlotId = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(ScheduleSlot slot, CancellationToken cancellationToken = default);

    Task AddRangeAsync(IEnumerable<ScheduleSlot> slots, CancellationToken cancellationToken = default);

    void Remove(ScheduleSlot slot);
}
