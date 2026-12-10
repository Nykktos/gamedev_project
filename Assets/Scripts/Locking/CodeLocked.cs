using UnityEngine;

public enum CodeResult { AlreadyUnlocked, WrongCode, Unlocked }

public class CodeLock : MonoBehaviour, ILock
{
    [SerializeField] private string correctCode = "1234";
    public bool IsUnlocked { get; private set; }

    [Header("Saving")]
    [SerializeField] private string lockID;
    [SerializeField] private bool autosaveOnUnlock;
    public string LockID => lockID;

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(lockID))
            lockID = System.Guid.NewGuid().ToString();
    }

    public void RestoreUnlocked() { IsUnlocked = true; }

    public CodeResult TryCode(string attempt)
    {
        if (IsUnlocked) return CodeResult.AlreadyUnlocked;

        if (attempt == correctCode)
        {
            IsUnlocked = true;
            if (autosaveOnUnlock) SaveSystem.Autosave();
            return CodeResult.Unlocked;
        }

        return CodeResult.WrongCode;
    }
}