namespace Pipeline;

public class PipelineScheduler : IPipelineScheduler
{
    public HashSet<string> GetJobNames(PipelineModel pipeline) =>
        pipeline.Jobs.Select(job => job.Name).ToHashSet();

    public List<JobModel> GetRemainingJobs(
        PipelineModel pipeline,
        HashSet<string> completedJobs) =>
        pipeline.Jobs.Where(job => !completedJobs.Contains(job.Name)).ToList();

    public IDictionary<string, int> CountRemainingDependencies(
        List<JobModel> remainingJobs,
        HashSet<string> completedJobs) =>
        remainingJobs.ToDictionary(
            job => job.Name,
            job => job.Dependencies.Count(dependency => !completedJobs.Contains(dependency)));

    public string[] GetReadyJobs(IDictionary<string, int> remainingDependencyCounts) =>
        remainingDependencyCounts
            .Where(entry => entry.Value == 0)
            .Select(entry => entry.Key)
            .ToArray();

    public List<List<string>> GetSchedule(PipelineModel pipeline)
    {
        if (pipeline.Jobs.Count == 0)
        {
            throw new ArgumentException("Le pipeline ne contient aucune tache.", nameof(pipeline));
        }

        var jobNames = GetJobNames(pipeline);
        if (jobNames.Count != pipeline.Jobs.Count)
        {
            throw new ArgumentException("Les noms des taches doivent etre uniques.", nameof(pipeline));
        }

        foreach (var job in pipeline.Jobs)
        {
            foreach (var dependency in job.Dependencies)
            {
                if (!jobNames.Contains(dependency))
                {
                    throw new ArgumentException(
                        $"La dependance '{dependency}' de '{job.Name}' est inconnue.",
                        nameof(pipeline));
                }
            }
        }

        var completedJobs = new HashSet<string>();
        var schedule = new List<List<string>>();

        while (completedJobs.Count < jobNames.Count)
        {
            var remainingJobs = GetRemainingJobs(pipeline, completedJobs);
            var counts = CountRemainingDependencies(remainingJobs, completedJobs);
            var readyJobs = GetReadyJobs(counts);

            if (readyJobs.Length == 0)
            {
                throw new InvalidOperationException(
                    $"Dependances circulaires entre les taches restantes : {string.Join(", ", remainingJobs.Select(job => job.Name))}.");
            }

            schedule.Add(readyJobs.ToList());
            completedJobs.UnionWith(readyJobs);
        }

        return schedule;
    }
}
