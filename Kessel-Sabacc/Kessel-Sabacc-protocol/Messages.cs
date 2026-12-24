using System.Text.Json.Serialization;
using RulesEngine;

namespace KesselSabacc.Protocol;

public static class ProtocolDefaults
{
    public const int Port = 11_000;
}

// Every message is one JSON object on its own line. The "type" property says which message it is:
//   {"type":"welcome","playerId":0,"playerCount":2}
//   {"type":"action","action":{"playerId":0,"type":"Stand","roundNumber":1,"turnNumber":1,...}}

/// <summary>Messages the server sends to a client.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(WelcomeMessage), "welcome")]
[JsonDerivedType(typeof(StateMessage), "state")]
[JsonDerivedType(typeof(YourTurnMessage), "yourTurn")]
[JsonDerivedType(typeof(KeepCardPromptMessage), "keepCard")]
[JsonDerivedType(typeof(ActionRejectedMessage), "actionRejected")]
[JsonDerivedType(typeof(RoundResultMessage), "roundResult")]
[JsonDerivedType(typeof(GameOverMessage), "gameOver")]
public abstract record ServerMessage;

public sealed record WelcomeMessage(int PlayerId, int PlayerCount) : ServerMessage;

public sealed record StateMessage(GameStateView State) : ServerMessage;

public sealed record YourTurnMessage : ServerMessage;

public sealed record KeepCardPromptMessage(NumberCard DrawnCard) : ServerMessage;

public sealed record ActionRejectedMessage(string Reason) : ServerMessage;

public sealed record RoundResultMessage(RoundResult Result) : ServerMessage;

public sealed record GameOverMessage(List<int> WinnerIds, string Reason) : ServerMessage;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ActionMessage), "action")]
[JsonDerivedType(typeof(KeepCardAnswerMessage), "keepCardAnswer")]
public abstract record ClientMessage;

public sealed record ActionMessage(PlayerAction Action) : ClientMessage;

public sealed record KeepCardAnswerMessage(bool Keep) : ClientMessage;
