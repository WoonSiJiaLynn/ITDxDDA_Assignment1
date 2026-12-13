using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
using TMPro;

public class MyDatabase : MonoBehaviour
{
    private DatabaseReference databaseReference;
    private FirebaseAuth auth;

    [Header("AR Product Card")]
    [SerializeField] private ProductCardController productCardController;

    [Header("Cart Summary UI (Optional)")]
    [SerializeField] private Button showCartButton;
    [SerializeField] private Button closeCartButton;
    [SerializeField] private GameObject cartSummaryPanel;
    [SerializeField] private TextMeshProUGUI cartSummaryText;

    private static readonly (string label, string key)[] TrackedItems =
    {
        ("Chocolate", "chocolate"),
        ("Lipstick", "lipstick"),
        ("Travel kit", "travel_kit"),
        ("Flower pot", "flower_pot")
    };

    private string ActiveUserId => auth != null && auth.CurrentUser != null ? auth.CurrentUser.UserId : null;
    private string ActiveUserEmail => auth != null && auth.CurrentUser != null ? auth.CurrentUser.Email : null;

    private void Start()
    {
        auth = FirebaseAuth.DefaultInstance;
        databaseReference = FirebaseDatabase.DefaultInstance.RootReference;

        if (productCardController != null)
        {
            productCardController.OnProductAddedToCart += AddItemToCart;
        }

        if (showCartButton != null)
        {
            showCartButton.onClick.RemoveAllListeners();
            showCartButton.onClick.AddListener(ToggleCartSummary);
        }

        if (closeCartButton != null)
        {
            closeCartButton.onClick.RemoveAllListeners();
            closeCartButton.onClick.AddListener(CloseCartSummary);
        }

        if (cartSummaryPanel != null)
        {
            cartSummaryPanel.SetActive(false);
        }

        if (!string.IsNullOrEmpty(ActiveUserId))
        {
            InitializeUserRecordIfMissing(ActiveUserId, ActiveUserEmail);
        }
    }

    private void OnDestroy()
    {
        if (productCardController != null)
        {
            productCardController.OnProductAddedToCart -= AddItemToCart;
        }
    }

    private void InitializeUserRecordIfMissing(string uid, string email)
    {
        DatabaseReference userRef = databaseReference.Child("users").Child(uid);

        userRef.GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError("[MyDatabase] Failed to initialize user record: " + task.Exception);
                return;
            }

            DataSnapshot snap = task.Result;
            Dictionary<string, object> updates = new Dictionary<string, object>();

            if (!string.IsNullOrEmpty(email))
            {
                updates["email"] = email;
            }

            if (!snap.Child("totalCartAmount").Exists)
            {
                updates["totalCartAmount"] = 0.0;
            }

            foreach (var item in TrackedItems)
            {
                if (!snap.Child("cart").Child(item.key).Child("count").Exists)
                {
                    updates[$"cart/{item.key}/name"] = item.label;
                    updates[$"cart/{item.key}/count"] = 0;
                    updates[$"cart/{item.key}/unitPrice"] = 0.0;
                }
            }

