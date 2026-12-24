namespace RulesEngine;

public class Player
{
    public const int UnassignedId = -1;

    /// <summary>
    /// Stable identifier assigned by the <see cref="Dealer"/> when the player joins.
    /// Unlike a position in <see cref="Dealer.Players"/>, it never changes when other players are removed.
    /// </summary>
    public int Id { get; internal set; } = UnassignedId;
    public NumberCard BloodCard { get; internal set; } = new() { Family = Family.Blood };
    public NumberCard SandCard { get; internal set; } = new() { Family = Family.Sand };
    public NumberCard? DrawnCard { get; internal set; }
    public bool MatchingPair { get; internal set; }

    /// <summary>
    ///  Property <c>ShiftTokens</c> max amount is always 3 as defined in the constructor
    /// </summary>
    public List<ShiftToken> ShiftTokens { get; private set; }
    public List<ShiftToken> ShiftTokensUsed { get; private set; }
    public int Chips { get; internal set; }
    public int UsedChips { get; internal set; }
    public bool CanDrawForFree { get; internal set; }
    public bool CanUseToken { get; internal set; }
    public bool MustStand { get; internal set; }
    public bool Immune { get; internal set; }
    public bool StoodThisTurn { get; internal set; }

    public Player()
    {
        ShiftTokens = [ShiftToken.FreeDraw, ShiftToken.GeneralAudit, ShiftToken.Markdown];
        ShiftTokensUsed = new List<ShiftToken>();
        Chips = 8;
        UsedChips = 0;
        MustStand = false;
        StoodThisTurn = false;
        MatchingPair = false;
        CanUseToken = true;
        CanDrawForFree = false;
        Immune = false;
    }

    public void SpendChips()
    {
        Chips--;
        UsedChips++;
    }

    public void RefundChips()
    {
        Chips += UsedChips;
        UsedChips = 0;
    }
    // TODO: extra penalty amount should be the difference of the calculated result of the round of that player
    public void TaxChips(int extraPenalty)
    {
        Chips = Chips - UsedChips - extraPenalty;
        UsedChips = 0;
    }

    public void EvaluateMatchingPair()
    {
        MatchingPair = BloodCard.Number == SandCard.Number;
    }

    public void resetState()
    {
        Immune = false;
        CanDrawForFree = false;
        CanUseToken = true;
        MustStand = false;
        StoodThisTurn = false;
        DrawnCard = null;
    }

    /// <summary>
    /// Swaps the drawn card into the main hand and returns the card that was replaced
    /// (null if there was no drawn card).
    /// </summary>
    public NumberCard? SwapInHandCardToMainHand()
    {
        if (DrawnCard == null)
        {
            return null;
        }

        NumberCard replaced;
        switch (DrawnCard.Family)
        {
            case Family.Blood:
                replaced = BloodCard;
                BloodCard = DrawnCard;
                break;
            case Family.Sand:
                replaced = SandCard;
                SandCard = DrawnCard;
                break;
            default:
                return null;
        }

        DrawnCard = null;
        EvaluateMatchingPair();
        return replaced;
    }
}
