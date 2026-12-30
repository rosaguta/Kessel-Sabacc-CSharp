using System.Net.Sockets;
using KesselSabacc.Client;
using KesselSabacc.Client.Rendering;
using KesselSabacc.Protocol;
using RulesEngine;


Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.Clear();

ScreenBuffer buffer = new(Console.WindowWidth, Console.WindowHeight);

GameStateView testState = new()
{
    Round = 1,
    Turn = 1,
    TurnsPerRound = 3,
    Sabacc = 1,
    You = new PlayerView
    {
        Id = 0,
        BloodCard = new NumberCard { Family = Family.Blood, Number = Number.One },
        SandCard = new NumberCard { Family = Family.Sand, Number = Number.Five },
        Chips = 6,
        ShiftTokens = [ShiftToken.FreeDraw, ShiftToken.Refund, ShiftToken.GeneralTariff],
    },
};

TableView table = new();
table.Draw(buffer, testState);
buffer.Flush();

Console.ReadKey(true);
Console.CursorVisible = true;
return;
// TODO: need to change where ip and port are provided when the client is running
// Usage: Kessel-Sabacc-client [host=localhost] [port=11000]
string host = args.Length > 0 ? args[0] : "localhost";
int port = args.Length > 1 && int.TryParse(args[1], out int p) ? p : ProtocolDefaults.Port;

TcpClient tcp = new();
await tcp.ConnectAsync(host, port);
await using JsonLineConnection<ClientMessage, ServerMessage> server = new(tcp);
Console.WriteLine($"Connected to {host}:{port}. Waiting for the other players...");

int myId = -1;
GameStateView? state = null;

while (true)
{
    ServerMessage? message = await server.ReceiveAsync();
    switch (message)
    {
        case null:
            Console.WriteLine("The server closed the connection.");
            return;

        case WelcomeMessage welcome:
            myId = welcome.PlayerId;
            Console.WriteLine($"You are Player {myId} of {welcome.PlayerCount}.");
            break;

        case StateMessage stateMessage:
            state = stateMessage.State;
            Terminal.RenderTerminal(state);
            break;

        case YourTurnMessage when state != null:
            await server.SendAsync(new ActionMessage(Terminal.GetTerminalInput(state)));
            break;

        case KeepCardPromptMessage prompt:
            await server.SendAsync(new KeepCardAnswerMessage(Terminal.GetPlayerCardDecision(prompt.DrawnCard)));
            break;

        case ActionRejectedMessage rejected:
            Console.WriteLine($"Action failed: {rejected.Reason}");
            break;

        case RoundResultMessage roundResult:
            Terminal.PrintRoundResult(roundResult.Result, myId);
            break;

        case GameOverMessage gameOver:
            Console.WriteLine($"\nGAME OVER: {gameOver.Reason}");
            Console.WriteLine(gameOver.WinnerIds.Contains(myId)
                ? "You win!"
                : $"Winners: {(gameOver.WinnerIds.Count == 0 ? "none" : string.Join(", ", gameOver.WinnerIds.Select(id => $"Player {id}")))}");
            return;

        default:
            Console.WriteLine($"Unexpected message: {message.GetType().Name}");
            break;
    }
}
