# Kessel Sabacc architecture

`Game` runs the rules on top of `Dealer`, which owns the players and cards.
The server hosts both. Clients only exchange protocol messages with it.
The diagrams show the main members, not every field and method.

## Rules engine

```mermaid
classDiagram
    class Game {
        +GamePhase CurrentPhase
        +int CurrentRound
        +int CurrentTurn
        +Player ActivePlayer
        +Prepare() bool
        +ApplyAction(PlayerAction action) bool
        +ResolveCardDecision(int playerId, bool keepDrawnCard) bool
        +ResolveEndOfRound() RoundResult
    }
    class Dealer {
        +int Sabacc
        +AddParticipant(Player player) bool
        +FindPlayer(int playerId) Player
        +DealCards() void
        +HandleShiftToken() bool
        +RemovePlayer(int playerId) bool
    }
    class Player {
        +int Id
        +int Chips
        +int UsedChips
        +bool MatchingPair
        +SpendChips() void
        +RefundChips() void
        +TaxChips(int extraPenalty) void
    }
    class NumberCard {
        +Family Family
        +Number Number
    }
    class PlayerAction {
        <<record>>
        +int PlayerId
        +int RoundNumber
        +int TurnNumber
        +int TargetPlayerId
        +int SabaccNumber
    }
    class RoundResult {
        <<record>>
        +List~int~ Winners
        +List~int~ Losers
    }
    class GamePhase {
        <<enumeration>>
        AwaitingPlayerAction
        AwaitingCardDecision
        ProcessingDiceRoll
        RoundEnd
        GameOver
    }
    class ActionType {
        <<enumeration>>
        Stand
        DrawBloodDeck
        DrawBloodDiscard
        DrawSandDeck
        DrawSandDiscard
        UseToken
    }
    class ShiftToken {
        <<enumeration>>
        FreeDraw
        Refund
        ExtraRefund
        GeneralTariff
        TargetTariff
        Embargo
        Markdown
        Immunity
        GeneralAudit
        TargetAudit
        MajorFraud
        Embezzlement
        CookTheBooks
        Exhaustion
        DirectTransaction
        PrimeSabacc
    }
    class Family {
        <<enumeration>>
        Sand
        Blood
    }
    class Number {
        <<enumeration>>
        Sylop
        One
        Two
        Three
        Four
        Five
        Six
        Imposter
    }

    Game o-- "1" Dealer : holds
    Game --> GamePhase : current phase
    Game ..> PlayerAction : applies
    Game ..> RoundResult : returns
    Dealer o-- "0..4" Player : players
    Dealer o-- "*" NumberCard : 4 card stacks
    Player --> "2..3" NumberCard : hand and drawn card
    Player --> "*" ShiftToken : unused and used
    PlayerAction --> ActionType : type
    PlayerAction --> ShiftToken : token
    NumberCard --> Family
    NumberCard --> Number
```

## Projects

Arrows are project references. The client reaches `RulesEngine` through the protocol project.

```mermaid
flowchart TD
    client[Kessel-Sabacc-client] --> protocol[Kessel-Sabacc-protocol]
    server[Kessel-Sabacc-server] --> protocol
    server --> engine[RulesEngine]
    protocol --> engine
```

## Protocol

The server uses `JsonLineConnection<ServerMessage, ClientMessage>`. The client uses the same class with the types swapped.

```mermaid
classDiagram
    direction LR
    class JsonLineConnection {
        +SendAsync(TSend message) Task
        +ReceiveAsync() Task
    }
    class ServerMessage {
        <<abstract>>
    }
    class ClientMessage {
        <<abstract>>
    }
    class WelcomeMessage {
        +int PlayerId
        +int PlayerCount
    }
    class ActionRejectedMessage {
        +string Reason
    }
    class GameOverMessage {
        +List~int~ WinnerIds
        +string Reason
    }
    class KeepCardAnswerMessage {
        +bool Keep
    }

    JsonLineConnection ..> ServerMessage : carries
    JsonLineConnection ..> ClientMessage : carries
    ServerMessage <|-- WelcomeMessage
    ServerMessage <|-- StateMessage
    ServerMessage <|-- YourTurnMessage
    ServerMessage <|-- KeepCardPromptMessage
    ServerMessage <|-- ActionRejectedMessage
    ServerMessage <|-- RoundResultMessage
    ServerMessage <|-- GameOverMessage
    ClientMessage <|-- ActionMessage
    ClientMessage <|-- KeepCardAnswerMessage
    StateMessage --> "1" GameStateView
    GameStateView --> "1" PlayerView : You
    GameStateView --> "*" OpponentView : Opponents
    GameStateView --> "0..2" NumberCard : face-up cards
    PlayerView --> "2..3" NumberCard : hand and drawn card
    KeepCardPromptMessage --> "1" NumberCard
    RoundResultMessage --> "1" RoundResult
    ActionMessage --> "1" PlayerAction
```

## One turn

```mermaid
sequenceDiagram
    participant C as Client
    participant S as Server
    participant G as Game
    participant D as Dealer
    S-)C: StateMessage
    S-)C: YourTurnMessage
    C-)S: ActionMessage
    S->>G: ApplyAction
    opt player draws a card
        G->>D: DrawBloodCard, DrawSandCard or a discard draw
        D-->>G: true
        G-->>S: true
        S-)C: KeepCardPromptMessage
        C-)S: KeepCardAnswerMessage
        S->>G: ResolveCardDecision
        G->>D: HandlePlayerInHandCardToMainHand
    end
```
