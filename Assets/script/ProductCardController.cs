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
        public string zoneName;              // e.g. Chocolate_Zone, Flower_Zone, Lipstick_Zone, Travelkit_Zone
        public string displayName;           // TANGS product title
        [TextArea] public string description;
        public double unitPrice;             // Price per item (e.g. 12.50)
    }

    [Header("Panel & UI")]
    [SerializeField] private GameObject productCardPanel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI priceText;
    [SerializeField] private Button minusButton;
    [SerializeField] private Button plusButton;
    [SerializeField] private TextMeshProUGUI quantityText;
    [SerializeField] private Button addToCartButton;
    [SerializeField] private Button closeButton;

    [Header("HUD Coordination")]
    [SerializeField] private ImageTracker imageTracker;
    [SerializeField] private GameObject detailsButtonObject;

    [Header("TANGS Products")]
    [SerializeField] private List<ProductEntry> products = new List<ProductEntry>();

    // Passes (productName, quantityToAdd, unitPrice)
    public event Action<string, int, double> OnProductAddedToCart;

    public bool IsCardOpen => productCardPanel != null && productCardPanel.activeSelf;

    private string currentZoneName;
    private string currentProductName;
    private double currentUnitPrice;
    private int selectedQuantity;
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

        if (minusButton != null)
        {
            minusButton.onClick.RemoveAllListeners();
            minusButton.onClick.AddListener(DecreaseQuantity);
        }

        if (plusButton != null)
        {
            plusButton.onClick.RemoveAllListeners();
            plusButton.onClick.AddListener(IncreaseQuantity);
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

        ResetQuantity();

        if (productCardPanel != null)
        {
            productCardPanel.SetActive(false);
        }
    }

    public void SetActiveProduct(string zoneName)
    {
        if (string.IsNullOrEmpty(zoneName)) return;

        // Avoid resetting selectedQuantity when ARFoundation fires routine updates for the same poster
        if (zoneName == currentZoneName && !string.IsNullOrEmpty(currentProductName))
        {
            return;
        }

        currentZoneName = zoneName;

        if (productLookup.TryGetValue(zoneName, out ProductEntry entry))
        {
            currentProductName = entry.displayName;
            currentUnitPrice = entry.unitPrice;

            if (titleText != null) titleText.text = entry.displayName;
            if (descriptionText != null) descriptionText.text = entry.description;
            if (priceText != null) priceText.text = $"${entry.unitPrice:0.00}";
        }
        else
        {
            currentProductName = zoneName;
            currentUnitPrice = 0.0;

            if (titleText != null) titleText.text = zoneName;
            if (priceText != null) priceText.text = "$0.00";
        }

        ResetQuantity();
    }

    public void IncreaseQuantity()
    {
        selectedQuantity++;
        RefreshQuantityUI();
    }

    public void DecreaseQuantity()
    {
        if (selectedQuantity > 0)
        {
            selectedQuantity--;
            RefreshQuantityUI();
        }
    }

    private void ResetQuantity()
    {
        selectedQuantity = 0;
        RefreshQuantityUI();
    }

    private void RefreshQuantityUI()
    {
        if (quantityText != null)
        {
            quantityText.text = selectedQuantity.ToString();
        }

        if (addToCartButton != null)
        {
            addToCartButton.interactable = selectedQuantity > 0;
        }
    }

    public void OpenCard()
    {
        ResetQuantity();

        if (productCardPanel != null)
        {
            productCardPanel.SetActive(true);
        }

        if (detailsButtonObject != null)
        {
            detailsButtonObject.SetActive(false);
        }
    }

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
        if (string.IsNullOrEmpty(currentProductName) || selectedQuantity <= 0) return;

        OnProductAddedToCart?.Invoke(currentProductName, selectedQuantity, currentUnitPrice);
        CloseCard();
    }
}