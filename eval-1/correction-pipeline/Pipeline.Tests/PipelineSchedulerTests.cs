using System.Text.Json;

namespace Pipeline.Tests;

public class PipelineSchedulerTests
{
    private readonly PipelineScheduler scheduler = new();

    [Test]
    public async Task GetSchedule_ReturnsExampleGroups()
    {
        var pipeline = await ReadPipelineAsync("pipeline.example.json");

        await AssertScheduleAsync(scheduler.GetSchedule(pipeline),
        [
            ["Analyser", "Compiler"],
            ["Tester"],
            ["Creer le paquet"],
            ["Publier"],
        ]);
    }

    [Test]
    public async Task GetSchedule_ReturnsOnlyJob()
    {
        await AssertScheduleAsync(scheduler.GetSchedule(CreatePipeline(Job("Compiler"))),
            [["Compiler"]]);
    }

    [Test]
    public async Task GetSchedule_SeparatesSuccessiveDependenciesEvenWhenInputIsOrdered()
    {
        var pipeline = CreatePipeline(Job("A"), Job("B", "A"), Job("C", "B"));

        await AssertScheduleAsync(scheduler.GetSchedule(pipeline), [["A"], ["B"], ["C"]]);
    }

    [Test]
    public async Task GetSchedule_ThrowsForCircularDependencies()
    {
        var pipeline = CreatePipeline(Job("A", "B"), Job("B", "A"));

        await Assert.That(() => scheduler.GetSchedule(pipeline))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task GetSchedule_ThrowsForEmptyPipeline()
    {
        await Assert.That(() => scheduler.GetSchedule(CreatePipeline()))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task GetSchedule_ThrowsForCycleAfterAnIndependentJob()
    {
        var pipeline = CreatePipeline(Job("Independent"), Job("A", "B"), Job("B", "A"));

        await Assert.That(() => scheduler.GetSchedule(pipeline))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task GetSchedule_ThrowsForSelfDependency()
    {
        await Assert.That(() => scheduler.GetSchedule(CreatePipeline(Job("A", "A"))))
            .Throws<InvalidOperationException>();
    }

    [Test]
    public async Task GetSchedule_ThrowsForUnknownDependency()
    {
        await Assert.That(() => scheduler.GetSchedule(CreatePipeline(Job("A", "Missing"))))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task GetSchedule_ThrowsForDuplicateNames()
    {
        await Assert.That(() => scheduler.GetSchedule(CreatePipeline(Job("A"), Job("A"))))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task GetSchedule_GroupsIndependentJobsAndWaitsForEveryDependency()
    {
        var pipeline = CreatePipeline(
            Job("D", "A", "C"), Job("C", "B"), Job("B"), Job("A"));

        await AssertScheduleAsync(scheduler.GetSchedule(pipeline),
            [["A", "B"], ["C"], ["D"]]);
    }

    [Test]
    public async Task GetSchedule_DoesNotMutateInputAndCanBeRepeated()
    {
        var pipeline = await ReadPipelineAsync("pipeline.example.json");
        var original = JsonSerializer.Serialize(pipeline);
        var first = scheduler.GetSchedule(pipeline);
        var second = scheduler.GetSchedule(pipeline);

        await Assert.That(JsonSerializer.Serialize(pipeline)).IsEqualTo(original);
        await AssertScheduleAsync(second, first.Select(group => group.ToArray()).ToArray());
    }

    [Test]
    public async Task GetJobNames_ReturnsAllDistinctNames()
    {
        var names = scheduler.GetJobNames(CreatePipeline(Job("B"), Job("A"), Job("A")));

        await Assert.That(names.SetEquals(["A", "B"])).IsTrue();
    }

    [Test]
    public async Task GetRemainingJobs_ExcludesCompletedJobs()
    {
        var remaining = scheduler.GetRemainingJobs(
            CreatePipeline(Job("A"), Job("B", "A"), Job("C")), ["A"]);

        await Assert.That(string.Join(",", remaining.Select(job => job.Name)))
            .IsEqualTo("B,C");
    }

    [Test]
    public async Task CountRemainingDependencies_IncludesZeroAndCountsOnlyUnfinishedDependencies()
    {
        var counts = scheduler.CountRemainingDependencies(
            [Job("A"), Job("B", "A"), Job("C", "A", "B")], ["A"]);

        await Assert.That(counts.Count).IsEqualTo(3);
        await Assert.That(counts["A"]).IsEqualTo(0);
        await Assert.That(counts["B"]).IsEqualTo(0);
        await Assert.That(counts["C"]).IsEqualTo(1);
    }

    [Test]
    public async Task GetReadyJobs_ReturnsOnlyJobsWithZeroRemainingDependencies()
    {
        var ready = scheduler.GetReadyJobs(new Dictionary<string, int>
        {
            ["A"] = 0,
            ["B"] = 2,
            ["C"] = 0,
        });

        await Assert.That(string.Join(",", ready.Order())).IsEqualTo("A,C");
    }

    [Test]
    public async Task GetSchedule_ReturnsAllSixteenGroupsForTheFortyShuffledJobs()
    {
        var pipeline = await ReadPipelineAsync("pipeline.json");
        var schedule = scheduler.GetSchedule(pipeline);

        await AssertScheduleAsync(schedule,
        [
            ["Verifier les licences", "Recuperer les sources", "Preparer les outils",
                "Verifier la configuration", "Verifier les secrets", "Verifier les ressources"],
            ["Installer les dependances frontend", "Verifier le formatage",
                "Restaurer les paquets backend", "Preparer la base de test", "Valider les schemas"],
            ["Compiler les migrations", "Analyser la securite frontend", "Compiler le backend",
                "Generer les clients", "Analyser la securite backend"],
            ["Tester les migrations", "Compiler les contrats", "Verifier les types", "Tester le backend"],
            ["Compiler le frontend", "Construire image backend", "Generer la documentation", "Tester les contrats"],
            ["Tester le frontend", "Publier la documentation", "Publier les artefacts"],
            ["Construire image frontend", "Tester integration"],
            ["Scanner les images"],
            ["Signer les images"],
            ["Publier les images"],
            ["Deployer en recette"],
            ["Tester le parcours utilisateur", "Verifier la sante", "Tester les performances"],
            ["Valider la recette"],
            ["Promouvoir en production"],
            ["Creer la version"],
            ["Notifier la livraison"],
        ]);

        var plannedJobs = schedule.SelectMany(group => group).ToList();
        await Assert.That(plannedJobs.Count).IsEqualTo(40);
        await Assert.That(plannedJobs.Distinct().Count()).IsEqualTo(40);

        var completed = new HashSet<string>();
        foreach (var group in schedule)
        {
            foreach (var name in group)
            {
                var job = pipeline.Jobs.Single(job => job.Name == name);
                await Assert.That(job.Dependencies.All(completed.Contains)).IsTrue();
            }

            completed.UnionWith(group);
        }
    }

    private static JobModel Job(string name, params string[] dependencies) =>
        new() { Name = name, Dependencies = dependencies.ToList() };

    private static PipelineModel CreatePipeline(params JobModel[] jobs) =>
        new() { Jobs = jobs.ToList() };

    private static async Task<PipelineModel> ReadPipelineAsync(string fileName)
    {
        await using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Data", fileName));
        return await JsonSerializer.DeserializeAsync<PipelineModel>(stream)
            ?? throw new InvalidDataException("Le fichier de test ne contient pas de pipeline.");
    }

    private static async Task AssertScheduleAsync(List<List<string>> actual, string[][] expected)
    {
        await Assert.That(actual.Count).IsEqualTo(expected.Length);
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(string.Join("|", actual[index].Order(StringComparer.Ordinal)))
                .IsEqualTo(string.Join("|", expected[index].Order(StringComparer.Ordinal)));
        }
    }
}
