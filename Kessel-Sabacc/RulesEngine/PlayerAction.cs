namespace RulesEngine;

public record PlayerAction
{
    public int PlayerId { get; init; }
    public ActionType Type { get; init; }
    public ShiftToken Token { get; init; }
    public int RoundNumber { get; init; }
    public int TurnNumber { get; init; }
    public int TargetPlayerId { get; init; } = Player.UnassignedId;
    public int SabaccNumber { get; init; } = 1;
}
