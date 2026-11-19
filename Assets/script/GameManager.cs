using UnityEngine;
using TMPro;
using Firebase.Auth;
using Firebase.Database;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("UI")]
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI statusText;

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
        UpdateProgressUI();
    }

    public void CollectPartAndAddToCart(string itemName, int partNumber)
    {
        if (partsCollected < totalParts)
        {
            partsCollected++;
        }

        UpdateProgressUI();

        if (statusText != null)
        {
            statusText.text = itemName + " added to cart! Part #" + partNumber + " collected.";
        }

        SaveProgressToFirebase(itemName);
    }

    private void UpdateProgressUI()
    {
        if (progressText != null)
        {
            progressText.text = "Snowman Parts: " + partsCollected + " / " + totalParts;
        }
    }

    private void SaveProgressToFirebase(string lastItem)
    {
        FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
        if (user == null)
        {
            Debug.LogWarning("No logged-in Firebase user found.");
            return;
        }

        DatabaseReference userRef = FirebaseDatabase.DefaultInstance.RootReference
            .Child("users")
            .Child(user.UserId);

        userRef.Child("partsCollected").SetValueAsync(partsCollected);
        userRef.Child("lastAddedItem").SetValueAsync(lastItem);
    }
}