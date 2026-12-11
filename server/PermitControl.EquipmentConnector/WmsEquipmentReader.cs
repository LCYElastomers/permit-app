using Microsoft.Data.SqlClient;
using PermitControl.Domain;

namespace PermitControl.EquipmentConnector;

/// <summary>
/// Read-only WMS_DATA access via Microsoft.Data.SqlClient.
/// Encrypt=true with certificate validation enabled (TrustServerCertificate=false).
/// </summary>
public sealed class WmsEquipmentReader(IConfiguration configuration, ILogger<WmsEquipmentReader> log)
{
    public bool IsConfigured => BuildConnectionString() is not null;

    public async Task<(string State, string? ErrorCode, string? ErrorSummary)> CheckAsync(CancellationToken cancellationToken)
    {
        var connectionString = BuildConnectionString();
        if (connectionString is null)
        {
            return (OpfEquipmentConnectionStates.NotConfigured, "opf-not-configured", "WMS_DATA connection is not configured.");
        }

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(OpfEquipmentSource.PingSql, connection)
            {
                CommandTimeout = 15,
            };
            _ = await command.ExecuteScalarAsync(cancellationToken);
            return (OpfEquipmentConnectionStates.Connected, null, null);
        }
        catch (SqlException exception)
        {
            log.LogWarning(exception, "WMS_DATA check failed");
            return Classify(exception);
        }
        catch (Exception exception)
        {
            log.LogWarning(exception, "WMS_DATA check failed");
            return (OpfEquipmentConnectionStates.Unreachable, "opf-unreachable", "SQL Server could not be reached.");
        }
    }

    public async Task<(string State, string? ErrorCode, string? ErrorSummary, IReadOnlyList<OpfEquipmentSourceRow> Rows)> ListAsync(CancellationToken cancellationToken)
    {
        var connectionString = BuildConnectionString();
        if (connectionString is null)
        {
            return (OpfEquipmentConnectionStates.NotConfigured, "opf-not-configured", "WMS_DATA connection is not configured.", []);
        }

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(OpfEquipmentSource.ListSql, connection)
            {
                CommandTimeout = 120,
            };
            var rows = new List<OpfEquipmentSourceRow>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var number = reader.GetString(0).Trim();
                if (number.Length == 0) continue;
                rows.Add(new OpfEquipmentSourceRow(
                    number,
                    reader.IsDBNull(1) ? null : NullIfEmpty(reader.GetString(1)),
                    reader.IsDBNull(2) ? null : NullIfEmpty(reader.GetString(2))));
            }

            return (OpfEquipmentConnectionStates.Connected, null, null, rows);
        }
        catch (SqlException exception)
        {
            log.LogWarning(exception, "WMS_DATA equipment list failed");
            var classified = Classify(exception);
            return (classified.State, classified.ErrorCode, classified.ErrorSummary, []);
        }
        catch (Exception exception)
        {
            log.LogWarning(exception, "WMS_DATA equipment list failed");
            return (OpfEquipmentConnectionStates.Unreachable, "opf-unreachable", "SQL Server could not be reached.", []);
        }
    }

    private string? BuildConnectionString()
    {
        var host = configuration["OPF_SQL_HOST"] ?? configuration["OpfSql:Host"];
        var database = configuration["OPF_SQL_DATABASE"] ?? configuration["OpfSql:Database"] ?? OpfEquipmentSource.Database;
        var user = configuration["OPF_SQL_USER"] ?? configuration["OpfSql:User"];
        var password = configuration["OPF_SQL_PASSWORD"] ?? configuration["OpfSql:Password"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var port = configuration["OPF_SQL_PORT"] ?? configuration["OpfSql:Port"] ?? "1433";
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = $"{host.Trim()},{port.Trim()}",
            InitialCatalog = database.Trim(),
            UserID = user.Trim(),
            Password = password,
            Encrypt = true,
            TrustServerCertificate = false,
            PersistSecurityInfo = false,
            ConnectTimeout = 15,
            ApplicationName = "PermitControl.EquipmentConnector",
        };
        return builder.ConnectionString;
    }

    private static (string State, string? ErrorCode, string? ErrorSummary) Classify(SqlException exception)
    {
        if (exception.Number is 18456 or 18452)
        {
            return (OpfEquipmentConnectionStates.PermissionDenied, "opf-permission-denied", "SQL Server rejected the credentials.");
        }

        if (exception.Message.Contains("certificate", StringComparison.OrdinalIgnoreCase)
            || exception.Message.Contains("SSL", StringComparison.OrdinalIgnoreCase)
            || exception.Message.Contains("TLS", StringComparison.OrdinalIgnoreCase))
        {
            return (OpfEquipmentConnectionStates.CertificateError, "opf-certificate-error", "SQL Server TLS certificate validation failed.");
        }

        return (OpfEquipmentConnectionStates.Unreachable, "opf-unreachable", "SQL Server could not be reached.");
    }

    private static string? NullIfEmpty(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }
}
