using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryItemPickup : MonoBehaviour
{
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private TestData itemData;
    [SerializeField, Min(1)] private int amount = 1;
    [SerializeField, Min(0.1f)] private float interactDistance = 2.5f;

    private bool collected;

    private void Awake()
    {
        if (inventory == null)
            inventory = FindObjectOfType<PlayerInventory>();
    }

    private void Update()
    {
        if (collected) return;

        bool inRange = inventory != null && itemData != null &&
            Vector3.Distance(inventory.transform.position, transform.position) <= interactDistance;

        if (inRange)
            GuideText.Show(this, $"Eキーで「{GetItemName()}」を拾う{GetAmountText()}");
        else
            GuideText.Hide(this);

        if (inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Interact();
    }

    public void Interact()
    {
        if (collected || inventory == null || itemData == null) return;
        if (!inventory.AddItem(itemData, amount)) return;

        collected = true;
        GuideText.Hide(this);
        Destroy(gameObject);
    }

    private string GetItemName()
    {
        return string.IsNullOrWhiteSpace(itemData.Name) ? itemData.name : itemData.Name;
    }

    private string GetAmountText()
    {
        return amount > 1 ? $" ×{amount}" : string.Empty;
    }

    private void OnDisable()
    {
        GuideText.Hide(this);
    }

    private void OnDestroy()
    {
        GuideText.Hide(this);
    }
}