            if (updates.Count > 0)
            {
                userRef.UpdateChildrenAsync(updates);
            }
        });
    }

    public void AddItemToCart(string itemName, int quantityToAdd, double unitPrice)
    {
        if (quantityToAdd <= 0) return;

        string uid = ActiveUserId;
        if (string.IsNullOrEmpty(uid))
        {
            Debug.LogWarning("[MyDatabase] Cannot add to cart: no signed-in user.");
            return;
        }

        string matchedLabel = MatchTrackedLabel(itemName);
        if (string.IsNullOrEmpty(matchedLabel))
        {
            Debug.LogWarning($"[MyDatabase] Unrecognized item name '{itemName}'.");
            return;
        }

        string itemKey = ToFieldKey(matchedLabel);
        DatabaseReference userRef = databaseReference.Child("users").Child(uid);

        userRef.GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError("[MyDatabase] Failed reading user cart: " + task.Exception);
                return;
            }

            DataSnapshot userSnap = task.Result;
            DataSnapshot cartSnap = userSnap.Child("cart");

            int existingCount = 0;
            DataSnapshot currentItemSnap = cartSnap.Child(itemKey);
            if (currentItemSnap.Child("count").Exists && currentItemSnap.Child("count").Value != null)
            {
                int.TryParse(currentItemSnap.Child("count").Value.ToString(), out existingCount);
            }

            int updatedCount = existingCount + quantityToAdd;
            double effectiveUnitPrice = unitPrice;
            if (effectiveUnitPrice <= 0.0 && currentItemSnap.Child("unitPrice").Exists && currentItemSnap.Child("unitPrice").Value != null)
            {
                double.TryParse(currentItemSnap.Child("unitPrice").Value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out effectiveUnitPrice);
            }

            // Recalculate total cart balance across all tracked items
            double newTotalBalance = 0.0;
            foreach (var item in TrackedItems)
            {
                int countForItem = 0;
                double priceForItem = 0.0;

                DataSnapshot snapItem = cartSnap.Child(item.key);
                if (snapItem.Child("count").Exists && snapItem.Child("count").Value != null)
                {
                    int.TryParse(snapItem.Child("count").Value.ToString(), out countForItem);
                }

                if (snapItem.Child("unitPrice").Exists && snapItem.Child("unitPrice").Value != null)
                {
                    double.TryParse(snapItem.Child("unitPrice").Value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out priceForItem);
                }

                if (item.key == itemKey)
                {
                    countForItem = updatedCount;
                    priceForItem = effectiveUnitPrice;
                }

                newTotalBalance += countForItem * priceForItem;
            }

            newTotalBalance = Math.Round(newTotalBalance, 2);

            Dictionary<string, object> updates = new Dictionary<string, object>
            {
                { "email", ActiveUserEmail ?? "" },
                { $"cart/{itemKey}/name", matchedLabel },
                { $"cart/{itemKey}/count", updatedCount },
                { $"cart/{itemKey}/unitPrice", effectiveUnitPrice },
                { "totalCartAmount", newTotalBalance },
                { "lastAddedItem", matchedLabel }
            };

            userRef.UpdateChildrenAsync(updates).ContinueWithOnMainThread(writeTask =>
            {
                if (writeTask.IsFaulted || writeTask.IsCanceled)
                {
                    Debug.LogError("[MyDatabase] Failed updating cart: " + writeTask.Exception);
                    return;
                }

                Debug.Log($"[Firebase Cart] {matchedLabel} +{quantityToAdd} -> Total Qty: {updatedCount} | Cart Balance: ${newTotalBalance:0.00}");

                if (cartSummaryPanel != null && cartSummaryPanel.activeSelf)
                {
                    RefreshCartSummaryUI();
                }
            });
        });
    }

    public void ToggleCartSummary()
    {
        if (cartSummaryPanel == null) return;

        bool nextState = !cartSummaryPanel.activeSelf;
        cartSummaryPanel.SetActive(nextState);

        if (nextState)
        {
            RefreshCartSummaryUI();
        }
    }

    public void CloseCartSummary()
    {
        if (cartSummaryPanel != null)
        {
            cartSummaryPanel.SetActive(false);
        }
    }

    public void RefreshCartSummaryUI()
    {
        if (cartSummaryText == null) return;

        string uid = ActiveUserId;
        if (string.IsNullOrEmpty(uid))
        {
            cartSummaryText.text = "Please sign in to view your cart.";
            return;
        }

        databaseReference.Child("users").Child(uid).GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                cartSummaryText.text = "Unable to load cart right now.";
                return;
            }

            DataSnapshot userSnap = task.Result;
            DataSnapshot cartSnap = userSnap.Child("cart");

            double totalBalance = 0.0;
            if (userSnap.Child("totalCartAmount").Exists && userSnap.Child("totalCartAmount").Value != null)
            {
                double.TryParse(userSnap.Child("totalCartAmount").Value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out totalBalance);
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<b>Your TANGS Cart</b>\n");

            bool hasAnyItem = false;
            foreach (var item in TrackedItems)
            {
                DataSnapshot itemSnap = cartSnap.Child(item.key);
                int count = 0;
                double unitPrice = 0.0;

                if (itemSnap.Child("count").Exists && itemSnap.Child("count").Value != null)
                {
                    int.TryParse(itemSnap.Child("count").Value.ToString(), out count);
                }

                if (itemSnap.Child("unitPrice").Exists && itemSnap.Child("unitPrice").Value != null)
                {
                    double.TryParse(itemSnap.Child("unitPrice").Value.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out unitPrice);
                }

                if (count > 0)
                {
                    hasAnyItem = true;
                    double lineTotal = Math.Round(count * unitPrice, 2);
                    sb.AppendLine($"{item.label} x{count} — ${lineTotal:0.00}");
                }
            }

            if (!hasAnyItem)
            {
                sb.AppendLine("Your cart is empty.");
            }

            sb.AppendLine($"\n<b>Total Balance: ${totalBalance:0.00}</b>");
            cartSummaryText.text = sb.ToString();
        });
    }

    // Inside MyDatabase.cs
    public void RefreshUserSession()
    {
        if (auth == null) auth = FirebaseAuth.DefaultInstance;
        if (databaseReference == null) databaseReference = FirebaseDatabase.DefaultInstance.RootReference;

        if (!string.IsNullOrEmpty(ActiveUserId))
        {
            InitializeUserRecordIfMissing(ActiveUserId, ActiveUserEmail);
        }
    }

    private string MatchTrackedLabel(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName)) return null;

        string normalized = rawName.Trim().ToLowerInvariant();
        if (normalized.Contains("chocolate")) return "Chocolate";
        if (normalized.Contains("lipstick")) return "Lipstick";
        if (normalized.Contains("travel")) return "Travel kit";
        if (normalized.Contains("flower")) return "Flower pot";
        return null;
    }

    private string ToFieldKey(string label)
    {
        return Regex.Replace(label.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "_").Trim('_');
    }
}