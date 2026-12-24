using RulesEngine;

namespace KesselSabacc.Protocol;

/// <summary>
/// What one player is allowed to see of the game. The server builds a separate one for each
/// player, so nobody receives the deck order or the other players' hands.
/// </summary>
public sealed record GameStateView
{
    public int Round { get; init; }
    public int Turn { get; init; }
    public int TurnsPerRound { get; init; }
    public GamePhase Phase { get; init; }
    public int ActivePlayerId { get; init; }
    public int Sabacc { get; init; }

    public int BloodDeckCount { get; init; }
    public int SandDeckCount { get; init; }
    public NumberCard? FaceUpBloodCard { get; init; }
    public NumberCard? FaceUpSandCard { get; init; }

    public required PlayerView You { get; init; }
    public List<OpponentView> Opponents { get; init; } = [];

    public bool IsYourTurn => ActivePlayerId == You.Id;
}

/// <summary>Your own player, with everything you are allowed to know about yourself.</summary>
public sealed record PlayerView
{
    public int Id { get; init; }
    public bool IsEliminated { get; init; }
    public required NumberCard BloodCard { get; init; }
    public required NumberCard SandCard { get; init; }
    public NumberCard? DrawnCard { get; init; }
    public int Chips { get; init; }
    public int UsedChips { get; init; }
    public List<ShiftToken> ShiftTokens { get; init; } = [];
    public bool CanUseToken { get; init; }
    public bool CanDrawForFree { get; init; }
    public bool MustStand { get; init; }
    public bool Immune { get; init; }
    public bool StoodThisTurn { get; init; }

    public bool CanDraw => Chips > 0 || CanDrawForFree;
}

/// <summary>Another player: only what is public at the table.</summary>
public sealed record OpponentView
{
    public int Id { get; init; }
    public int Chips { get; init; }
    public int UsedChips { get; init; }
    public int ShiftTokenCount { get; init; }
    public bool StoodThisTurn { get; init; }
}
