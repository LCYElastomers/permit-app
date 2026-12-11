namespace PermitControl.EquipmentConnector;

/// <summary>
/// Temporary testing compatibility for SQL Server TLS trust.
/// Production must use a trusted certificate with matching DNS identity.
/// </summary>
public static class OpfSqlTlsSettings
{
    public const string TrustServerCertificateVariable = "OPF_SQL_TRUST_SERVER_CERTIFICATE";
    public const string TrustServerCertificateConfigKey = "OpfSql:TrustServerCertificate";

    public const string DisabledValidationWarning =
        "OPF_SQL_TRUST_SERVER_CERTIFICATE is enabled. SQL Server TLS certificate validation is disabled. "
        + "Encrypt remains true. This is a temporary testing compatibility setting. "
        + "Production must use a trusted SQL Server certificate with a matching DNS identity.";

    public static bool ReadTrustServerCertificate(IConfiguration configuration)
    {
        var raw = configuration[TrustServerCertificateVariable]
            ?? configuration[TrustServerCertificateConfigKey];
        return ParseBoolean(raw, defaultValue: false);
    }

    public static bool ParseBoolean(string? value, bool defaultValue = false)
    {
        if (string.IsNullOrWhiteSpace(value)) return defaultValue;
        if (bool.TryParse(value.Trim(), out var parsed)) return parsed;
        if (value.Equals("1", StringComparison.OrdinalIgnoreCase)) return true;
        if (value.Equals("0", StringComparison.OrdinalIgnoreCase)) return false;
        if (value.Equals("yes", StringComparison.OrdinalIgnoreCase)) return true;
        if (value.Equals("no", StringComparison.OrdinalIgnoreCase)) return false;
        return defaultValue;
    }

    /// <summary>
    /// Always encrypts. TrustServerCertificate follows the temporary testing flag only.
    /// </summary>
    public static (bool Encrypt, bool TrustServerCertificate) ResolveTls(bool trustServerCertificate) =>
        (Encrypt: true, TrustServerCertificate: trustServerCertificate);
}
