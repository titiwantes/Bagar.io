using System.Numerics;
using System.Text.Json;
using BagarIo.Models;
using Raylib_cs;

class GameManager
{
    static readonly int ScreenWidth = 1280;
    static readonly int ScreenHeight = 720;
    static int MapWidth;
    static int MapHeight;
    static readonly int GridSize = 50;
    static Player User = new();
    static Camera2D camera = new()
    {
        Target = new Vector2(0, 0),
        Offset = new Vector2(ScreenWidth / 2, ScreenHeight / 2),
        Rotation = 0.0f,
        Zoom = 1.0f,
    };
    static readonly BagarIo.WebSocketClient Client = new(new Uri("ws://localhost:8181"));
    static readonly MapState Map = new();
    static volatile PlayerInput Input = new();

    static PlayerInput GetPlayerInput()
    {
        Vector2 mousePosition = Raylib.GetMousePosition();
        return new PlayerInput
        {
            DirX = Math.Clamp((mousePosition.X - ScreenWidth / 2) / (ScreenWidth / 2), -1f, 1f),
            DirY = Math.Clamp((mousePosition.Y - ScreenHeight / 2) / (ScreenHeight / 2), -1f, 1f),
        };
    }

    static void UpdateUser()
    {
        lock (Map)
        {
            var state = Map.Players.Find(obj => obj.Id == User.Id);
            if (state != null)
                User.Update(state, Raylib.GetFrameTime());
        }
        camera.Target = User.Position;
    }

    static void DisplayMap()
    {
        Raylib.ClearBackground(Raylib_cs.Color.White);
        int minX = -ScreenWidth / 2,
            maxX = MapWidth + ScreenWidth / 2;
        int minY = -ScreenHeight / 2,
            maxY = MapHeight + ScreenHeight / 2;

        for (int x = minX; x <= maxX; x += GridSize)
            Raylib.DrawLine(x, minY, x, maxY, Raylib_cs.Color.LightGray);
        for (int y = minY; y <= maxY; y += GridSize)
            Raylib.DrawLine(minX, y, maxX, y, Raylib_cs.Color.LightGray);
    }

    static void DisplayMapData()
    {
        lock (Map)
        {
            foreach (var obj in Map.Objects.Values)
                DisplayObject(obj);
            foreach (var player in Map.Players.OrderBy(p => p.Radius))
            {
                if (player.Id == User.Id)
                    User.Display();
                else
                    DisplayObject(player);
            }
        }
    }

    static void DisplayObject(GameObject obj)
    {
        Raylib_cs.Color c = new((byte)obj.R, (byte)obj.G, (byte)obj.B, (byte)obj.A);
        Raylib.DrawCircle(obj.PosX, obj.PosY, obj.Radius, c);
    }

    static void DisplayDisconnected()
    {
        const string text = "Connection to the server lost";
        const int fontSize = 40;
        int x = (ScreenWidth - Raylib.MeasureText(text, fontSize)) / 2;
        int y = (ScreenHeight - fontSize) / 2;
        Raylib.DrawRectangle(0, y - fontSize, ScreenWidth, fontSize * 3, new Raylib_cs.Color((byte)0, (byte)0, (byte)0, (byte)200));
        Raylib.DrawText(text, x, y, fontSize, Raylib_cs.Color.White);
    }

    public static void Run()
    {
        ConnectResponse? response = Client.ConnectServer().GetAwaiter().GetResult();
        if (response == null)
            Environment.Exit(1);
        User.Id = response.Id;
        MapHeight = response.MapHeight;
        MapWidth = response.MapWidth;

        Raylib.InitWindow(ScreenWidth, ScreenHeight, "Bagar.io");
        Raylib.SetTargetFPS(60);

        using var stop = new CancellationTokenSource();
        Task receiving = Task.Run(() => Client.GetMapData(Map));
        Task sending = Task.Run(() => Client.SendPlayerInputs(() => Input, stop.Token));

        while (!Raylib.WindowShouldClose())
        {
            Input = GetPlayerInput();
            UpdateUser();
            Raylib.BeginDrawing();
            Raylib.BeginMode2D(camera);
            DisplayMap();
            DisplayMapData();
            Raylib.EndMode2D();
            if (!Client.IsConnected)
                DisplayDisconnected();
            Raylib.EndDrawing();
        }

        Raylib.CloseWindow();
        stop.Cancel();
        sending.Wait(TimeSpan.FromSeconds(1));
        Client.DisconnectServer().GetAwaiter().GetResult();
        receiving.Wait(TimeSpan.FromSeconds(1));
    }
}
