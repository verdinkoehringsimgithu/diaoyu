// Unity: put this on a Quad whose material uses an Unlit/Transparent shader (or Particles/Additive for the *_black sheet)
// with the flipbook texture. NOT TESTED by the author in Unity.
// Fill cols / rows / frames / frameMs from flipbook/<name>.json.
// Without code: Particle System > Texture Sheet Animation > Grid, Tiles = cols x rows, 1 particle, lifetime = duration.
using UnityEngine;

public class FlipbookVfx : MonoBehaviour
{
    public int cols = 8, rows = 8, frames = 64;
    public float frameMs = 50f;
    public bool loop = false;
    float t; Material mat;

    void OnEnable()
    {
        mat = GetComponent<Renderer>().material; t = 0f;
        mat.mainTextureScale = new Vector2(1f / cols, 1f / rows); Show(0);
    }

    void Update()
    {
        t += Time.deltaTime * 1000f;
        int i = (int)(t / frameMs);
        if (i >= frames) { if (!loop) { gameObject.SetActive(false); return; } t = 0f; i = 0; }
        Show(i);
    }

    void Show(int i)   // frames run left to right, top to bottom; Unity UV origin is bottom-left
    {
        mat.mainTextureOffset = new Vector2((i % cols) / (float)cols, 1f - (i / cols + 1) / (float)rows);
    }
}
