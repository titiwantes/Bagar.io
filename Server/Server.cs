using System.Diagnostics;
using System.Text.Json;
using Fleck;

namespace BagarIo
{
    class Server
    {
        private const int TicksPerSecond = 30;
        private const float MaxDeltaTime = 0.1f;

        private readonly WebSocketServer _webSocketServer;
        private readonly GameManager _gameManager;
        private readonly CancellationTokenSource _stop = new();
        private Task _gameLoop = Task.CompletedTask;

        public Server(string url)
        {
            _webSocketServer = new WebSocketServer(url);
            _gameManager = new GameManager();
        }

        public void Start()
        {
            _webSocketServer.Start(socket =>
            {
                socket.OnOpen = () =>
                {
                    Console.WriteLine(
                        $"New client connected: {socket.ConnectionInfo.ClientIpAddress}"
                    );
                    _gameManager.AddNewClient(socket);
                };

                socket.OnClose = () =>
                {
                    Console.WriteLine("Client disconnected.");
                    _gameManager.RemoveClient(socket);
                };

                socket.OnMessage = message =>
                {
                    try
                    {
                        var input = JsonSerializer.Deserialize<PlayerInput>(message);
                        if (input != null)
                            _gameManager.SetInput(socket, input);
                    }
                    catch (JsonException)
                    {
                        Console.WriteLine("Failed to deserialize JSON.");
                    }
                };
            });

            _gameLoop = Task.Run(RunGameLoop);

            Console.WriteLine($"WebSocket server started at {_webSocketServer.Location}");
        }

        public void Stop()
        {
            _stop.Cancel();
            _gameLoop.Wait();
            _webSocketServer.Dispose();
        }

        private async Task RunGameLoop()
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1.0 / TicksPerSecond));
            var clock = Stopwatch.StartNew();

            try
            {
                while (await timer.WaitForNextTickAsync(_stop.Token))
                {
                    float deltaTime = Math.Min((float)clock.Elapsed.TotalSeconds, MaxDeltaTime);
                    clock.Restart();

                    try
                    {
                        _gameManager.Tick(deltaTime);
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine($"Error in game loop: {e}");
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
