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

    public bool Contains(float x, float y)
    {
        float dx = x - X;
        float dy = y - Y;
        return dx * dx + dy * dy <= Radius * Radius;
    }

    public bool CanEat(Player other, float sizeRatio) =>
        Radius >= other.Radius * sizeRatio && Contains(other.X, other.Y);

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
