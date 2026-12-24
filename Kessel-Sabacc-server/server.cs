using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using KesselSabacc.Protocol;
using KesselSabacc.Server;
using RulesEngine;

//TODO: need to implement variable playercount within the already running server
int playerCount = 2;

Dealer dealer = new();
Game game = new(dealer);
Dictionary<int, JsonLineConnection<ServerMessage, ClientMessage>> connections = [];

TcpListener listener = new(IPAddress.Any, ProtocolDefaults.Port);
listener.Start();
Console.WriteLine($"Waiting for {playerCount} players on port {ProtocolDefaults.Port}...");
while (connections.Count < playerCount)
{
    TcpClient tcp = await listener.AcceptTcpClientAsync();
    Player player = new();
    dealer.AddParticipant(player);
    JsonLineConnection<ServerMessage, ClientMessage> connection = new(tcp);
    connections[player.Id] = connection;
    Console.WriteLine($"Player {player.Id} connected from {tcp.Client.RemoteEndPoint}.");
    await connection.SendAsync(new WelcomeMessage(player.Id, playerCount));
}
listener.Stop();

if (!game.Prepare())
{
    Console.Error.WriteLine("Not enough players to start.");
    return 1;
}

try
{
    while (!game.IsGameOver())
    {
        switch (game.CurrentPhase)
        {
            case GamePhase.AwaitingPlayerAction:
            {
                await BroadcastStateAsync();
                Player active = game.ActivePlayer;
                await SendAsync(active.Id, new YourTurnMessage());

                ClientMessage? message = await ReceiveFromAsync(active.Id);
                if (message is not ActionMessage { Action: var action })
                {
                    await SendAsync(active.Id, new ActionRejectedMessage("Expected an action."));
                    break;
                }

                action = action with { PlayerId = active.Id };
                bool applied = game.ApplyAction(action);
                Console.WriteLine($"Player {active.Id}: {action.Type}{(action.Type == ActionType.UseToken ? $" {action.Token}" : "")} -> {(applied ? "ok" : "rejected")}");
                if (!applied)
                    await SendAsync(active.Id, new ActionRejectedMessage("Action failed."));
                break;
            }
            case GamePhase.AwaitingCardDecision:
            {
                Player active = game.ActivePlayer;
                await SendAsync(active.Id, new KeepCardPromptMessage(active.DrawnCard!));

                ClientMessage? message = await ReceiveFromAsync(active.Id);
                if (message is not KeepCardAnswerMessage answer || !game.ResolveCardDecision(active.Id, answer.Keep))
                    await SendAsync(active.Id, new ActionRejectedMessage("Expected a keep/discard answer."));
                break;
            }
            case GamePhase.RoundEnd:
            {
                RoundResult result = game.ResolveEndOfRound();
                Console.WriteLine($"Round over. Winners: [{string.Join(", ", result.Winners)}]");
                await BroadcastAsync(new RoundResultMessage(result));
                break;
            }
            default:
                throw new InvalidOperationException($"Unhandled game phase {game.CurrentPhase}.");
        }
    }

    List<int> winners = dealer.Players.Select(p => p.Id).ToList();
    Console.WriteLine($"Game over. Winners: [{string.Join(", ", winners)}]");
    await BroadcastAsync(new GameOverMessage(winners, "Game finished."));
}
catch (ClientDisconnectedException e)
{
    Console.WriteLine($"Player {e.PlayerId} disconnected. Ending the game.");
    connections.Remove(e.PlayerId);
    await BroadcastAsync(new GameOverMessage([], $"Player {e.PlayerId} disconnected."));
}

foreach (var connection in connections.Values)
    await connection.DisposeAsync();
return 0;


async Task SendAsync(int playerId, ServerMessage message)
{
    try
    {
        await connections[playerId].SendAsync(message);
    }
    catch (IOException)
    {
        throw new ClientDisconnectedException(playerId);
    }
}

// Sends to every connection, including eliminated players, so they can keep watching.
async Task BroadcastAsync(ServerMessage message)
{
    foreach (var connection in connections.Values)
    {
        try { await connection.SendAsync(message); }
        catch (IOException) { /* possible dead connection  */ }
    }
}

// Each player gets their own view: their own hand, but not anyone else's.
async Task BroadcastStateAsync()
{
    foreach ((int playerId, var connection) in connections)
    {
        try { await connection.SendAsync(new StateMessage(GameStateViews.For(game, dealer, playerId))); }
        catch (IOException) { }
    }
}

// Returns null for a message that is not valid JSON, so the caller can reject it and ask again.
async Task<ClientMessage?> ReceiveFromAsync(int playerId)
{
    try
    {
        return await connections[playerId].ReceiveAsync() ?? throw new ClientDisconnectedException(playerId);
    }
    catch (IOException)
    {
        throw new ClientDisconnectedException(playerId);
    }
    catch (JsonException)
    {
        return null;
    }
}

sealed class ClientDisconnectedException(int playerId) : Exception($"Player {playerId} disconnected.")
{
    public int PlayerId { get; } = playerId;
}
