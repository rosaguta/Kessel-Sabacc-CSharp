namespace RulesEngine;

public record PlayerAction
{
    public int PlayerId;
    public ActionType Type;
    public ShiftToken Token;
    public int RoundNumber;
    public int TurnNumber;
    public int TargetPlayerIndex;
    public int SabaccNumber;
    public int TargetPlayerIndex = -1;
}
