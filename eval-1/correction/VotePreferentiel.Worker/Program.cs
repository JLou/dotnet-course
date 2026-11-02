using VotePreferentiel;

if (args.Length > 0 && args[0] == "--generate-votes")
{
    if (args.Length is < 2 or > 3)
    {
        Console.Error.WriteLine(
            "Usage: VotePreferentiel.Worker --generate-votes <fichier.json> [nombre-de-votes]"
        );
        return;
    }

    var voteCount = 1_000_000;
    if (args.Length == 3 && (!int.TryParse(args[2], out voteCount) || voteCount <= 0))
    {
        Console.Error.WriteLine("Le nombre de votes doit être un entier positif.");
        return;
    }

    await VoteFileGenerator.GenerateAsync(args[1], voteCount);
    Console.WriteLine($"{voteCount:N0} votes générés dans {Path.GetFullPath(args[1])}");
    return;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddTransient<IVoteCounter, VoteCounter>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
