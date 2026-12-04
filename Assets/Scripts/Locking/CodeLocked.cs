using UnityEngine;

public enum CodeResult { AlreadyUnlocked, WrongCode, Unlocked }

public class CodeLock : MonoBehaviour, ILock
{
    [SerializeField] private string correctCode = "1234";
    public bool IsUnlocked { get; private set; }

    public CodeResult TryCode(string attempt)
    {
        if (IsUnlocked) return CodeResult.AlreadyUnlocked;

        if (attempt == correctCode)
        {
            IsUnlocked = true;
            return CodeResult.Unlocked;
        }

        return CodeResult.WrongCode;
    }
}