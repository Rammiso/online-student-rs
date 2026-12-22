using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using OnlineSrs.Api.Data;

namespace OnlineSrs.Tests;

public class DatabaseConnectionTests
{
    private static IConfiguration Config(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value)))
            .Build();

    [Fact]
    public void Password_comes_from_the_separate_setting_when_the_connection_string_has_none()
    {
        var config = Config(
            ("ConnectionStrings:DefaultConnection", "Server=localhost,1433;Database=OnlineSrs;User Id=sa"),
            ("MSSQL_SA_PASSWORD", "From_Env_1!"));

        var result = new SqlConnectionStringBuilder(DatabaseConnection.Resolve(config));

        Assert.Equal("From_Env_1!", result.Password);
        Assert.Equal("OnlineSrs", result.InitialCatalog);
    }

    [Fact]
    public void A_password_already_in_the_connection_string_is_not_overridden()
    {
        var config = Config(
            ("ConnectionStrings:DefaultConnection", "Server=db;Database=OnlineSrs;User Id=sa;Password=Explicit_1!"),
            ("MSSQL_SA_PASSWORD", "From_Env_1!"));

        var result = new SqlConnectionStringBuilder(DatabaseConnection.Resolve(config));

        Assert.Equal("Explicit_1!", result.Password);
    }

    [Fact]
    public void Missing_connection_string_fails_with_a_clear_message()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => DatabaseConnection.Resolve(Config()));

        Assert.Contains("ConnectionStrings:DefaultConnection", ex.Message);
    }
}
