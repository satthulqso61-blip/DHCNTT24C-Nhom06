using ClinicHub.Application.Common.Interfaces;
using ClinicHub.Domain.Entities;
using ClinicHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClinicHub.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly ClinicHubDbContext _dbContext;

    public UserRepository(ClinicHubDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<User?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        _dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<User?> GetByIdWithDoctorProfileAsync(long id, CancellationToken cancellationToken = default) =>
        _dbContext.Users
            .Include(x => x.DoctorProfile)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _dbContext.Users
            .Include(x => x.DoctorProfile)
            .FirstOrDefaultAsync(x => x.Email == email, cancellationToken);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _dbContext.Users.AnyAsync(x => x.Email == email, cancellationToken);

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        UserRole? role,
        UserStatus? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        IQueryable<User> query = _dbContext.Users.AsNoTracking();

        if (role.HasValue)
        {
            query = query.Where(x => x.Role == role.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string trimmedSearch = search.Trim();
            if (_dbContext.Database.IsNpgsql())
            {
                string pattern = $"%{trimmedSearch}%";
                query = query.Where(x =>
                    EF.Functions.ILike(x.FullName, pattern) ||
                    EF.Functions.ILike(x.Email, pattern) ||
                    (x.Phone != null && EF.Functions.ILike(x.Phone, pattern)));
            }
            else
            {
                query = query.Where(x =>
                    x.FullName.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                    x.Email.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                    (x.Phone != null && x.Phone.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)));
            }
        }

        int totalCount = await query.CountAsync(cancellationToken);

        List<User> items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        _dbContext.Users.AddAsync(user, cancellationToken).AsTask();
}
