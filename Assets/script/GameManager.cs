using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("HUD UI")]
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI statusText;

    [Header("Connected Scripts")]
    [SerializeField] private ProductCardController productCardController;
    [SerializeField] private MyDatabase myDatabase;

    private int partsCollected = 0;
    private const int totalParts = 4;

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
    }

    private void Start()
    {
        if (productCardController != null)
        {
            productCardController.OnProductAddedToCart += HandleProductAdded;
        }

        UpdateProgressUI();
    }

    private void OnDestroy()
    {
        if (productCardController != null)
        {
            productCardController.OnProductAddedToCart -= HandleProductAdded;
        }
    }

    // Automatically triggered whenever the player clicks "Add to Cart" on ProductCardPanel.
    // PARTNER TODO: Add snowman-part pop-up, "Thank you" fade-in animation, and voucher unlock check here.
    private void HandleProductAdded(string itemName)
    {
        if (partsCollected < totalParts)
        {
            partsCollected++;
        }

        UpdateProgressUI();

        if (statusText != null)
        {
            statusText.text = $"{itemName} added to cart! Snowman Part {partsCollected}/{totalParts} collected.";
        }

        if (partsCollected >= totalParts)
        {
            // PARTNER TODO: Show voucher unlocked pop-up & end-of-experience prompt
            Debug.Log("All 4 snowman parts collected! Voucher unlocked.");
        }
    }

    private void UpdateProgressUI()
    {
        if (progressText != null)
        {
            progressText.text = $"Snowman Parts: {partsCollected} / {totalParts}";
        }
    }
}