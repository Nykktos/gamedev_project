using UnityEngine;

public class DoorResetManager : MonoBehaviour
{
    public static void ResetAllDoors()
    {
        foreach (var door in FindObjectsByType<DoorInteraction>(FindObjectsSortMode.None))
            door.ResetToClosed();

        foreach (var door in FindObjectsByType<DoubleDoorInteraction>(FindObjectsSortMode.None))
            door.ResetToClosed();

        foreach (var drawer in FindObjectsByType<DrawerInteraction>(FindObjectsSortMode.None))
            drawer.ResetToClosed();
    }
}