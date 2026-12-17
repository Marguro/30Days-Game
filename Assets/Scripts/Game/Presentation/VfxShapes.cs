using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>The built-in particle pictures, drawn by code so no art file is needed.</summary>
    internal static class VfxShapes
    {
        private const int Size = 64;
        private static Texture2D star;
        private static Texture2D dot;

        public static Texture2D Get(VfxShape shape)
        {
            if (shape == VfxShape.Dot)
                return dot != null ? dot : dot = Draw("VfxDot", (x, y) => Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)));

            // Four thin points around a bright middle.
            return star != null ? star : star = Draw("VfxStar", (x, y) =>
                Mathf.Clamp01((1f - (Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y)))) * 2.5f));
        }

        // alpha gets x and y from -1 to 1.
        private static Texture2D Draw(string name, System.Func<float, float, float> alpha)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float a = alpha((x + 0.5f) / Size * 2f - 1f, (y + 0.5f) / Size * 2f - 1f);
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
