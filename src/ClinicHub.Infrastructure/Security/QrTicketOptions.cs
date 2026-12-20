namespace ClinicHub.Infrastructure.Security;

public sealed class QrTicketOptions
{
    public const string SectionName = "QrTicket";

    public string SecretKey { get; set; } = string.Empty;
    public string TimeZoneId { get; set; } = "Asia/Ho_Chi_Minh";
}
