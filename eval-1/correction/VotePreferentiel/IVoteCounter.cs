namespace VotePreferentiel;

public interface IVoteCounter
{
    string GetWinner(VoteModel voteModel);
}
