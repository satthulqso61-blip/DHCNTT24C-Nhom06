using System.Security.Cryptography;
using System.Text;
using ClinicHub.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace ClinicHub.Infrastructure.Security;

public sealed class QrTokenService : IQrTokenService
{
    public const string PayloadPrefix = "CH1:";
    private readonly QrTicketOptions _options;
    private readonly TimeZoneInfo _clinicTimeZone;

    public QrTokenService(IOptions<QrTicketOptions> options)
    {
        _options = options.Value;
        _clinicTimeZone = ResolveTimeZone(_options.TimeZoneId);
    }

    public string GeneratePayload()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(32);
        string raw = Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        return string.Concat(PayloadPrefix, raw);
    }

    public string? HashPayload(string qrPayload)
    {
        if (string.IsNullOrWhiteSpace(qrPayload))
        {
            return null;
        }

        string trimmed = qrPayload.Trim();
        if (!trimmed.StartsWith(PayloadPrefix, StringComparison.Ordinal) || trimmed.Length <= PayloadPrefix.Length)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(_options.SecretKey) || _options.SecretKey.Length < 32)
        {
            throw new InvalidOperationException("QrTicket:SecretKey must be configured with at least 32 characters.");
        }

        byte[] keyBytes = Encoding.UTF8.GetBytes(_options.SecretKey);
        byte[] payloadBytes = Encoding.UTF8.GetBytes(trimmed);
        byte[] hash = HMACSHA256.HashData(keyBytes, payloadBytes);
        return Convert.ToHexString(hash);
    }

    public DateOnly GetClinicDate(DateTimeOffset utcNow)
    {
        DateTimeOffset local = TimeZoneInfo.ConvertTime(utcNow, _clinicTimeZone);
        return DateOnly.FromDateTime(local.DateTime);
    }

    public (DateTimeOffset ValidFromUtc, DateTimeOffset ExpiresAtUtc) GetDayWindowUtc(DateOnly appointmentDate)
    {
        DateTime startLocal = appointmentDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        DateTime endLocal = appointmentDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

        DateTimeOffset validFromUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(startLocal, _clinicTimeZone), TimeSpan.Zero);
        DateTimeOffset expiresAtUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(endLocal, _clinicTimeZone), TimeSpan.Zero);
        return (validFromUtc, expiresAtUtc);
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        string[] candidates = [timeZoneId, "Asia/Ho_Chi_Minh", "SE Asia Standard Time"];
        foreach (string id in candidates)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("ClinicUTC+7", TimeSpan.FromHours(7), "Vietnam Time", "Vietnam Time");
    }
}
