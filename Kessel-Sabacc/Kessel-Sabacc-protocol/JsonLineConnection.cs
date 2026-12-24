using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KesselSabacc.Protocol;

/// <summary>
/// Sends and receives messages as JSON, one message per line ("JSON lines").
/// TCP is a stream of bytes, not of messages: one read can return half a message or two of them.
/// Reading up to the next newline gives back exactly one message each time.
/// The serializer never writes a raw newline inside a message, so this is safe.
/// </summary>
/// <typeparam name="TSend">The messages this side sends (<see cref="ServerMessage"/> on the server).</typeparam>
/// <typeparam name="TReceive">The messages this side receives (<see cref="ClientMessage"/> on the server).</typeparam>
public sealed class JsonLineConnection<TSend, TReceive> : IAsyncDisposable
    where TSend : class
    where TReceive : class
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        // Enums as names ("DrawBloodDeck") instead of numbers: easier to read when debugging.
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly TcpClient _client;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;

    public JsonLineConnection(TcpClient client)
    {
        _client = client;
        NetworkStream stream = client.GetStream();
        UTF8Encoding utf8 = new(encoderShouldEmitUTF8Identifier: false);
        _reader = new StreamReader(stream, utf8);
        _writer = new StreamWriter(stream, utf8) { AutoFlush = true, NewLine = "\n" };
    }

    public async Task SendAsync(TSend message, CancellationToken cancellationToken = default)
    {
        // Serializing as TSend (the base type) is what writes the "type" property.
        string json = JsonSerializer.Serialize(message, JsonOptions);
        await _writer.WriteLineAsync(json.AsMemory(), cancellationToken);
    }

    /// <summary>
    /// Waits for the next message. Returns null when the other side closed the connection.
    /// Throws <see cref="JsonException"/> if the line is not a valid message.
    /// </summary>
    public async Task<TReceive?> ReceiveAsync(CancellationToken cancellationToken = default)
    {
        string? line = await _reader.ReadLineAsync(cancellationToken);
        return line is null ? null : JsonSerializer.Deserialize<TReceive>(line, JsonOptions);
    }

    public ValueTask DisposeAsync()
    {
        _reader.Dispose();
        _writer.Dispose();
        _client.Dispose();
        return ValueTask.CompletedTask;
    }
}
