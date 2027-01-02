namespace BagarIo;

using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using BagarIo.Models;

class WebSocketClient
{
    private const int InputsPerSecond = 30;
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

    private readonly ClientWebSocket _ws = new();
    private readonly Uri _serverUri;

    public bool IsConnected => _ws.State == WebSocketState.Open;

    public WebSocketClient(Uri serverUri)
    {
        _serverUri = serverUri;
        _ws.Options.KeepAliveInterval = ConnectionTimeout;
        _ws.Options.KeepAliveTimeout = ConnectionTimeout;
    }

    public async Task<ConnectResponse?> ConnectServer()
    {
        try
        {
            Console.WriteLine("Connecting to server...");
            await _ws.ConnectAsync(_serverUri, CancellationToken.None);
            Console.WriteLine("Connected!");
            var message = await ReceiveMessage();
            return message != null ? JsonSerializer.Deserialize<ConnectResponse>(message) : null;
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error: {e.Message}");
            return null;
        }
    }

    private async Task<string?> ReceiveMessage()
    {
        byte[] buffer = new byte[1024];
        var result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
        return result.MessageType == WebSocketMessageType.Text
            ? Encoding.UTF8.GetString(buffer, 0, result.Count)
            : null;
    }

    public async Task DisconnectServer()
    {
        if (!IsConnected)
            return;

        try
        {
            using var timeout = new CancellationTokenSource(CloseTimeout);
            await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", timeout.Token);
            Console.WriteLine("WebSocket closed.");
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException)
        {
            Console.WriteLine($"Error while closing: {e.Message}");
        }
    }

    public async Task SendPlayerInputs(Func<PlayerInput> getInput, CancellationToken stop)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1.0 / InputsPerSecond));

        try
        {
            while (IsConnected && await timer.WaitForNextTickAsync(stop))
            {
                byte[] data = JsonSerializer.SerializeToUtf8Bytes(getInput());
                await _ws.SendAsync(data, WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        catch (Exception e)
        {
            Console.WriteLine($"Error while sending input: {e.Message}");
            _ws.Abort();
        }
    }

    public async Task GetMapData(MapState mapState)
    {
        var buffer = new byte[4096];
        using var memoryStream = new MemoryStream();

        try
        {
            while (IsConnected)
            {
                memoryStream.SetLength(0);
                WebSocketReceiveResult result;
                do
                {
                    result = await _ws.ReceiveAsync(buffer, CancellationToken.None);
                    if (result.MessageType == WebSocketMessageType.Close)
                        return;
                    memoryStream.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);

                var update = JsonSerializer.Deserialize<GameUpdate>(memoryStream.ToArray());
                if (update != null)
                {
                    lock (mapState)
                        mapState.Apply(update);
                }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error while getting map data: {e.Message}");
            _ws.Abort();
        }
    }
}
