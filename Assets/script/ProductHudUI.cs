using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ProductHudUI : MonoBehaviour
{
    public static ProductHudUI Instance;

    [Header("UI Elements")]
    public GameObject productCardPanel;
    public TextMeshProUGUI detailsText;
    public Button addToCartButton;

    private ProductSpinner activeProduct;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        if (addToCartButton != null)
        {
            addToCartButton.onClick.AddListener(OnAddToCartClicked);
        }

        if (productCardPanel != null)
        {
            productCardPanel.SetActive(false);
        }
    }

    public void ShowProduct(ProductSpinner product)
    {
        activeProduct = product;

        if (productCardPanel != null)
        {
            productCardPanel.SetActive(true);
        }

        if (detailsText != null)
        {
            detailsText.text = $"<b>{product.productName}</b>\n{product.productDescription}";
        }
    }

    private void OnAddToCartClicked()
    {
        if (activeProduct == null || GameManager.Instance == null) return;

        GameManager.Instance.CollectPartAndAddToCart(
            activeProduct.productName,
            activeProduct.snowmanPartNumber
        );

        if (productCardPanel != null)
        {
            productCardPanel.SetActive(false);
        }
    }
}