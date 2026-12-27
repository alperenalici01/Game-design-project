using UnityEngine;
using UnityEngine.SceneManagement;

// a "Main menu" button in a level calls GoToMenu(): saves the slot and opens the main menu
public class BackToMainMenu : MonoBehaviour
{
    public void GoToMenu()
    {
        Time.timeScale = 1f;   // pause / round end stopped the clock
        SaveSystem.SaveNow();
        if (!SaveSystem.MenuIsFirstScene)
        {
            Debug.LogWarning("BackToMainMenu: the MainMenu scene is not first in the Build Profiles scene list.");
            return;
        }
        SceneManager.LoadScene(0);
    }
}
