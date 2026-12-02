using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    // the panel that says "Paused" (on the Canvas, hidden at start)
    [SerializeField] private GameObject pausePanel;

    private bool paused;

    void Update()
    {
        // Esc pressed this frame?
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        // time already stopped and not by us = the round has ended: do nothing
        if (!paused && Time.timeScale == 0f) return;

        if (paused) Resume();
        else Pause();
    }

    void Pause()
    {
        paused = true;
        Time.timeScale = 0f;        // stop the world
        pausePanel.SetActive(true); // show the panel
    }

    // the Resume button calls this too
    public void Resume()
    {
        paused = false;
        Time.timeScale = 1f;         // time runs again
        pausePanel.SetActive(false); // hide the panel
    }
}
