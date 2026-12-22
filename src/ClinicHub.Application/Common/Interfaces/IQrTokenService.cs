namespace ClinicHub.Application.Common.Interfaces;

public interface IQrTokenService
{
    /// <summary>
    /// Generates a compact opaque QR payload in the format CH1:&lt;base64url-token&gt;.
    /// </summary>
    string GeneratePayload();

    /// <summary>
    /// Computes the HMAC-SHA256 hex digest for the given QR payload, or returns null if malformed.
    /// </summary>
    string? HashPayload(string qrPayload);

    /// <summary>
    /// Converts a UTC timestamp into the clinic's local calendar date.
    /// </summary>
    DateOnly GetClinicDate(DateTimeOffset utcNow);

    /// <summary>
    /// Computes the inclusive start-of-day and exclusive end-of-day UTC window for the given clinic date.
    /// </summary>
    (DateTimeOffset ValidFromUtc, DateTimeOffset ExpiresAtUtc) GetDayWindowUtc(DateOnly appointmentDate);
}
