using UnityEngine;
/// <summary>Updates a TextMesh with a ticking CCTV style timestamp.</summary>
public class TimeLabel : MonoBehaviour
{
    public string prefix = "CAM 01";
    public int startSeconds = 1 * 3600 + 22 * 60 + 40;
    TextMesh tm; float acc;
    void Start() { tm = GetComponent<TextMesh>(); Refresh(); }
    void Update() { acc += Time.deltaTime; if (acc >= 1f) { acc = 0; startSeconds++; Refresh(); } }
    void Refresh()
    {
        if (tm == null) return;
        int s = startSeconds % 86400;
        tm.text = prefix + "   " + (s / 3600).ToString("00") + ":" + ((s / 60) % 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
}
