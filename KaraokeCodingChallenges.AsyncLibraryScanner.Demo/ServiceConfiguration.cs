
using KaraokeCodingChallenges.IncrementalScanning;
using KaraokeCodingChallenges.IncrementalScanning.Services;
using KaraokeCodingChallenges.KaraokeFilePairing;
using KaraokeCodingChallenges.LibraryScanner;
using KaraokeCodingChallenges.MediaLibraryDatabase.Repositories;
using KaraokeCodingChallenges.MediaLibraryDatabase.Services;
using Microsoft.Extensions.DependencyInjection;

namespace KaraokeCodingChallenges.AsyncLibraryScanner.Demo;

public static class ServiceConfiguration
{
    public static IServiceCollection AddLibraryScanningServices(
        this IServiceCollection services,
        string connectionString)
    {
        // Library scanning services.
        services.AddTransient<ILibraryScannerService, LibraryScannerService>();
        services.AddScoped<ILibraryScanOrchestrationService, LibraryScanOrchestrationService>();
        services.AddScoped<AsyncLibraryScanService>();

        // File processing services.
        services.AddTransient<FileFingerprintProvider>();
        services.AddTransient<FileChangeDetector>();
        services.AddTransient<LibraryReconciliationService>();
        services.AddTransient<IncrementalScanService>();
        services.AddTransient<KaraokeFilePairingService>();

        // Database repositories.
        services.AddTransient<LibrarySourceRepository>(
            provider => new LibrarySourceRepository(connectionString));

        services.AddTransient<MediaTrackRepository>(
            provider => new MediaTrackRepository(connectionString));

        services.AddTransient<IKaraokeFileRepository>(
            provider => new KaraokeFileRepository(connectionString));

        // Persistence services.
        services.AddTransient<LibraryReconciliationPersistenceService>(
            provider => new LibraryReconciliationPersistenceService(connectionString));

        services.AddTransient<ScannedTrackPersistenceService>(
            provider => new ScannedTrackPersistenceService(
                provider.GetRequiredService<MediaTrackRepository>(),
                connectionString));

        services.AddTransient<KaraokeLibraryPersistenceService>(
            provider => new KaraokeLibraryPersistenceService(
                provider.GetRequiredService<ScannedTrackPersistenceService>(),
                provider.GetRequiredService<IKaraokeFileRepository>(),
                provider.GetRequiredService<KaraokeFilePairingService>(),
                connectionString));

        return services;
    }
}
