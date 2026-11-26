namespace ClinicHub.Application.Common.Options;

public sealed class BookingPolicyOptions
{
    public const string SectionName = "BookingPolicy";

    public int LateCancelThresholdHours { get; set; } = 2;
    public int LateCancelLockThreshold { get; set; } = 3;
    public int LateCancelRollingWindowDays { get; set; } = 30;
    public int BookingLockDurationDays { get; set; } = 7;
}
