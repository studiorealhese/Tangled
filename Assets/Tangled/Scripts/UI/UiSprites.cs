using UnityEngine;

namespace Tangled.UI
{
    /// <summary>Generates simple UI sprites at runtime so the prototype needs no image assets.</summary>
    public static class UiSprites
    {
        private static Sprite _cached;

        /// <summary>A white rounded rectangle usable as a 9-sliced sprite.</summary>
        public static Sprite Rounded(int size = 32, int radius = 12)
        {
            if (_cached != null) return _cached;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "TangledRounded"
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Distance outside the inner (radius-inset) rectangle.
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            _cached = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            return _cached;
        }
    }
}
