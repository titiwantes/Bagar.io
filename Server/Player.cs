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

    public Task LastSend { get; set; } = Task.CompletedTask;

    public bool Contains(GameObject obj)
    {
        float dx = obj.PosX - X;
        float dy = obj.PosY - Y;
        return dx * dx + dy * dy <= Radius * Radius;
    }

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
