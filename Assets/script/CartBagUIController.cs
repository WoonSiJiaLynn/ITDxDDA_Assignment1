using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
using TMPro;

public class CartBagUIController : MonoBehaviour
{
    [Header("Exit to Login Overlay")]
    [SerializeField] private Button exitButton;
    [SerializeField] private GameObject loginCanvasObject;

    [Header("Cart Panel & Text")]
    [SerializeField] private Button openCartButton;
    [SerializeField] private GameObject cartSummaryPanel;
    [SerializeField] private Button closeCartButton;
    [SerializeField] private TextMeshProUGUI cartSummaryText;

    [Header("Clear All & Checkout")]
    [SerializeField] private Button clearAllButton;
    [SerializeField] private Button checkoutButton;

    [Header("Thank You Popup")]
    [SerializeField] private GameObject thankYouPopup;
    [SerializeField] private TextMeshProUGUI thankYouText;
    [SerializeField] private Button closeThankYouButton;

    private static readonly (string key, string name, double fallbackPrice)[] Catalog =
    {
        ("chocolate", "Chocolate", 18.00),
        ("lipstick", "Lipstick", 36.00),
        ("travel_kit", "Travel kit", 48.00),
        ("flower_pot", "Flower pot", 28.00)
    };

    private FirebaseAuth auth;
    private DatabaseReference dbRef;
    private bool isBusy;

    private void Awake()
    {
        auth = FirebaseAuth.DefaultInstance;
        dbRef = FirebaseDatabase.DefaultInstance.RootReference;
        isBusy = false;

        if (exitButton != null)
        {
            exitButton.onClick.RemoveAllListeners();
            exitButton.onClick.AddListener(OnExitClicked);
        }

        if (openCartButton != null)
        {
            openCartButton.onClick.RemoveAllListeners();
            openCartButton.onClick.AddListener(ToggleCartPanel);
        }

        if (closeCartButton != null)
        {
            closeCartButton.onClick.RemoveAllListeners();
            closeCartButton.onClick.AddListener(CloseCartPanel);
        }

        if (clearAllButton != null)
        {
            clearAllButton.onClick.RemoveAllListeners();
            clearAllButton.onClick.AddListener(OnClearAllClicked);
        }

        if (checkoutButton != null)
        {
            checkoutButton.onClick.RemoveAllListeners();
            checkoutButton.onClick.AddListener(OnCheckoutClicked);
        }

        if (closeThankYouButton != null)
        {
            closeThankYouButton.onClick.RemoveAllListeners();
            closeThankYouButton.onClick.AddListener(CloseThankYouPopup);
        }

        if (cartSummaryPanel != null) cartSummaryPanel.SetActive(false);
        if (thankYouPopup != null) thankYouPopup.SetActive(false);
    }

    public void OnExitClicked()
    {
        isBusy = false;
        CloseCartPanel();

        if (auth != null && auth.CurrentUser != null)
        {
            auth.SignOut();
        }

        if (loginCanvasObject != null)
        {
            loginCanvasObject.SetActive(true);
        }
    }

    public void ToggleCartPanel()
    {
        if (cartSummaryPanel == null) return;
        bool show = !cartSummaryPanel.activeSelf;
        cartSummaryPanel.SetActive(show);
        if (show)
        {
            isBusy = false;
            RefreshCartText();
        }
    }

    public void CloseCartPanel()
    {
        if (cartSummaryPanel != null) cartSummaryPanel.SetActive(false);
    }

    public void CloseThankYouPopup()
    {
        if (thankYouPopup != null) thankYouPopup.SetActive(false);
    }

    public void RefreshCartText()
    {
        if (auth == null || auth.CurrentUser == null)
        {
            if (cartSummaryText != null) cartSummaryText.text = "Not signed in.";
            SetButtonsInteractable(false);
            return;
        }

        string uid = auth.CurrentUser.UserId;
        dbRef.Child("users").Child(uid).GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogWarning("Failed to refresh cart: " + task.Exception);
                SetButtonsInteractable(false);
                return;
            }

            DataSnapshot cartSnap = task.Result.Child("cart");
            StringBuilder sb = new StringBuilder();
            double total = 0.0;
            int totalItems = 0;

            foreach (var item in Catalog)
            {
                ParseItem(cartSnap.Child(item.key), item.fallbackPrice, out int count, out double unitPrice);
                if (count > 0)
                {
                    double lineTotal = count * unitPrice;
                    total += lineTotal;
                    totalItems += count;
                    sb.AppendLine($"{item.name} x{count} — S${lineTotal:0.00}");
                }
            }

