using System.Text.Json;

namespace VotePreferentiel;

public class Worker(
    ILogger<Worker> logger,
    IVoteCounter voteCounter,
    IConfiguration configuration,
    IHostEnvironment environment,
    IHostApplicationLifetime applicationLifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var configuredPath = configuration["VoteFilePath"];
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            throw new InvalidOperationException("La configuration VoteFilePath est obligatoire.");
        }

        var filePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath);

        logger.LogInformation("Lecture des votes depuis {FilePath}", filePath);

        await using var stream = File.OpenRead(filePath);
        var voteModel = await JsonSerializer.DeserializeAsync<VoteModel>(
            stream,
            cancellationToken: stoppingToken);

        if (voteModel?.Votes is not { Count: > 0 })
        {
            throw new InvalidDataException("Le fichier ne contient aucun vote.");
        }

        var winner = voteCounter.GetWinner(voteModel);
        logger.LogInformation(
            "Gagnant calculé pour {VoteCount} votes : {Winner}",
            voteModel.Votes.Count,
            winner);

        applicationLifetime.StopApplication();
    }
}