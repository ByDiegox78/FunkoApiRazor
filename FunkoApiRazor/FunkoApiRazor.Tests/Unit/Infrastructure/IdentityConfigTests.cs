using FluentAssertions;
using FunkoApiV._2.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FunkoApiRazor.Tests.Unit.Infrastructure;

[TestFixture]
[Category("Unit")]
public class IdentityConfigTests {
    private ServiceProvider _provider = null!;

    [SetUp]
    public void SetUp() {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityConfiguration();
        _provider = services.BuildServiceProvider();
    }

    [TearDown]
    public void TearDown() => _provider.Dispose();

    [Test]
    public void AddIdentityConfiguration_ConfiguraOpcionesDePasswordBloqueoYUsuario() {
        // Arrange & Act
        var options = _provider.GetRequiredService<IOptions<IdentityOptions>>().Value;

        // Assert
        options.Password.RequiredLength.Should().Be(8);
        options.Password.RequireDigit.Should().BeTrue();
        options.Password.RequireLowercase.Should().BeTrue();
        options.Password.RequireUppercase.Should().BeTrue();
        options.Password.RequireNonAlphanumeric.Should().BeTrue();

        options.Lockout.DefaultLockoutTimeSpan.Should().Be(TimeSpan.FromMinutes(5));
        options.Lockout.MaxFailedAccessAttempts.Should().Be(5);

        options.User.RequireUniqueEmail.Should().BeTrue();
    }

    [Test]
    public void AddIdentityConfiguration_ConfiguraCookiesDeAplicacionParaRazor() {
        // Arrange
        var monitor = _provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>();

        // Act
        var cookieOptions = monitor.Get(IdentityConstants.ApplicationScheme);

        // Assert
        cookieOptions.LoginPath.Value.Should().Be("/Account/Login");
        cookieOptions.LogoutPath.Value.Should().Be("/Account/SignOut");
        cookieOptions.AccessDeniedPath.Value.Should().Be("/Account/AccessDenied");
        cookieOptions.SlidingExpiration.Should().BeTrue();
        cookieOptions.ExpireTimeSpan.Should().Be(TimeSpan.FromHours(8));
    }

    [Test]
    public async Task AddIdentityConfiguration_RegistraPoliticasRequireAdminYRequireUser() {
        // Arrange
        var policyProvider = _provider.GetRequiredService<IAuthorizationPolicyProvider>();

        // Act
        var adminPolicy = await policyProvider.GetPolicyAsync("RequireAdmin");
        var userPolicy = await policyProvider.GetPolicyAsync("RequireUser");

        // Assert
        adminPolicy.Should().NotBeNull();
        adminPolicy!.Requirements.OfType<RolesAuthorizationRequirement>()
            .Should().ContainSingle()
            .Which.AllowedRoles.Should().BeEquivalentTo(["ADMIN"]);

        userPolicy.Should().NotBeNull();
        userPolicy!.Requirements.OfType<RolesAuthorizationRequirement>()
            .Should().ContainSingle()
            .Which.AllowedRoles.Should().BeEquivalentTo(["USER", "ADMIN"]);
    }
}
