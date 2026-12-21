namespace RulesEngine;

public record PlayerAction
{
    public int PlayerId;
    public ActionType Type;
    public NumberCard Card;
    public ShiftToken Token;
    public int RoundNumber;
    public int TurnNumber;
    public int TargetPlayerIndex;
    public int SabaccNumber;
}