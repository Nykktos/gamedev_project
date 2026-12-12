using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    public int lives;
    public List<string> unlockedLocks = new List<string>();
    public List<string> hotbarPickupIDs = new List<string>();
    public List<string> consumedPickupIDs = new List<string>();
    public Vector3 playerPosition;
    public float playerYaw;
}

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }
    public static bool PendingLoad;   // set by a future "Continue" button
    public static bool NewRunPending;   // set at game over, consumed after the scene reloads


    [SerializeField] private PlayerController playerController;
    [SerializeField] private Inventory inventory;
    [SerializeField] private LifeSystem lifeSystem;
    [SerializeField] private bool loadOnStartForTesting;

    private static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

    public static bool HasSave() => File.Exists(SavePath);
    public static void DeleteSave() { if (File.Exists(SavePath)) File.Delete(SavePath); }
    public static void Autosave() { if (Instance != null) Instance.Save(); }

    private void Awake()
    {
        Instance = this;
        if (playerController == null) playerController = FindAnyObjectByType<PlayerController>();
        if (inventory == null) inventory = FindAnyObjectByType<Inventory>();
        if (lifeSystem == null) lifeSystem = FindAnyObjectByType<LifeSystem>();
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private IEnumerator Start()
    {
        // Wait a frame so every other script's Start() has run first
        yield return null;

        if ((PendingLoad || loadOnStartForTesting) && HasSave())
        {
            PendingLoad = false;
            NewRunPending = false;
            Load();
        }
        else if (NewRunPending)
        {
            NewRunPending = false;
            PendingLoad = false;
            Save(false);   // clean starting save, no message
        }
    }

    public void Save(bool showFeedback = true)
    {
        var data = new SaveData();
        data.lives = lifeSystem != null ? lifeSystem.Lives : 5;

        foreach (var k in FindObjectsByType<KeyLocked>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (k.IsUnlocked) data.unlockedLocks.Add(k.LockID);

        foreach (var c in FindObjectsByType<CodeLock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.IsUnlocked) data.unlockedLocks.Add(c.LockID);

        data.hotbarPickupIDs = inventory.GetHotbarPickupIDs();
        var inHotbar = new HashSet<string>(data.hotbarPickupIDs);

        // Picked up but not in the hotbar = used up
        foreach (var p in FindObjectsByType<ItemPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (string.IsNullOrEmpty(p.SaveID))
            {
                Debug.LogWarning("Pickup has no SaveID: " + p.name, p);
                continue;
            }
            if (p.IsPickedUp && !inHotbar.Contains(p.SaveID))
                data.consumedPickupIDs.Add(p.SaveID);
        }

        data.playerPosition = playerController.transform.position;
        data.playerYaw = playerController.transform.eulerAngles.y;

        File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
        if (showFeedback && SaveIndicatorUI.Instance != null)
            SaveIndicatorUI.Instance.Show();
        Debug.Log("Game saved: " + SavePath);
    }

    public void Load()
    {
        if (!HasSave()) return;

        SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));

        // Locks
        var unlocked = new HashSet<string>(data.unlockedLocks);
        foreach (var k in FindObjectsByType<KeyLocked>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (unlocked.Contains(k.LockID)) k.RestoreUnlocked();
        foreach (var c in FindObjectsByType<CodeLock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (unlocked.Contains(c.LockID)) c.RestoreUnlocked();

        // Pickups
        var pickups = new Dictionary<string, ItemPickup>();
        foreach (var p in FindObjectsByType<ItemPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!string.IsNullOrEmpty(p.SaveID)) pickups[p.SaveID] = p;

        foreach (string id in data.consumedPickupIDs)
            if (pickups.TryGetValue(id, out ItemPickup used)) used.RestoreAsCollected();

        inventory.LoadHotbar(data.hotbarPickupIDs, pickups);

        // Lives and player
        if (lifeSystem != null) lifeSystem.SetLives(data.lives);
        playerController.TeleportTo(data.playerPosition, data.playerYaw);
    }

    // Wipes the old save and marks the next scene load as a fresh run
    public static void StartNewRun()
    {
        DeleteSave();
        NewRunPending = true;
    }
}