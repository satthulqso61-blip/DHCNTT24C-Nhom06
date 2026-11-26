namespace ClinicHub.Domain.Common;

public abstract class AuditableEntity
{
    public long Id { get; protected set; }
    public DateTimeOffset CreatedAt { get; protected set; }
    public DateTimeOffset? UpdatedAt { get; protected set; }
    public bool IsDeleted { get; protected set; }
    public DateTimeOffset? DeletedAt { get; protected set; }

    public void SetCreatedAudit(DateTimeOffset utcNow)
    {
        CreatedAt = utcNow;
    }

    public void SetUpdatedAudit(DateTimeOffset utcNow)
    {
        UpdatedAt = utcNow;
    }

    public void SoftDelete(DateTimeOffset utcNow)
    {
        IsDeleted = true;
        DeletedAt = utcNow;
        UpdatedAt = utcNow;
    }
}
