
using KaraokeCodingChallenges.AsyncLibraryScanner.Demo;
using KaraokeCodingChallenges.IncrementalScanning;
using Microsoft.Extensions.DependencyInjection;

namespace KaraokeCodingChallenges.AsyncLibraryScanner.Tests;

public class ServiceConfigurationTests
{
    private const string ConnectionString = "Data Source=:memory:";

    [Fact]
    public void AddLibraryScanningServices_ResolvesAsyncLibraryScanService()
    {
        // Arrange
        using ServiceProvider provider = CreateServiceProvider();

        using IServiceScope scope = provider.CreateScope();

        // Act
        AsyncLibraryScanService scanner =
            scope.ServiceProvider.GetRequiredService<AsyncLibraryScanService>();

        // Assert
        Assert.NotNull(scanner);
    }

    [Fact]
    public void AddLibraryScanningServices_SameScope_ReturnsSameScannerInstance()
    {
        // Arrange
        using ServiceProvider provider = CreateServiceProvider();

        using IServiceScope scope = provider.CreateScope();

        // Act
        AsyncLibraryScanService firstScanner =
            scope.ServiceProvider.GetRequiredService<AsyncLibraryScanService>();

        AsyncLibraryScanService secondScanner =
            scope.ServiceProvider.GetRequiredService<AsyncLibraryScanService>();

        // Assert
        Assert.Same(firstScanner, secondScanner);
    }

    [Fact]
    public void AddLibraryScanningServices_DifferentScopes_ReturnsDifferentScannerInstances()
    {
        // Arrange
        using ServiceProvider provider = CreateServiceProvider();

        using IServiceScope firstScope = provider.CreateScope();
        using IServiceScope secondScope = provider.CreateScope();

        // Act
        AsyncLibraryScanService firstScanner =
            firstScope.ServiceProvider.GetRequiredService<AsyncLibraryScanService>();

        AsyncLibraryScanService secondScanner =
            secondScope.ServiceProvider.GetRequiredService<AsyncLibraryScanService>();

        // Assert
        Assert.NotSame(firstScanner, secondScanner);
    }

    [Fact]
    public void AddLibraryScanningServices_RootProvider_ThrowsWhenResolvingScopedScanner()
    {
        // Arrange
        using ServiceProvider provider = CreateServiceProvider();

        // Act
        Action resolveScanner = () =>
            provider.GetRequiredService<AsyncLibraryScanService>();

        // Assert
        Assert.Throws<InvalidOperationException>(resolveScanner);
    }

    private static ServiceProvider CreateServiceProvider()
    {
        IServiceCollection services = new ServiceCollection();

        services.AddLibraryScanningServices(ConnectionString);

        return services.BuildServiceProvider(validateScopes: true);
    }
}
