namespace RulesEngine;

public enum GamePhase
{
    AwaitingPlayerAction,
    /// <summary>The active player drew a card and must decide to keep or discard it.</summary>
    AwaitingCardDecision,
    ProcessingDiceRoll,
    RoundEnd,
    GameOver
}