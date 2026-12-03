using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;

public class MyDatabase : MonoBehaviour
{
    private DatabaseReference databaseReference;
    private FirebaseAuth auth;

    [Header("AR Product Card")]
    [SerializeField] private ProductCardController productCardController;

    // Exact 4 TANGS item keys stored per user
    private static readonly string[] TrackedItems =
    {
        "Chocolate",
        "Lipstick",
        "Travel kit",
        "Flower pot"
    };

    private string ActiveUserId => auth != null && auth.CurrentUser != null ? auth.CurrentUser.UserId : null;
    private string ActiveUserEmail => auth != null && auth.CurrentUser != null ? auth.CurrentUser.Email : null;

    private void Start()
    {
        Debug.Log("[MyDatabase] Start() began!");

        auth = FirebaseAuth.DefaultInstance;
        databaseReference = FirebaseDatabase.DefaultInstance.RootReference;

        LogCurrentAuthAndUsers();

        if (productCardController != null)
        {
            productCardController.OnProductAddedToCart += AddItemToCart;
        }
        else
        {
            Debug.LogWarning("[MyDatabase] ProductCardController is not assigned in Inspector.");
        }

        if (!string.IsNullOrEmpty(ActiveUserId))
        {
            InitializeUserRecordIfMissing(ActiveUserId, ActiveUserEmail);
        }
        else
        {
            Debug.LogWarning("[MyDatabase] No signed-in user found. Sign in via LoginScene first.");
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
            if (task.IsFaulted)
            {
                Debug.LogError("[MyDatabase] Failed to initialize user node: " + task.Exception);
                return;
            }

            Dictionary<string, object> updates = new Dictionary<string, object>();
            if (!string.IsNullOrEmpty(email))
            {
                updates["email"] = email;
            }

            DataSnapshot snap = task.Result;
            foreach (string item in TrackedItems)
            {
                string key = ToFieldKey(item);
                if (!snap.Child("cart").Child(key).Exists)
                {
                    updates[$"cart/{key}"] = 0;
                }
            }

            if (updates.Count > 0)
            {
                userRef.UpdateChildrenAsync(updates);
            }
        });
    }

    public void AddItemToCart(string itemName)
    {
        string uid = ActiveUserId;
        if (string.IsNullOrEmpty(uid))
        {
            Debug.LogWarning("[MyDatabase] Cannot add to cart: no signed-in Firebase user.");
            return;
        }

        string matchedItem = MatchTrackedItem(itemName);
        if (string.IsNullOrEmpty(matchedItem))
        {
            Debug.LogWarning($"[MyDatabase] Unrecognized item name '{itemName}'. Expected Chocolate, Lipstick, Travel kit, or Flower pot.");
            return;
        }

        string itemKey = ToFieldKey(matchedItem);
        DatabaseReference countRef = databaseReference
            .Child("users")
            .Child(uid)
            .Child("cart")
            .Child(itemKey);

        countRef.GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError("[MyDatabase] Error reading cart count: " + task.Exception);
                return;
            }

            int currentCount = 0;
            if (task.Result.Exists && task.Result.Value != null)
            {
                int.TryParse(task.Result.Value.ToString(), out currentCount);
            }

            int nextCount = currentCount + 1;

            Dictionary<string, object> userUpdates = new Dictionary<string, object>
            {
                { "email", ActiveUserEmail ?? "" },
                { $"cart/{itemKey}", nextCount },
                { "lastAddedItem", matchedItem }
            };

            databaseReference.Child("users").Child(uid).UpdateChildrenAsync(userUpdates)
                .ContinueWithOnMainThread(writeTask =>
                {
                    if (writeTask.IsFaulted)
                    {
                        Debug.LogError("[MyDatabase] Error writing cart update: " + writeTask.Exception);
                        return;
                    }

                    Debug.Log($"[Firebase Cart] {ActiveUserEmail} -> {matchedItem}: {nextCount}");
                });
        });
    }

    private string MatchTrackedItem(string rawName)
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

    private void LogCurrentAuthAndUsers()
    {
        string uid = ActiveUserId;
        string email = ActiveUserEmail;
        Debug.Log($"[Firebase Check] CurrentUser UID: {(string.IsNullOrEmpty(uid) ? "NULL (not signed in)" : uid)} | Email: {email ?? "none"}");

        databaseReference.Child("users").GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError("[Firebase Check] Failed reading /users: " + task.Exception);
                return;
            }

            DataSnapshot snap = task.Result;
            if (!snap.Exists || !snap.HasChildren)
            {
                Debug.Log("[Firebase Check] /users is empty or does not exist yet.");
                return;
            }

            Debug.Log($"[Firebase Check] Found {snap.ChildrenCount} user node(s) under /users:");
            foreach (DataSnapshot userSnap in snap.Children)
            {
                string uEmail = userSnap.Child("email").Value?.ToString()
                              ?? userSnap.Child("Email").Value?.ToString()
                              ?? "(no email field)";
                Debug.Log($" - Key: {userSnap.Key} | Email: {uEmail}");
            }
        });
    }
}