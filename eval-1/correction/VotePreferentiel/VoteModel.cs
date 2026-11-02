namespace VotePreferentiel;

public class VoteModel
{
    public List<VoterChoices> Votes { get; set; }
}

public class VoterChoices
{
    public List<string> Choices { get; set; }
}
