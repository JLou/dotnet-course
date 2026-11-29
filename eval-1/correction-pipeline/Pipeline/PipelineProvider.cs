using System.Net.Http.Json;

namespace Pipeline;

public class PipelineProvider(HttpClient httpClient)
{
    public async Task<PipelineModel> GetPipelineAsync(
        Uri pipelineUrl,
        CancellationToken cancellationToken = default)
    {
        var pipeline = await httpClient.GetFromJsonAsync<PipelineModel>(
            pipelineUrl,
            cancellationToken);

        if (pipeline?.Jobs is null ||
            pipeline.Jobs.Any(job =>
                job is null ||
                string.IsNullOrWhiteSpace(job.Name) ||
                job.Dependencies is null ||
                job.Dependencies.Any(string.IsNullOrWhiteSpace)))
        {
            throw new InvalidDataException("Le document JSON ne contient pas un pipeline valide.");
        }

        return pipeline;
    }
}
