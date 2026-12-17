using UnityEngine;
public class Bob : MonoBehaviour
{
    public float amplitude = 0.05f, speed = 2f;
    Vector3 start;
    void Start() { start = transform.localPosition; }
    void Update() { transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * speed) * amplitude; }
}
