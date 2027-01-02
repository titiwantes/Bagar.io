namespace BagarIo.Models;

using System.Numerics;
using Raylib_cs;

class Player
{
    private const float SmoothingSpeed = 20f;
    private const float MaxSmoothedDistance = 200f;

    public int Id { get; set; }
    public Vector2 Position { get; private set; }
    private float radius;
    private Raylib_cs.Color color;
    private bool hasState;

    public void Display() => Raylib.DrawCircleV(Position, radius, color);

    public void Update(GameObject state, float deltaTime)
    {
        Vector2 target = new(state.PosX, state.PosY);
        bool smooth = hasState && Vector2.Distance(Position, target) < MaxSmoothedDistance;
        float amount = smooth ? 1f - MathF.Exp(-SmoothingSpeed * deltaTime) : 1f;
        Position = Vector2.Lerp(Position, target, amount);
        radius = state.Radius;
        color = new((byte)state.R, (byte)state.G, (byte)state.B, (byte)state.A);
        hasState = true;
    }
}
