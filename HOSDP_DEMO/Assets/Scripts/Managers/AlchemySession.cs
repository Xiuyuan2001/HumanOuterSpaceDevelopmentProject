using UnityEngine;

public sealed class AlchemySession : MonoBehaviour
{
    [SerializeField] private AlchemyDemoConfig config;

    public InventoryState Inventory { get; private set; }
    internal AlchemyDemoConfig Config => config;
    internal AlchemyPresentation Presentation { get; private set; }

    internal void Initialize()
    {
        Inventory = new InventoryState(config);
        Presentation = new AlchemyPresentation(config, new AlchemyKnowledge());
    }
}
