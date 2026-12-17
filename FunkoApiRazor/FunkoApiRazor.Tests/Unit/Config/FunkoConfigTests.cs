using FluentAssertions;
using FunkoApiV._2.Config;
using Microsoft.Extensions.Configuration;

namespace FunkoApiRazor.Tests.Unit.Config;

[TestFixture]
[Category("Unit")]
public class FunkoConfigTests {
    [Test]
    public void Init_ConfiguracionCompleta_ExponeConexiones() {
        // Arrange & Act
        FunkoConfig.Init(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> {
                ["ConnectionStrings:Postgre"] = "postgres",
                ["ConnectionStrings:Mongo"] = "mongodb",
                ["ConnectionStrings:Redis"] = "redis",
                ["DatabaseSettings:Name"] = "funkos"
            })
            .Build());

        // Assert
        FunkoConfig.PostgresConnection.Should().Be("postgres");
        FunkoConfig.MongoConnection.Should().Be("mongodb");
        FunkoConfig.RedisConnection.Should().Be("redis");
        FunkoConfig.MongoDatabase.Should().Be("funkos");
    }

    [TestCase("Postgre", "Falta ConnectionStrings:Postgre")]
    [TestCase("Mongo", "Falta ConnectionStrings:Mongo")]
    [TestCase("Redis", "Falta ConnectionStrings:Redis")]
    public void ConnectionString_Ausente_LanzaErrorConNombreDeClave(string key, string message) {
        // Arrange
        FunkoConfig.Init(new ConfigurationBuilder().AddInMemoryCollection().Build());

        // Act
        var action = () => key switch {
            "Postgre" => FunkoConfig.PostgresConnection,
            "Mongo" => FunkoConfig.MongoConnection,
            _ => FunkoConfig.RedisConnection
        };

        // Assert
        action.Should().Throw<InvalidOperationException>().WithMessage(message);
    }

    [Test]
    public void MongoDatabase_Ausente_LanzaErrorConNombreDeClave() {
        // Arrange
        FunkoConfig.Init(new ConfigurationBuilder().AddInMemoryCollection().Build());

        // Act
        var action = () => FunkoConfig.MongoDatabase;

        // Assert
        action.Should().Throw<InvalidOperationException>().WithMessage("Falta DatabaseSettings:Name");
    }
}
