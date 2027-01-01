namespace BagarIo.Models;

class MapState
{
    public List<GameObject> Players { get; private set; } = [];
    public Dictionary<int, GameObject> Objects { get; } = [];

    public void Apply(GameUpdate update)
    {
        Players = update.Players;
        foreach (int id in update.RemovedObjectIds)
            Objects.Remove(id);
        foreach (var obj in update.AddedObjects)
        {
            if (obj.Id is int id)
                Objects[id] = obj;
        }
    }
}
