using System.Text.Json;

namespace VotePreferentiel;

public static class VoteFileGenerator
{
    private static readonly string[] Candidates =
    [
        "Alice", "Amine", "Aïcha", "Bao", "Bilal", "Binta", "Camila", "Chandra",
        "Chloé", "David", "Dounia", "Diego", "Elena", "Emma", "Farah", "Fatima",
        "Gabriel", "Giulia", "Hana", "Hugo", "Ibrahim", "Ilyas", "Inès", "Jamal",
        "José", "Kaïs", "Kenza", "Léa", "Lina", "Maëlle", "Mehdi", "Nadia",
        "Noura", "Omar", "Pablo", "Priya", "Quentin", "Rachid", "Rania", "Samir",
        "Sofia", "Théo", "Ulysse", "Victor", "Wiam", "Yanis", "Yasmine", "Zeynep",
        "Adam", "Moussa",
    ];

    public static async Task GenerateAsync(
        string filePath,
        int voteCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(voteCount);

        var fullPath = Path.GetFullPath(filePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var stream = File.Create(fullPath);
        using var writer = new Utf8JsonWriter(stream);

        writer.WriteStartObject();
        writer.WriteStartArray(nameof(VoteModel.Votes));

        var choices = (string[])Candidates.Clone();
        for (var i = 0; i < voteCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Random.Shared.Shuffle(choices);

            writer.WriteStartObject();
            writer.WriteStartArray(nameof(VoterChoices.Choices));
            foreach (var candidate in choices)
            {
                writer.WriteStringValue(candidate);
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        writer.WriteEndObject();
        writer.Flush();
        await stream.FlushAsync(cancellationToken);
    }
}