            if (totalItems == 0)
            {
                if (cartSummaryText != null) cartSummaryText.text = "Your TANGS cart is empty.";
                SetButtonsInteractable(false);
            }
            else
            {
                sb.AppendLine();
                sb.Append($"Total: S${total:0.00}");
                if (cartSummaryText != null) cartSummaryText.text = sb.ToString();
                SetButtonsInteractable(true);
            }
        });
    }

    public void OnClearAllClicked()
    {
        if (isBusy) return;
        if (auth == null || auth.CurrentUser == null) return;

        isBusy = true;
        SetButtonsInteractable(false);

        string uid = auth.CurrentUser.UserId;
        DatabaseReference userRef = dbRef.Child("users").Child(uid);

        EmptyCartInDatabase(userRef, () =>
        {
            isBusy = false;
            SetEmptyCartUI();
        });
    }

    public void OnCheckoutClicked()
    {
        if (isBusy) return;
        if (auth == null || auth.CurrentUser == null) return;

        isBusy = true;
        SetButtonsInteractable(false);

        string uid = auth.CurrentUser.UserId;
        string email = auth.CurrentUser.Email ?? "";
        DatabaseReference userRef = dbRef.Child("users").Child(uid);

        userRef.GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogWarning("Checkout read failed: " + task.Exception);
                isBusy = false;
                RefreshCartText();
                return;
            }

            DataSnapshot cartSnap = task.Result.Child("cart");
            double totalPaid = 0.0;
            var orderItems = new List<Dictionary<string, object>>();

            foreach (var item in Catalog)
            {
                ParseItem(cartSnap.Child(item.key), item.fallbackPrice, out int count, out double unitPrice);
                if (count > 0)
                {
                    double lineTotal = System.Math.Round(count * unitPrice, 2);
                    totalPaid += lineTotal;
                    orderItems.Add(new Dictionary<string, object>
                    {
                        { "name", item.name },
                        { "count", count },
                        { "unitPrice", unitPrice },
                        { "lineTotal", lineTotal }
                    });
                }
            }

            if (orderItems.Count == 0)
            {
                isBusy = false;
                SetEmptyCartUI();
                return;
            }

            totalPaid = System.Math.Round(totalPaid, 2);
            var orderPayload = new Dictionary<string, object>
            {
                { "email", email },
                { "totalPaid", totalPaid },
                { "createdAt", System.DateTime.UtcNow.ToString("o") },
                { "items", orderItems }
            };

            userRef.Child("orders").Push().SetValueAsync(orderPayload).ContinueWithOnMainThread(orderTask =>
            {
                if (orderTask.IsFaulted || orderTask.IsCanceled)
                {
                    Debug.LogWarning("Order save failed: " + orderTask.Exception);
                    isBusy = false;
                    RefreshCartText();
                    return;
                }

                EmptyCartInDatabase(userRef, () =>
                {
                    isBusy = false;
                    SetEmptyCartUI();
                    CloseCartPanel();

                    if (thankYouText != null)
                    {
                        thankYouText.text = $"Thank you for shopping at TANGS!\nTotal Paid: S${totalPaid:0.00}";
                    }
                    if (thankYouPopup != null)
                    {
                        thankYouPopup.SetActive(true);
                    }
                });
            });
        });
    }

    private void EmptyCartInDatabase(DatabaseReference userRef, System.Action onComplete)
    {
        userRef.Child("totalCartAmount").SetValueAsync(0.0).ContinueWithOnMainThread(_ =>
        {
            userRef.Child("cart").RemoveValueAsync().ContinueWithOnMainThread(__ =>
            {
                onComplete?.Invoke();
            });
        });
    }

    private void SetEmptyCartUI()
    {
        if (cartSummaryText != null)
        {
            cartSummaryText.text = "Your TANGS cart is empty.";
        }
        SetButtonsInteractable(false);
    }

    private void SetButtonsInteractable(bool state)
    {
        if (clearAllButton != null) clearAllButton.interactable = state;
        if (checkoutButton != null) checkoutButton.interactable = state;
    }

    private static void ParseItem(DataSnapshot itemSnap, double fallbackPrice, out int count, out double unitPrice)
    {
        count = 0;
        unitPrice = fallbackPrice;
        if (!itemSnap.Exists || itemSnap.Value == null) return;

        if (itemSnap.Child("count").Exists && itemSnap.Child("count").Value != null)
            int.TryParse(itemSnap.Child("count").Value.ToString(), out count);
        else if (int.TryParse(itemSnap.Value.ToString(), out int flatCount))
            count = flatCount;

        if (itemSnap.Child("unitPrice").Exists && itemSnap.Child("unitPrice").Value != null &&
            double.TryParse(itemSnap.Child("unitPrice").Value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedPrice) &&
            parsedPrice > 0)
        {
            unitPrice = parsedPrice;
        }
    }
}