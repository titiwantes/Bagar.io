namespace BagarIo;

class Player
{
    public required int Id { get; init; }
    public float X { get; set; }
    public float Y { get; set; }
    public float DirX { get; set; }
    public float DirY { get; set; }
    public float Radius { get; set; }
    public int R { get; init; }
    public int G { get; init; }
    public int B { get; init; }

    public HashSet<int> KnownObjectIds { get; } = new();
    public Task LastSend { get; set; } = Task.CompletedTask;

    public bool Contains(GameObject obj)
    {
        float dx = obj.PosX - X;
        float dy = obj.PosY - Y;
        return dx * dx + dy * dy <= Radius * Radius;
    }

    public bool Sees(GameObject obj, float viewWidth, float viewHeight) =>
        Math.Abs(obj.PosX - X) <= viewWidth / 2 + obj.Radius
        && Math.Abs(obj.PosY - Y) <= viewHeight / 2 + obj.Radius;

    public GameObject ToGameObject() =>
        new()
        {
            Id = Id,
            PosX = (int)X,
            PosY = (int)Y,
            Radius = Radius,
            R = R,
            G = G,
            B = B,
            A = 255,
            Type = GameObjectType.Player,
        };
}
