using FluentAssertions;
using FunkoApiV._2.Models;
using FunkoApiV._2.Seeders;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace FunkoApiRazor.Tests.Unit.Seeders;

[TestFixture]
[Category("Unit")]
public class IdentitySeederTests {
    private Mock<RoleManager<IdentityRole<long>>> _roleManager = null!;
    private Mock<UserManager<AppUser>> _userManager = null!;
    private ServiceProvider _services = null!;

    [SetUp]
    public void SetUp() {
        var roleStore = new Mock<IRoleStore<IdentityRole<long>>>();
        _roleManager = new Mock<RoleManager<IdentityRole<long>>>(
            roleStore.Object,
            Array.Empty<IRoleValidator<IdentityRole<long>>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            NullLogger<RoleManager<IdentityRole<long>>>.Instance);

        var userStore = new Mock<IUserStore<AppUser>>();
        _userManager = new Mock<UserManager<AppUser>>(
            userStore.Object,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<AppUser>(),
            Array.Empty<IUserValidator<AppUser>>(),
            Array.Empty<IPasswordValidator<AppUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<AppUser>>.Instance);

        var collection = new ServiceCollection();
        collection.AddSingleton(_roleManager.Object);
        collection.AddSingleton(_userManager.Object);
        _services = collection.BuildServiceProvider();
    }

    [TearDown]
    public void TearDown() => _services.Dispose();

    [Test]
    public async Task SeedAsync_CuandoNoExistenRolesNiUsuarios_CreaRolesYUsuarios() {
        // Arrange
        _roleManager.Setup(x => x.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        _roleManager.Setup(x => x.CreateAsync(It.IsAny<IdentityRole<long>>())).ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(x => x.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((AppUser?)null);
        _userManager.Setup(x => x.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(x => x.AddToRoleAsync(It.IsAny<AppUser>(), It.IsAny<string>())).ReturnsAsync(IdentityResult.Success);

        // Act
        await IdentitySeeder.SeedAsync(_services, NullLogger.Instance);

        // Assert
        _roleManager.Verify(x => x.CreateAsync(It.Is<IdentityRole<long>>(r => r.Name == "ADMIN")), Times.Once);
        _roleManager.Verify(x => x.CreateAsync(It.Is<IdentityRole<long>>(r => r.Name == "USER")), Times.Once);
        _userManager.Verify(x => x.CreateAsync(It.Is<AppUser>(u => u.Email == "admin@admin.com"), "Admin123!"), Times.Once);
        _userManager.Verify(x => x.AddToRoleAsync(It.Is<AppUser>(u => u.Email == "admin@admin.com"), "ADMIN"), Times.Once);
        _userManager.Verify(x => x.CreateAsync(It.Is<AppUser>(u => u.Email == "user@user.com"), "User123!"), Times.Once);
        _userManager.Verify(x => x.AddToRoleAsync(It.Is<AppUser>(u => u.Email == "user@user.com"), "USER"), Times.Once);
    }

    [Test]
    public async Task SeedAsync_CuandoYaExistenRolesYUsuarios_EsIdempotenteYNoDuplica() {
        // Arrange
        _roleManager.Setup(x => x.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(true);
        _userManager.Setup(x => x.FindByEmailAsync("admin@admin.com"))
            .ReturnsAsync(new AppUser { Email = "admin@admin.com", UserName = "admin@admin.com" });
        _userManager.Setup(x => x.FindByEmailAsync("user@user.com"))
            .ReturnsAsync(new AppUser { Email = "user@user.com", UserName = "user@user.com" });

        // Act
        await IdentitySeeder.SeedAsync(_services, NullLogger.Instance);

        // Assert
        _roleManager.Verify(x => x.CreateAsync(It.IsAny<IdentityRole<long>>()), Times.Never);
        _userManager.Verify(x => x.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task EnsureProductionAdminAsync_ConConfiguracionIncompleta_LanzaExcepcion() {
        // Arrange
        _roleManager.Setup(x => x.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(true);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();

        // Act
        var act = () => IdentitySeeder.EnsureProductionAdminAsync(_services, configuration, NullLogger.Instance);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*BootstrapAdmin*");
        _userManager.Verify(x => x.CreateAsync(It.IsAny<AppUser>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task EnsureProductionAdminAsync_ConConfiguracionValida_CreaAdminYAsignaRol() {
        // Arrange
        _roleManager.Setup(x => x.RoleExistsAsync(It.IsAny<string>())).ReturnsAsync(true);
        _userManager.Setup(x => x.FindByEmailAsync("prod@admin.com")).ReturnsAsync((AppUser?)null);
        _userManager.Setup(x => x.CreateAsync(It.IsAny<AppUser>(), "ProdPass1!")).ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(x => x.AddToRoleAsync(It.IsAny<AppUser>(), "ADMIN")).ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(x => x.IsInRoleAsync(It.IsAny<AppUser>(), "ADMIN")).ReturnsAsync(true);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> {
                ["BootstrapAdmin:Email"] = "prod@admin.com",
                ["BootstrapAdmin:Password"] = "ProdPass1!",
                ["BootstrapAdmin:FirstName"] = "Admin",
                ["BootstrapAdmin:LastName"] = "Prod"
            })
            .Build();

        // Act
        await IdentitySeeder.EnsureProductionAdminAsync(_services, configuration, NullLogger.Instance);

        // Assert
        _userManager.Verify(x => x.CreateAsync(
            It.Is<AppUser>(u => u.Email == "prod@admin.com" && u.Nombre == "Admin" && u.Apellido == "Prod"),
            "ProdPass1!"), Times.Once);
        _userManager.Verify(x => x.AddToRoleAsync(It.Is<AppUser>(u => u.Email == "prod@admin.com"), "ADMIN"), Times.Once);
    }
}
