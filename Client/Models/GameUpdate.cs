namespace BagarIo.Models;

class GameUpdate
{
    public List<GameObject> Players { get; set; } = [];
    public List<GameObject> AddedObjects { get; set; } = [];
    public List<int> RemovedObjectIds { get; set; } = [];
}
