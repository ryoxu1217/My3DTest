using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class InventorySlot
{
    public TestData itemData;
    [Min(1)] public int quantity = 1;
}

public class PlayerInventory : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxSlots = 20;
    [SerializeField] private List<InventorySlot> items = new List<InventorySlot>();

    public IReadOnlyList<InventorySlot> Items => items;
    public event Action InventoryChanged;

    private GameObject inventoryCanvas;
    private GameObject inventoryPanel;
    private Text inventoryText;

    private void Awake()
    {
        CreateInventoryUI();
        SetInventoryVisible(true);
        RefreshInventoryUI();
    }

    private void OnEnable()
    {
        InventoryChanged += RefreshInventoryUI;
    }

    private void OnDisable()
    {
        InventoryChanged -= RefreshInventoryUI;
    }

    private void OnDestroy()
    {
        if (inventoryCanvas != null)
            Destroy(inventoryCanvas);
    }

    public bool AddItem(TestData itemData, int amount = 1)
    {
        if (itemData == null || amount <= 0) return false;

        InventorySlot existingSlot = items.Find(slot => slot.itemData == itemData);
        if (existingSlot != null)
        {
            existingSlot.quantity += amount;
        }
        else
        {
            if (items.Count >= maxSlots) return false;
            items.Add(new InventorySlot { itemData = itemData, quantity = amount });
        }

        InventoryChanged?.Invoke();
        return true;
    }

    public bool RemoveItem(TestData itemData, int amount = 1)
    {
        if (itemData == null || amount <= 0) return false;

        InventorySlot slot = items.Find(entry => entry.itemData == itemData);
        if (slot == null || slot.quantity < amount) return false;

        slot.quantity -= amount;
        if (slot.quantity == 0)
            items.Remove(slot);

        InventoryChanged?.Invoke();
        return true;
    }

    public int GetCount(TestData itemData)
    {
        InventorySlot slot = items.Find(entry => entry.itemData == itemData);
        return slot != null ? slot.quantity : 0;
    }

    public bool HasItem(TestData itemData, int amount = 1)
    {
        return amount > 0 && GetCount(itemData) >= amount;
    }

    private void CreateInventoryUI()
    {
        // Inventory UI の型を作成
        inventoryCanvas = new GameObject("Inventory Canvas");
        Canvas canvas = inventoryCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = inventoryCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        inventoryCanvas.AddComponent<GraphicRaycaster>();

        inventoryPanel = new GameObject("Inventory Panel");
        inventoryPanel.transform.SetParent(inventoryCanvas.transform, false);
        Image background = inventoryPanel.AddComponent<Image>();
        background.color = new Color(0.04f, 0.06f, 0.08f, 0.88f);
        background.raycastTarget = false;

        RectTransform panelRect = inventoryPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0f);
        panelRect.pivot = new Vector2(1f, 0f);
        panelRect.anchoredPosition = new Vector2(-24f, 24f);
        panelRect.sizeDelta = new Vector2(360f, 620f);

        GameObject textObject = new GameObject("Inventory Text");
        textObject.transform.SetParent(inventoryPanel.transform, false);
        inventoryText = textObject.AddComponent<Text>();
        inventoryText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        inventoryText.fontSize = 22;
        inventoryText.color = Color.white;
        inventoryText.alignment = TextAnchor.UpperLeft;
        inventoryText.horizontalOverflow = HorizontalWrapMode.Wrap;
        inventoryText.verticalOverflow = VerticalWrapMode.Overflow;
        inventoryText.raycastTarget = false;

        RectTransform textRect = inventoryText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(18f, 18f);
        textRect.offsetMax = new Vector2(-18f, -18f);
    }

    private void SetInventoryVisible(bool visible)
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(visible);
    }

    private void RefreshInventoryUI()
    {
        if (inventoryText == null) return;

        // Inventory UI の中身を更新
        StringBuilder text = new StringBuilder();
        text.AppendLine("Inventory");
        text.AppendLine($"Slots: {items.Count}/{maxSlots}");
        text.AppendLine();

        if (items.Count == 0)
        {
            text.Append("No items");
        }
        else
        {
            foreach (InventorySlot slot in items)
            {
                string itemName = slot.itemData != null && !string.IsNullOrWhiteSpace(slot.itemData.Name)
                    ? slot.itemData.Name
                    : slot.itemData != null ? slot.itemData.name : "Unknown item";
                text.AppendLine($"{itemName}  x{slot.quantity}");
            }
        }

        inventoryText.text = text.ToString();
    }
}
