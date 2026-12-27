using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// one save file
[Serializable]
public class SaveData
{
    public int level = 1;                                  // build index of the level "Continue" opens
    public List<int> completedLevels = new List<int>();   // build indexes of the levels finished at least once
    public int bestScore;
    public int totalScore;                                 // every finished level's score added up
    public float playSeconds;
    public string savedAt = "";
}

// Three save slots, kept as JSON files on this computer.
// The main menu picks a slot; from then on the levels write their progress into it:
//  - opening a level remembers it (Continue brings you back there)
//  - finishing a level (LevelManager.Win) moves the slot on to the next level
//  - play time is counted while a level is running
public static class SaveSystem
{
    public const int SlotCount = 3;
    public const string MenuSceneName = "MainMenu";
    private const string LastSlotKey = "last_slot";
    private const float AutoSaveSeconds = 30f;

    public static int ActiveSlot { get; private set; } = -1;
    public static SaveData Active { get; private set; }

    // build index 0 is the menu, every scene after it is a level
    public static int FirstLevel => 1;
    public static int LevelCount => Mathf.Max(0, SceneManager.sceneCountInBuildSettings - 1);
    public static bool MenuIsFirstScene =>
        Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(0)) == MenuSceneName;

    public static int LastSlot
    {
        get
        {
            int slot = PlayerPrefs.GetInt(LastSlotKey, -1);
            return Exists(slot) ? slot : -1;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        ActiveSlot = -1;
        Active = null;
    }

    private static string PathOf(int slot)
    {
        return Path.Combine(Application.persistentDataPath, "save_slot_" + (slot + 1) + ".json");
    }

    // ------------------------------------------------------------------ files

    public static bool Exists(int slot)
    {
        return slot >= 0 && slot < SlotCount && File.Exists(PathOf(slot));
    }

    public static SaveData Load(int slot)
    {
        if (!Exists(slot)) return null;
        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(slot)));
            if (data != null && data.completedLevels == null) data.completedLevels = new List<int>();
            return data;
        }
        catch (Exception error)
        {
            Debug.LogWarning("Save slot " + (slot + 1) + " could not be read: " + error.Message);
            return null;
        }
    }

    public static void Delete(int slot)
    {
        if (!Exists(slot)) return;
        File.Delete(PathOf(slot));
        if (ActiveSlot == slot) { ActiveSlot = -1; Active = null; }
        if (PlayerPrefs.GetInt(LastSlotKey, -1) == slot) PlayerPrefs.DeleteKey(LastSlotKey);
    }

    public static void SaveNow()
    {
        if (ActiveSlot < 0 || Active == null) return;
        Active.savedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        try
        {
            File.WriteAllText(PathOf(ActiveSlot), JsonUtility.ToJson(Active, true));
        }
        catch (Exception error)
        {
            Debug.LogWarning("Save slot " + (ActiveSlot + 1) + " could not be written: " + error.Message);
        }
    }

    // ------------------------------------------------------------------ menu

    // a fresh save in this slot (an old one there is overwritten), then the first level
    public static void NewGame(int slot)
    {
        Activate(slot, new SaveData { level = FirstLevel });
        SaveNow();
    }

    // the save in this slot (false if there is none)
    public static bool Continue(int slot)
    {
        SaveData data = Load(slot);
        if (data == null) return false;
        data.level = Mathf.Clamp(data.level, FirstLevel, Mathf.Max(FirstLevel, LevelCount));
        Activate(slot, data);
        return true;
    }

    private static void Activate(int slot, SaveData data)
    {
        ActiveSlot = slot;
        Active = data;
        PlayerPrefs.SetInt(LastSlotKey, slot);
        PlayerPrefs.Save();
        SaveRunner.Ensure();
    }

    public static bool IsFinished(SaveData data)
    {
        return data != null && LevelCount > 0 && data.completedLevels.Count >= LevelCount;
    }

    // ------------------------------------------------------------------ levels

    // a level calls this when the player reaches the end
    public static void LevelCompleted(int score)
    {
        if (Active == null) return;
        int current = SceneManager.GetActiveScene().buildIndex;
        if (current < FirstLevel) return;

        if (!Active.completedLevels.Contains(current)) Active.completedLevels.Add(current);
        Active.bestScore = Mathf.Max(Active.bestScore, score);
        Active.totalScore += score;
        // Continue opens the next level (the last one stays the last one)
        Active.level = Mathf.Min(current + 1, Mathf.Max(FirstLevel, LevelCount));
        SaveNow();
    }

    internal static void OnLevelOpened(int buildIndex)
    {
        if (Active == null || buildIndex < FirstLevel) return;
        Active.level = buildIndex;
        SaveNow();
    }

    internal static void AddPlayTime(float seconds)
    {
        if (Active != null) Active.playSeconds += seconds;
    }

    public static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        int hours = total / 3600;
        int minutes = (total / 60) % 60;
        return hours > 0 ? hours + " sa " + minutes.ToString("00") + " dk" : minutes + " dk " + (total % 60).ToString("00") + " sn";
    }

    // ------------------------------------------------------------------ runner

    // a hidden object that lives across scenes: counts play time and saves now and then
    private class SaveRunner : MonoBehaviour
    {
        private static SaveRunner instance;
        private float sinceSave;

        public static void Ensure()
        {
            if (instance != null) return;
            GameObject runner = new GameObject("Save System") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(runner);
            instance = runner.AddComponent<SaveRunner>();
        }

        void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            OnLevelOpened(scene.buildIndex);
            sinceSave = 0f;
        }

        void Update()
        {
            if (Active == null || SceneManager.GetActiveScene().buildIndex < FirstLevel) return;
            if (Time.timeScale <= 0f) return;   // start screen, pause, round over: not counted
            AddPlayTime(Time.unscaledDeltaTime);
            sinceSave += Time.unscaledDeltaTime;
            if (sinceSave >= AutoSaveSeconds)
            {
                sinceSave = 0f;
                SaveNow();
            }
        }

        void OnApplicationQuit() { SaveNow(); }
    }
}
