namespace VotePreferentiel;

public class VoteCounter : IVoteCounter
{
    public string GetWinner(VoteModel voteModel)
    {
        var candidates = GetCandidates(voteModel);
        while (candidates.Count > 1)
        {
            var firstChoices = GetAllFirstChoices(voteModel);
            var firstChoiceCounts = CountFirstChoices(firstChoices);
            var candidatesWithLeastVotes = GetCandidatesWithLeastVotes(firstChoiceCounts);

            // Remove candidates with the least votes from all voters' choices
            foreach (var candidate in candidatesWithLeastVotes)
            {
                candidates.Remove(candidate);
            }
            foreach (var voter in voteModel.Votes)
            {
                voter.Choices.RemoveAll(choice => candidatesWithLeastVotes.Contains(choice));
            }
        }

        return candidates.First();
    }

    private HashSet<string> GetCandidates(VoteModel voteModel)
    {
        var candidates = voteModel.Votes.SelectMany(v => v.Choices).Distinct().ToHashSet();
        return candidates;
    }

    private List<string> GetAllFirstChoices(VoteModel voteModel)
    {
        return voteModel.Votes.Select(v => v.Choices.First()).ToList();
    }

    private IDictionary<string, int> CountFirstChoices(List<string> firstChoices)
    {
        return firstChoices
            .GroupBy(choice => choice)
            .ToDictionary(group => group.Key, group => group.Count());
    }

    private string[] GetCandidatesWithLeastVotes(IDictionary<string, int> firstChoiceCounts)
    {
        var minVotes = firstChoiceCounts.Values.Min();
        return firstChoiceCounts
            .Where(kvp => kvp.Value == minVotes)
            .Select(kvp => kvp.Key)
            .ToArray();
    }
}
