using UnityEngine;
using System;

public class PlayerNoise : MonoBehaviour
{
    public static event Action<Vector3, float> OnNoiseGenerated;

    public void GenerateNoise(float noiseRadius)
    {
        OnNoiseGenerated?.Invoke(transform.position, noiseRadius);
    }
}
