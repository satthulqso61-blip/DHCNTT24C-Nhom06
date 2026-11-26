namespace ClinicHub.Api.Authorization;

public static class AuthorizationPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string DoctorOnly = "DoctorOnly";
    public const string PatientOnly = "PatientOnly";
}
