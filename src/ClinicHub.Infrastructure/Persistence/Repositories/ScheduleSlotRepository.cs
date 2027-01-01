using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicHub.Infrastructure.Persistence.Repositories;

public sealed class ScheduleSlotRepository : IScheduleSlotRepository
{
    private readonly ClinicHubDbContext _dbContext;

    public ScheduleSlotRepository(ClinicHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<ScheduleSlot?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        _dbContext.ScheduleSlots.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<ScheduleSlot?> GetByIdWithDoctorAsync(long id, CancellationToken cancellationToken = default) =>
        _dbContext.ScheduleSlots
            .Include(x => x.Doctor!)
                .ThenInclude(d => d.User)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ScheduleSlot>> GetByDoctorAndDateRangeAsync(
        long doctorId,
        DateOnly fromDate,
        DateOnly toDate,
        ScheduleSlotStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ScheduleSlot> query = _dbContext.ScheduleSlots
            .AsNoTracking()
            .Include(x => x.Doctor!)
                .ThenInclude(d => d.User)
            .Where(x => x.DoctorId == doctorId && x.WorkDate >= fromDate && x.WorkDate <= toDate);

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        return await query
            .OrderBy(x => x.WorkDate)
            .ThenBy(x => x.StartTimeUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> HasOverlappingSlotAsync(
        long doctorId,
        DateTimeOffset startTimeUtc,
        DateTimeOffset endTimeUtc,
        long? excludeSlotId = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ScheduleSlot> query = _dbContext.ScheduleSlots
            .Where(x => x.DoctorId == doctorId && startTimeUtc < x.EndTimeUtc && endTimeUtc > x.StartTimeUtc);

        if (excludeSlotId.HasValue)
        {
            query = query.Where(x => x.Id != excludeSlotId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public Task AddAsync(ScheduleSlot slot, CancellationToken cancellationToken = default) =>
        _dbContext.ScheduleSlots.AddAsync(slot, cancellationToken).AsTask();

    public Task AddRangeAsync(IEnumerable<ScheduleSlot> slots, CancellationToken cancellationToken = default) =>
        _dbContext.ScheduleSlots.AddRangeAsync(slots, cancellationToken);

    public void Remove(ScheduleSlot slot) =>
        _dbContext.ScheduleSlots.Remove(slot);
}
