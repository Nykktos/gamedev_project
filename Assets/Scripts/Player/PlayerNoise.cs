using UnityEngine;
using System;

public class PlayerNoise : MonoBehaviour
{
    public static event Action<Vector3, float> OnNoiseGenerated;

    public void GenerateNoise(float noiseRadius)
    {
        OnNoiseGenerated?.Invoke(transform.position, noiseRadius);
    }

    // Lets any object emit a noise at a specific position
    public static void EmitNoise(Vector3 position, float radius)
    {
        OnNoiseGenerated?.Invoke(position, radius);
    }
}
