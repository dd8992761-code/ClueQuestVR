using UnityEngine;
public class CameraSway : MonoBehaviour
{
    public float rotAmount = 1.5f, posAmount = 0.12f;
    Quaternion baseRot; Vector3 basePos;
    void Start() { baseRot = transform.localRotation; basePos = transform.localPosition; }
    void Update()
    {
        float t = Time.time;
        transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(t * 0.31f) * rotAmount * 0.5f, Mathf.Sin(t * 0.23f) * rotAmount, 0);
        transform.localPosition = basePos + new Vector3(Mathf.Sin(t * 0.17f) * posAmount, Mathf.Sin(t * 0.21f) * posAmount * 0.4f, 0);
    }
}
