using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ProductCardController : MonoBehaviour
{
    [Serializable]
    public struct ProductEntry
    {
        public string zoneName;        // e.g. Chocolate_Zone, Flower_Zone, Lipstick_Zone, Travelkit_Zone
        public string displayName;     // TANGS product title
        [TextArea] public string description; // TANGS description & selling points
    }

    [Header("Panel & UI")]
    [SerializeField] private GameObject productCardPanel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private Button addToCartButton;
    [SerializeField] private Button closeButton; // Your "X" button

    [Header("HUD Coordination")]
    [SerializeField] private ImageTracker imageTracker;
    [SerializeField] private GameObject detailsButtonObject;

    [Header("TANGS Products")]
    [SerializeField] private List<ProductEntry> products = new List<ProductEntry>();

    public event Action<string> OnProductAddedToCart;

    public bool IsCardOpen => productCardPanel != null && productCardPanel.activeSelf;

    private string currentProductName;
    private readonly Dictionary<string, ProductEntry> productLookup = new Dictionary<string, ProductEntry>();

    private void Awake()
    {
        productLookup.Clear();
        foreach (ProductEntry entry in products)
        {
            if (!string.IsNullOrEmpty(entry.zoneName) && !productLookup.ContainsKey(entry.zoneName))
            {
                productLookup.Add(entry.zoneName, entry);
            }
        }

        if (addToCartButton != null)
        {
            addToCartButton.onClick.RemoveAllListeners();
            addToCartButton.onClick.AddListener(AddCurrentProductToCart);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(CloseCard);
        }

        // Start hidden so it does not sit permanently over the AR view
        if (productCardPanel != null)
        {
            productCardPanel.SetActive(false);
        }
    }

    public void SetActiveProduct(string zoneName)
    {
        if (string.IsNullOrEmpty(zoneName)) return;

        if (productLookup.TryGetValue(zoneName, out ProductEntry entry))
        {
            currentProductName = entry.displayName;
            if (titleText != null) titleText.text = entry.displayName;
            if (descriptionText != null) descriptionText.text = entry.description;
        }
        else
        {
            currentProductName = zoneName;
            if (titleText != null) titleText.text = zoneName;
        }
    }

    // Call this once from your Details button's OnClick()
    public void OpenCard()
    {
        if (productCardPanel != null)
        {
            productCardPanel.SetActive(true);
        }

        if (detailsButtonObject != null)
        {
            detailsButtonObject.SetActive(false);
        }
    }

    // Call this from your "X" button (also wired automatically in Awake if assigned)
    public void CloseCard()
    {
        if (productCardPanel != null)
        {
            productCardPanel.SetActive(false);
        }

        if (imageTracker != null)
        {
            imageTracker.SetDetailsButtonVisible(true);
        }
        else if (detailsButtonObject != null)
        {
            detailsButtonObject.SetActive(true);
        }
    }

    public void AddCurrentProductToCart()
    {
        if (string.IsNullOrEmpty(currentProductName)) return;

        OnProductAddedToCart?.Invoke(currentProductName);
        CloseCard();
    }
}