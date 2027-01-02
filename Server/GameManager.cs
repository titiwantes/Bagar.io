using System.Text.Json;
using Fleck;

namespace BagarIo;

class GameManager
{
    private const int GameObjectNumber = 2000;
    private const int MapHeight = 4000;
    private const int MapWidth = 4000;
    private const float ViewMargin = 200f;
    private const float ViewWidth = 1280f + ViewMargin;
    private const float ViewHeight = 720f + ViewMargin;
    private const float PlayerSpeed = 600f;
    private const float InitialRadius = 20f;
    private const float EatSizeRatio = 1.1f;
    private const int MaxSpawnAttempts = 20;

    private readonly object _lock = new();
    private readonly Dictionary<IWebSocketConnection, Player> _players = new();
    private readonly List<GameObject> _gameObjects = new();
    private readonly Random _rand = new();
    private int _nextPlayerId = 1;

    public GameManager()
    {
        for (int i = 0; i < GameObjectNumber; i++)
        {
            _gameObjects.Add(
                new GameObject
                {
                    Id = i,
                    R = _rand.Next(256),
                    G = _rand.Next(256),
                    B = _rand.Next(256),
                    A = _rand.Next(256),
                    PosX = _rand.Next(MapWidth),
                    PosY = _rand.Next(MapHeight),
                    Radius = 10,
                    Type = GameObjectType.Default,
                }
            );
        }
    }

    public void AddNewClient(IWebSocketConnection socket)
    {
        lock (_lock)
        {
            if (_players.ContainsKey(socket))
                return;

            Player player = new()
            {
                Id = _nextPlayerId++,
                R = _rand.Next(256),
                G = _rand.Next(256),
                B = _rand.Next(256),
            };
            Spawn(player);
            _players[socket] = player;

            Send(
                socket,
                player,
                JsonSerializer.Serialize(new ConnectResponse(player.Id, MapWidth, MapHeight))
            );
        }
    }

    public void RemoveClient(IWebSocketConnection socket)
    {
        lock (_lock)
            _players.Remove(socket);
    }

    public void SetInput(IWebSocketConnection socket, PlayerInput input)
    {
        lock (_lock)
        {
            if (!_players.TryGetValue(socket, out var player))
                return;
            player.DirX = Math.Clamp(input.DirX, -1f, 1f);
            player.DirY = Math.Clamp(input.DirY, -1f, 1f);
        }
    }

    public void Tick(float deltaTime)
    {
        List<(IWebSocketConnection Socket, Player Player, GameUpdate Update)> updates = new();

        lock (_lock)
        {
            if (_players.Count == 0)
                return;

            MovePlayers(deltaTime);
            EatGameObjects();
            EatPlayers();

            var players = _players.Values.Select(p => p.ToGameObject()).ToList();
            foreach (var (socket, player) in _players)
            {
                if (player.LastSend.IsCompleted)
                    updates.Add((socket, player, CreateUpdate(player, players)));
            }
        }

        foreach (var (socket, player, update) in updates)
            Send(socket, player, JsonSerializer.Serialize(update));
    }

    private GameUpdate CreateUpdate(Player player, List<GameObject> players)
    {
        List<GameObject> added = new();
        HashSet<int> removed = new(player.KnownObjectIds);

        foreach (var obj in _gameObjects)
        {
            if (obj.Id is not int id || !player.Sees(obj, ViewWidth, ViewHeight))
                continue;
            removed.Remove(id);
            if (player.KnownObjectIds.Add(id))
                added.Add(obj);
        }
        player.KnownObjectIds.ExceptWith(removed);

        return new GameUpdate
        {
            Players = players.Where(p => player.Sees(p, ViewWidth, ViewHeight)).ToList(),
            AddedObjects = added,
            RemovedObjectIds = removed.ToList(),
        };
    }

    private void MovePlayers(float deltaTime)
    {
        foreach (var player in _players.Values)
        {
            player.X = Math.Clamp(player.X + player.DirX * PlayerSpeed * deltaTime, 0, MapWidth);
            player.Y = Math.Clamp(player.Y + player.DirY * PlayerSpeed * deltaTime, 0, MapHeight);
        }
    }

    private void EatGameObjects()
    {
        _gameObjects.RemoveAll(obj =>
        {
            foreach (var player in _players.Values)
            {
                if (player.Contains(obj.PosX, obj.PosY))
                {
                    player.Radius += obj.Radius / 10;
                    return true;
                }
            }
            return false;
        });
    }

    private void EatPlayers()
    {
        var players = _players.Values.OrderByDescending(p => p.Radius).ToList();
        HashSet<Player> eaten = new();

        foreach (var eater in players)
        {
            if (eaten.Contains(eater))
                continue;
            foreach (var target in players)
            {
                if (target == eater || eaten.Contains(target))
                    continue;
                if (!eater.CanEat(target, EatSizeRatio))
                    continue;
                eater.Radius = MathF.Sqrt(
                    eater.Radius * eater.Radius + target.Radius * target.Radius
                );
                eaten.Add(target);
            }
        }

        foreach (var player in eaten)
            Spawn(player);
    }

    private void Spawn(Player player)
    {
        player.Radius = InitialRadius;
        for (int i = 0; i < MaxSpawnAttempts; i++)
        {
            player.X = _rand.Next(MapWidth);
            player.Y = _rand.Next(MapHeight);
            if (!_players.Values.Any(p => p != player && p.Contains(player.X, player.Y)))
                return;
        }
    }

    private static void Send(IWebSocketConnection socket, Player player, string message)
    {
        try
        {
            player.LastSend = socket.Send(message);
        }
        catch (Exception e)
        {
            Console.WriteLine($"Failed to send to player {player.Id}: {e.Message}");
        }
    }
}
