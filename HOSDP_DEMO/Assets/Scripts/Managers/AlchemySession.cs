using UnityEngine;

public sealed class AlchemySession : MonoBehaviour
{
    [SerializeField] private AlchemyDemoConfig config;

    public InventoryState Inventory { get; private set; }
    internal AlchemyDemoConfig Config => config;

    internal void Initialize() => Inventory = new InventoryState(config);
}
