using KesselSabacc.Protocol;
using RulesEngine;

namespace KesselSabacc.Client;
//TODO: need to change to a terminal rendered game with colors. 
//      still need to make a design
/// <summary>
/// The terminal UI from the C++ main.cpp, reading the state the server sends
/// instead of the Game and Dealer objects.
/// </summary>
public static class Terminal
{
    private static readonly Dictionary<ShiftToken, string> ShiftTokenToString = new()
    {
        [ShiftToken.FreeDraw] = "Free Draw",
        [ShiftToken.Refund] = "Refund",
        [ShiftToken.ExtraRefund] = "Extra Refund",
        [ShiftToken.GeneralTariff] = "General Tariff",
        [ShiftToken.TargetTariff] = "Target Tariff",
        [ShiftToken.Embargo] = "Embargo",
        [ShiftToken.Markdown] = "Markdown",
        [ShiftToken.Immunity] = "Immunity",
        [ShiftToken.GeneralAudit] = "General Audit",
        [ShiftToken.TargetAudit] = "Target Audit",
        [ShiftToken.MajorFraud] = "Major Fraud",
        [ShiftToken.Embezzlement] = "Embezzlement",
        [ShiftToken.CookTheBooks] = "Cook The Books",
        [ShiftToken.Exhaustion] = "Exhaustion",
        [ShiftToken.DirectTransaction] = "Direct Transaction",
        [ShiftToken.PrimeSabacc] = "Prime Sabacc",
    };

    private const int TokenMenuStart = 6;

    private static string EnumToString(ShiftToken token) =>
        ShiftTokenToString.GetValueOrDefault(token, token.ToString());

    private static void PrintPlayerList(List<int> playerIds, int myId)
    {
        if (playerIds.Count == 0)
        {
            Console.WriteLine("None");
            return;
        }
        foreach (int playerId in playerIds)
            Console.WriteLine($"Player {playerId}{(playerId == myId ? " (you)" : "")}");
    }

    public static void PrintRoundResult(RoundResult result, int myId)
    {
        Console.WriteLine("\n================Winners===================");
        PrintPlayerList(result.Winners, myId);
        Console.WriteLine("\n================Losers====================");
        PrintPlayerList(result.Losers, myId);
    }

    public static void RenderTerminal(GameStateView state)
    {
        PlayerView you = state.You;
        Console.WriteLine("\n========================================");
        Console.WriteLine($"ROUND {state.Round} | TURN {state.Turn}/{state.TurnsPerRound} | Sabacc: {state.Sabacc}");

        Console.WriteLine("\n================Dealer===================");
        Console.WriteLine($"Remaining blood cards: {state.BloodDeckCount} | Remaining sand cards: {state.SandDeckCount}");
        Console.WriteLine($"Face-up: {state.FaceUpBloodCard?.ToString() ?? "-"} | Face-up: {state.FaceUpSandCard?.ToString() ?? "-"}");

        Console.WriteLine("\n================Opponents================");
        foreach (OpponentView opponent in state.Opponents)
        {
            Console.WriteLine($"Player {opponent.Id}: {opponent.Chips} chips ({opponent.UsedChips} in pot), "
                              + $"{opponent.ShiftTokenCount} tokens{(opponent.StoodThisTurn ? ", standing" : "")}"
                              + (opponent.Id == state.ActivePlayerId ? "  <- playing" : ""));
        }

        Console.WriteLine($"\n================You (Player {you.Id})===========");
        if (you.IsEliminated)
        {
            Console.WriteLine("You are out of chips. Watching the rest of the game.");
        }
        else
        {
            Console.WriteLine($"Hand: {you.BloodCard} | {you.SandCard}");
            Console.WriteLine($"Chips: {you.Chips} ({you.UsedChips} in pot)");
            Console.WriteLine($"Tokens: {(you.ShiftTokens.Count == 0 ? "none" : string.Join(", ", you.ShiftTokens.Select(EnumToString)))}");
        }
        Console.WriteLine("========================================");
        if (!state.IsYourTurn)
            Console.WriteLine($"Waiting for Player {state.ActivePlayerId}...");
    }

    public static bool GetPlayerCardDecision(NumberCard drawnCard)
    {
        Console.Write($"\nDo you take the {drawnCard}? (y/n): ");
        string? choice = Console.ReadLine();
        return choice?.Trim().StartsWith('y') ?? false;
    }

    public static int GetPlayerSabaccNumberDecision()
    {
        int choice = 0;
        while (choice is <= 0 or >= 7)
            choice = ReadInt("\nWhat is the new sabacc number? (1-6): ");
        return choice;
    }

    public static PlayerAction GetTerminalInput(GameStateView state)
    {
        PlayerView player = state.You;
        PlayerAction action = new()
        {
            PlayerId = player.Id,
            RoundNumber = state.Round,
            TurnNumber = state.Turn,
            Type = ActionType.Stand,
        };

        if (player.MustStand)
        {
            Console.WriteLine("You must stand this turn.");
            return action;
        }

        bool canUseTokens = player.CanUseToken && player.ShiftTokens.Count > 0;
        Console.WriteLine("Choose Action:");
        Console.WriteLine("1. Stand");
        if (player.CanDraw)
        {
            Console.WriteLine("2. Draw Blood Deck\n3. Draw Blood Discard\n4. Draw Sand Deck\n5. Draw Sand Discard");
        }
        if (canUseTokens)
        {
            for (int i = 0; i < player.ShiftTokens.Count; i++)
                Console.WriteLine($"{TokenMenuStart + i}. Use token {EnumToString(player.ShiftTokens[i])}");
        }

        while (true)
        {
            int choice = ReadInt("> ");
            if (canUseTokens && choice >= TokenMenuStart && choice < TokenMenuStart + player.ShiftTokens.Count)
            {
                ShiftToken token = player.ShiftTokens[choice - TokenMenuStart];
                action = action with { Type = ActionType.UseToken, Token = token };
                switch (token)
                {
                    case ShiftToken.TargetTariff:
                    case ShiftToken.Embargo:
                    case ShiftToken.TargetAudit:
                    case ShiftToken.DirectTransaction:
                    case ShiftToken.Exhaustion:
                        Console.WriteLine($"Opponents: {string.Join(", ", state.Opponents.Select(o => o.Id))}");
                        action = action with { TargetPlayerId = ReadInt("Target player id: ") };
                        break;
                    case ShiftToken.PrimeSabacc:
                        action = action with { SabaccNumber = GetPlayerSabaccNumberDecision() };
                        break;
                }
                return action;
            }

            ActionType? type = choice switch
            {
                1 => ActionType.Stand,
                2 when player.CanDraw => ActionType.DrawBloodDeck,
                3 when player.CanDraw => ActionType.DrawBloodDiscard,
                4 when player.CanDraw => ActionType.DrawSandDeck,
                5 when player.CanDraw => ActionType.DrawSandDiscard,
                _ => null,
            };
            if (type != null)
                return action with { Type = type.Value };
            Console.WriteLine("Not an option, try again.");
        }
    }

    private static int ReadInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? line = Console.ReadLine();
            if (line == null)
                throw new EndOfStreamException("Input closed.");
            if (int.TryParse(line, out int value))
                return value;
        }
    }
}
