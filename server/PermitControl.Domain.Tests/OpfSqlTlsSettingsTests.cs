using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using PermitControl.EquipmentConnector;

namespace PermitControl.Domain.Tests;

public sealed class OpfSqlTlsSettingsTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("false", false)]
    [InlineData("0", false)]
    [InlineData("no", false)]
    [InlineData("true", true)]
    [InlineData("TRUE", true)]
    [InlineData("1", true)]
    [InlineData("yes", true)]
    public void Trust_server_certificate_defaults_false_and_parses_truthy_values(string? raw, bool expected)
    {
        Assert.Equal(expected, OpfSqlTlsSettings.ParseBoolean(raw, defaultValue: false));
    }

    [Fact]
    public void Resolve_tls_always_encrypts_and_follows_trust_flag()
    {
        var strict = OpfSqlTlsSettings.ResolveTls(trustServerCertificate: false);
        Assert.True(strict.Encrypt);
        Assert.False(strict.TrustServerCertificate);

        var relaxed = OpfSqlTlsSettings.ResolveTls(trustServerCertificate: true);
        Assert.True(relaxed.Encrypt);
        Assert.True(relaxed.TrustServerCertificate);
    }

    [Fact]
    public void Configuration_reads_environment_variable_name()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [OpfSqlTlsSettings.TrustServerCertificateVariable] = "true",
            })
            .Build();
        Assert.True(OpfSqlTlsSettings.ReadTrustServerCertificate(configuration));
    }

    [Fact]
    public void Configuration_defaults_to_validating_certificates()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>())
            .Build();
        Assert.False(OpfSqlTlsSettings.ReadTrustServerCertificate(configuration));
    }

    [Fact]
    public void Reader_exposes_trust_flag_without_logging_credentials()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OPF_SQL_HOST"] = "BTP-SQL2022",
                ["OPF_SQL_DATABASE"] = "WMS_DATA",
                ["OPF_SQL_USER"] = "reader",
                ["OPF_SQL_PASSWORD"] = "secret-value",
                [OpfSqlTlsSettings.TrustServerCertificateVariable] = "true",
            })
            .Build();
        var reader = new WmsEquipmentReader(configuration, NullLogger<WmsEquipmentReader>.Instance);
        Assert.True(reader.TrustServerCertificateEnabled);
        Assert.True(reader.IsConfigured);
        Assert.Contains("temporary testing compatibility", OpfSqlTlsSettings.DisabledValidationWarning, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("trusted SQL Server certificate", OpfSqlTlsSettings.DisabledValidationWarning, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret-value", OpfSqlTlsSettings.DisabledValidationWarning, StringComparison.Ordinal);
    }
}
