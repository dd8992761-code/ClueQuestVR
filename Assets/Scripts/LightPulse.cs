using UnityEngine;
public class LightPulse : MonoBehaviour
{
    public float speed = 2.2f, depth = 0.45f;
    Light l; float baseIntensity;
    void Start() { l = GetComponent<Light>(); if (l != null) baseIntensity = l.intensity; }
    void Update() { if (l != null && l.enabled) l.intensity = baseIntensity * (1f - depth + depth * (0.5f + 0.5f * Mathf.Sin(Time.time * speed))); }
}
