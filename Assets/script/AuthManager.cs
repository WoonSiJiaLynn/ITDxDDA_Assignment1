using Firebase.Auth;
using UnityEngine;
using Firebase.Extensions;
using System.Threading.Tasks;
using System.Collections.Generic;
using Firebase.Database;
using TMPro;

public class AuthManager : MonoBehaviour
{
    Firebase.Auth.FirebaseAuth auth;
    //public myDataBase myDataBase;

    [Header("UI References")]
    public TMP_InputField emailInputField;    // Drag your Email input field here
    public TMP_InputField passwordInputField; // Drag your Password input field here
    public GameObject loginCanvasObject;
    public CartBagUIController cartBagUIController;

    public MyDatabase myDatabase;


    private void Awake()
    {
        auth = FirebaseAuth.DefaultInstance;

        if (loginCanvasObject != null)
        {
            loginCanvasObject.SetActive(auth.CurrentUser == null);
        }
    }

    public void signUpUser() //password must at least 6 characters long, otherwise firebase will throw an error
    {   
        string email = emailInputField.text;
        string password = passwordInputField.text;



        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            Debug.LogWarning("Please enter both email and password!");
            return;
        }

        auth.CreateUserWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
        {
            Debug.LogError("Sorry, there was an error creating your new account, ERROR: " + task.Exception);
        }
        else if (task.IsCompleted)
        {
            Firebase.Auth.FirebaseUser newPlayer = task.Result.User;
            Debug.LogFormat("Welcome to the Games {0}", newPlayer.Email);
            Debug.LogFormat("Game User ID {0}", newPlayer.UserId);
            
            OnAuthenticated();
        }
        });
    }

    public void SignIn()
    {
        string email = emailInputField.text;
        string password = passwordInputField.text;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            Debug.LogWarning("Please enter both email and password!");
            return;
        }

        auth.SignInWithEmailAndPasswordAsync(email, password) .ContinueWithOnMainThread(task =>
        {
            //3. if there's issue do something about it
            if (task.IsCanceled)
            {
                Debug.LogError("SignInWithEmailAndPasswordAsync was canceled.");
                return;
            }
            if (task.IsFaulted)
            {
                //Debug.Log(task.Exception.GetBaseException());
                Debug.LogError("SignInWithEmailAndPasswordAsync encountered an error: " + task.Exception);
                return;
            }
            else if (task.IsCompleted)
            {
                Firebase.Auth.FirebaseUser signedInUser = task.Result.User;
                Debug.LogFormat("Signed in successfully: {0}", signedInUser.Email);
            
                OnAuthenticated();

            }

        });

    }
        //how can we check the auth?
        //hint: your auth object and null?
        
    private void OnAuthenticated()
    {
        if (myDatabase != null)
        {
            myDatabase.RefreshUserSession();
        }
        
        if (loginCanvasObject != null)
        {
            loginCanvasObject.SetActive(false);
        }

        if (cartBagUIController != null)
        {
            cartBagUIController.RefreshCartText();
        }
    }

    public void SignOut()
    {
        //how can we check the auth?
        //hint: your auth object and null?
        if (auth != null && auth.CurrentUser != null)
        {
            Debug.Log("K thanks Bye!!! " + auth.CurrentUser.Email);
            //@TODO signout
            auth.SignOut();
            }
        if (loginCanvasObject != null)
        {
            loginCanvasObject.SetActive(true);
        }
    }
    
}
