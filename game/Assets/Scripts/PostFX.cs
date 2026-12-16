using UnityEngine;

// Camera image effect: glow (bloom) around bright neon parts, filmic tone mapping, colour and a soft vignette.
[RequireComponent(typeof(Camera))]
public class PostFX : MonoBehaviour
{
    public Material material;
    public float threshold = 1.6f, knee = 0.5f, intensity = 0.28f, exposure = 1.0f, saturation = 1.1f, contrast = 1.05f, vignette = 0.35f;
    const int Levels = 6;
    readonly RenderTexture[] chain = new RenderTexture[Levels];

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (material == null) { Graphics.Blit(src, dst); return; }
        material.SetFloat("_Threshold", threshold);
        material.SetFloat("_Knee", knee);
        material.SetFloat("_Intensity", intensity);
        material.SetFloat("_Exposure", exposure);
        material.SetFloat("_Saturation", saturation);
        material.SetFloat("_Contrast", contrast);
        material.SetFloat("_Vignette", vignette);

        int w = src.width / 2, h = src.height / 2;
        var fmt = RenderTextureFormat.DefaultHDR;
        int n = 0;
        RenderTexture prev = src;
        for (int i = 0; i < Levels; i++)
        {
            if (w < 2 || h < 2) break;
            chain[i] = RenderTexture.GetTemporary(w, h, 0, fmt);
            Graphics.Blit(prev, chain[i], material, i == 0 ? 0 : 1);
            prev = chain[i];
            n = i + 1;
            w /= 2; h /= 2;
        }
        for (int i = n - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], material, 2);
        material.SetTexture("_BloomTex", chain[0]);
        Graphics.Blit(src, dst, material, 3);
        for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
    }
}
