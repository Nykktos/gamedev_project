using System;
using UnityEngine;

public abstract class CodeInputUI : MonoBehaviour
{
    public abstract bool IsOpen { get; }
    public abstract void Open(CodeLock codeLock, Action onUnlocked);
}