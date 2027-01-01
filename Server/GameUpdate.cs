namespace BagarIo;

class GameUpdate
{
    public required List<GameObject> Players { get; init; }
    public required List<GameObject> AddedObjects { get; init; }
    public required List<int> RemovedObjectIds { get; init; }
}
