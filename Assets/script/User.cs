using UnityEngine;

[System.Serializable]

public class User 
{
    public string Username;
    public string Email;
    public int Age;


    public User() { }

    public User(string username, string email, int age)
    {
        this.Username = username;
        this.Email = email;
        this.Age = age;

    }

    public void DisplayUserInfo()
    {
        Debug.Log($"Username: {Username}, Email: {Email}, Age: {Age}");
    }
        
  
}
