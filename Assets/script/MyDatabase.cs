using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Database;
using Firebase.Extensions;
using TMPro;

public class MyDatabase : MonoBehaviour
{   
    DatabaseReference databaseReference;
    [Header("UI Elements")]

    public TMP_InputField myInputField;
    public Button myButton;

    private string currentUserId;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        databaseReference = FirebaseDatabase.DefaultInstance.RootReference;
        FirebaseDatabase.DefaultInstance.GetReference("users").ValueChanged += HandleValueChanged;
       // WriteNewUser("Hong Wei", "hongwei@example.com", 20);
        Debug.Log("User data written to Firebase Realtime Database.");  
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnUserBtnClicked()
    {
        string userName = myInputField.text;

        if (string.IsNullOrEmpty(userName))
        {
            Debug.LogWarning("Please type a name in the input field first!");
            return;
        }

        WriteNewUser(userName, "user@example.com", 25);

    }

    private void WriteNewUser(string name, string email, int age)
    {
        User user = new User(name, email, age);
        //
        string json= JsonUtility.ToJson(user);

        //databaseReference.Child("users").Push().SetRawJsonValueAsync(json);

        DatabaseReference newUserRef = databaseReference.Child("users").Push();
        currentUserId = newUserRef.Key; // Save this ID so other actions know who to Read/Update/Delete

        newUserRef.SetRawJsonValueAsync(json).ContinueWithOnMainThread(task => {
            if (task.IsCompleted)
            {
                Debug.Log($"[CREATE SUCCESS] User created: {name} (ID: {currentUserId})");
            }
        });
    }

    //private void ReadUser(string userID)
    public void ReadUser()
    {   
        if (string.IsNullOrEmpty(currentUserId))
        {
            Debug.LogWarning("No active user ID found. Please Create a user first!");
            return;
        }

        databaseReference.Child("users").Child(currentUserId).GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogError("Error reading user data: " + task.Exception);
            }
            else if (task.IsCompleted)
            {
                DataSnapshot snapshot = task.Result;
                if (snapshot.Exists)
                {
                    string json = snapshot.GetRawJsonValue();
                    User user = JsonUtility.FromJson<User>(json);
                    Debug.Log($"User read read from database: {user.Username}, {user.Email}, {user.Age}");
                }
                else
                {
                    Debug.LogWarning("User not found in database");
                }
            }
        });
    }

    public void UpdateUser()
    {
        if (string.IsNullOrEmpty(currentUserId))
        {
            Debug.LogWarning("No active user ID found. Please Create a user first!");
            return;
        }

        string newName = myInputField.text;
        if (string.IsNullOrEmpty(newName)) newName = "UpdatedName";

        Dictionary<string, object> childUpdates = new Dictionary<string, object>();
        childUpdates["Username"] = newName;
        childUpdates["Age"] = 30; // Changing age to 30 as an example

        databaseReference.Child("users").Child(currentUserId).UpdateChildrenAsync(childUpdates).ContinueWithOnMainThread(task => 
        {
            if (task.IsFaulted)
            {
                Debug.LogError("Error updating user data: " + task.Exception);
            }
            else if (task.IsCompleted)
            {
                Debug.Log($"[UPDATE SUCCESS] User updated with new name '{newName}' and age 30.");
            }
        });
    }

    //private void DeleteUser(string userId)
    public void DeleteUser()
    {   
        if (string.IsNullOrEmpty(currentUserId))
        {
            Debug.LogWarning("No active user ID found to delete!");
            return;
        }

        databaseReference.Child("users").Child(currentUserId).RemoveValueAsync().ContinueWithOnMainThread(task => 
        {
            if (task.IsFaulted)
            {
                Debug.LogError("Error deleting user data: " + task.Exception);
            }
            else if (task.IsCompleted)
            {

                Debug.Log("User deleted from database.");
                currentUserId = null;
            }

        });
    }

    private void HandleValueChanged(object sender, ValueChangedEventArgs args) 
    {
        if (args.DatabaseError != null)
        {
            Debug.LogError("Database error: " + args.DatabaseError.Message);
            return;
        }

        if (args.Snapshot.Exists)
        {
            Debug.Log("Data changed in the database. New data:");
            foreach (var childSnapshot in args.Snapshot.Children)
            {
                string json = childSnapshot.GetRawJsonValue();
                User user = JsonUtility.FromJson<User>(json);
                Debug.Log($"User data changed: {user.Username}, {user.Email}, {user.Age}");
            }
        
        }

    }
}

