namespace Pipeline.Worker;

public class Worker(
    PipelineProvider pipelineProvider,
    IPipelineScheduler scheduler,
    IConfiguration configuration,
    ILogger<Worker> logger,
    IHostApplicationLifetime applicationLifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var configuredUrl = configuration["PipelineUrl"]
                ?? "https://raw.githubusercontent.com/JLou/dotnet-course/main/eval-1/pipeline.json";

            if (!Uri.TryCreate(configuredUrl, UriKind.Absolute, out var pipelineUrl) ||
                (pipelineUrl.Scheme != Uri.UriSchemeHttp && pipelineUrl.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException("PipelineUrl doit etre une URL HTTP ou HTTPS absolue.");
            }

            logger.LogInformation("Telechargement du pipeline depuis {PipelineUrl}", pipelineUrl);
            var pipeline = await pipelineProvider.GetPipelineAsync(pipelineUrl, stoppingToken);
            var schedule = scheduler.GetSchedule(pipeline);

            for (var index = 0; index < schedule.Count; index++)
            {
                Console.WriteLine($"Groupe {index + 1} : {string.Join(", ", schedule[index])}");
            }

            logger.LogInformation(
                "Planning calcule : {JobCount} taches, {GroupCount} groupes.",
                pipeline.Jobs.Count,
                schedule.Count);
            applicationLifetime.StopApplication();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("Calcul du planning annule.");
        }
        catch (Exception exception)
        {
            Environment.ExitCode = 1;
            logger.LogError(exception, "Impossible de calculer le planning.");
            throw;
        }
    }
}
