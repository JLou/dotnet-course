namespace VotePreferentiel.Tests;

public class VoteCounterTests
{
    [Test]
    public async Task GetWinner_ReturnsWinnerForExampleVotes()
    {
        var model = GetVoteExample();

        var voteCounter = new VoteCounter();
        var winner = voteCounter.GetWinner(model);

        await Assert.That(winner).IsEqualTo("Chloé");
    }

    [Test]
    public async Task GetWinner_ReturnsOnlyCandidate()
    {
        var model = new VoteModel
        {
            Votes = [new() { Choices = ["Alice"] }],
        };

        var voteCounter = new VoteCounter();
        var winner = voteCounter.GetWinner(model);

        await Assert.That(winner).IsEqualTo("Alice");
    }

    [Test]
    public async Task GetWinner_TransfersVotesAfterEliminatingCandidate()
    {
        var model = new VoteModel
        {
            Votes =
            [
                new() { Choices = ["Alice", "Bilal", "Chloé"] },
                new() { Choices = ["Bilal", "Chloé", "Alice"] },
                new() { Choices = ["Bilal", "Chloé", "Alice"] },
                new() { Choices = ["Chloé", "Bilal", "Alice"] },
                new() { Choices = ["Chloé", "Bilal", "Alice"] },
                new() { Choices = ["Chloé", "Alice", "Bilal"] },
                new() { Choices = ["Chloé", "Alice", "Bilal"] },
            ],
        };

        var voteCounter = new VoteCounter();
        var winner = voteCounter.GetWinner(model);

        await Assert.That(winner).IsEqualTo("Chloé");
    }

    [Test]
    public async Task GetWinner_ReturnsWinnerWhenLowestCandidatesAreTied()
    {
        var model = new VoteModel
        {
            Votes =
            [
                new() { Choices = ["Alice", "Chloé", "Bilal"] },
                new() { Choices = ["Bilal", "Chloé", "Alice"] },
                new() { Choices = ["Chloé", "Alice", "Bilal"] },
                new() { Choices = ["Chloé", "Bilal", "Alice"] },
            ],
        };

        var voteCounter = new VoteCounter();
        var winner = voteCounter.GetWinner(model);

        await Assert.That(winner).IsEqualTo("Chloé");
    }

    [Test]
    public async Task GetWinner_ThrowsWhenBallotHasNoChoices()
    {
        var model = new VoteModel
        {
            Votes = [new() { Choices = [] }],
        };

        var voteCounter = new VoteCounter();

        await Assert.That(() => voteCounter.GetWinner(model))
            .Throws<InvalidOperationException>();
    }

    public static VoteModel GetVoteExample()
    {
        return new VoteModel()
        {
            Votes =
            [
                new() { Choices = ["Alice", "Bilal", "Chloé"] },
                new() { Choices = ["Alice", "Chloé", "Bilal"] },
                new() { Choices = ["Bilal", "Chloé", "Alice"] },
                new() { Choices = ["Chloé", "Bilal", "Alice"] },
                new() { Choices = ["Chloé", "Alice", "Bilal"] },
            ],
        };
    }
}
