using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class ArmedJumpscareTrigger : MonoBehaviour
{
    [SerializeField] private bool startArmed = false;
    [SerializeField] private string playerTag = "Player";
    public UnityEvent onTriggered;

    private bool _armed;
    private bool _used;

    private void Awake()
    {
        _armed = startArmed;
        GetComponent<Collider>().isTrigger = true;
    }

    // Call this when the key is picked up
    public void Arm()
    {
        _armed = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!_armed || _used) return;
        if (!other.CompareTag(playerTag)) return;

        _used = true;
        onTriggered?.Invoke();
    }
}