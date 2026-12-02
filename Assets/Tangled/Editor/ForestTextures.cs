using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tangled.EditorTools
{
    /// <summary>
    /// Procedural textures for the forest scene, generated into Assets/Tangled/Generated/Forest/Textures:
    /// ground albedo (world-mapped, 64 x 64 m), canopy light cookie, light-shaft strip and haze ramp.
    /// The same hash, noise and constants live in Tools/ForestLayout/forest_textures.py, which the
    /// browser preview uses, so both show the same ground.
    /// </summary>
    public static class ForestTextures
    {
        public const float GroundSize = 64f;
        private const int GroundRes = 1024;
        private const int CookieRes = 512;

        // ------------------------------------------------------------------ noise (keep in sync with Python)

        public static double Hash01(long ix, long iy, long seed)
        {
            ulong h = (ulong)((ix * 374761393L + iy * 668265263L + seed * 144665L) & 0xFFFFFFFFL);
            unchecked { h = ((h ^ (h >> 13)) * 1274126177UL) & 0xFFFFFFFFUL; }
            h ^= h >> 16;
            return (h & 0xFFFFFFUL) / 16777216.0;
        }

        public static double ValueNoise(double x, double y, long seed)
        {
            double fx0 = System.Math.Floor(x), fy0 = System.Math.Floor(y);
            double fx = x - fx0, fy = y - fy0;
            long ix = (long)fx0, iy = (long)fy0;
            double sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
            double a = Hash01(ix, iy, seed), b = Hash01(ix + 1, iy, seed);
            double c = Hash01(ix, iy + 1, seed), d = Hash01(ix + 1, iy + 1, seed);
            double ab = a + (b - a) * sx, cd = c + (d - c) * sx;
            return ab + (cd - ab) * sy;
        }

        public static double Fbm(double x, double y, long seed, int octaves = 4)
        {
            double total = 0, amp = 0.5, norm = 0, f = 1;
            for (int o = 0; o < octaves; o++)
            {
                total += ValueNoise(x * f, y * f, seed + o * 17) * amp;
                norm += amp; amp *= 0.5; f *= 2.0;
            }
            return total / norm;
        }

        private static double Smooth(double e0, double e1, double x)
        {
            double t = System.Math.Max(0, System.Math.Min(1, (x - e0) / (e1 - e0)));
            return t * t * (3 - 2 * t);
        }

        private static Color GroundColor(double wx, double wz)
        {
            Vector3 dark = new Vector3(0.19f, 0.30f, 0.11f), mid = new Vector3(0.28f, 0.41f, 0.15f);
            Vector3 light = new Vector3(0.40f, 0.52f, 0.19f), dirt = new Vector3(0.37f, 0.30f, 0.20f);
            double nLarge = Fbm(wx / 7.0, wz / 7.0, 11);
            double nMid = Fbm(wx / 2.1, wz / 2.1, 29);
            double nPatch = Fbm(wx / 1.3, wz / 1.3, 47);
            double grain = Hash01((long)System.Math.Floor(wx * 16), (long)System.Math.Floor(wz * 16), 5);
            Vector3 col = Vector3.Lerp(dark, mid, (float)Smooth(0.30, 0.70, nLarge));
            col = Vector3.Lerp(col, light, (float)(Smooth(0.45, 0.85, nMid) * 0.55));
            double pathZ = 0.2 - 0.07 * wx;
            double nearPath = System.Math.Exp(-((wz - pathZ) * (wz - pathZ)) / 1.6) * (System.Math.Abs(wx) < 7.0 ? 1 : 0);
            col = Vector3.Lerp(col, dirt, (float)(Smooth(0.58, 0.70, nPatch) * nearPath * 0.75));
            col *= (float)(0.92 + 0.16 * grain);
            return new Color(Mathf.Clamp01(col.x), Mathf.Clamp01(col.y), Mathf.Clamp01(col.z), 1f);
        }

        // ------------------------------------------------------------------ textures

        public static Texture2D Ground(string dir)
        {
            var px = new Color32[GroundRes * GroundRes];
            for (int y = 0; y < GroundRes; y++)
            {
                double wz = ((y + 0.5) / GroundRes - 0.5) * GroundSize;
                for (int x = 0; x < GroundRes; x++)
                {
                    double wx = ((x + 0.5) / GroundRes - 0.5) * GroundSize;
                    px[y * GroundRes + x] = GroundColor(wx, wz);
                }
            }
            return Save(dir, "Forest_Ground", GroundRes, GroundRes, px, srgb: true, repeat: false, alphaFromGray: false);
        }

        public static Texture2D CanopyCookie(string dir)
        {
            var px = new Color32[CookieRes * CookieRes];
            for (int y = 0; y < CookieRes; y++)
            for (int x = 0; x < CookieRes; x++)
            {
                double u = (x + 0.5) / CookieRes, v = (y + 0.5) / CookieRes;
                double n = Fbm(u * 5.0, v * 5.0, 71, 5);
                float c = (float)(0.28 + 0.72 * Smooth(0.42, 0.60, n));
                byte g = (byte)(c * 255 + 0.5f);
                px[y * CookieRes + x] = new Color32(g, g, g, g);
            }
            return Save(dir, "Forest_CanopyCookie", CookieRes, CookieRes, px, srgb: false, repeat: true, alphaFromGray: false);
        }

        public static Texture2D LightShaft(string dir)
        {
            const int w = 64, h = 256;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double X = (x + 0.5) / w, Y = (y + 0.5) / h;
                double a = System.Math.Exp(-((X - 0.5) * (X - 0.5)) / 0.035) * Smooth(0.0, 0.25, Y) * Smooth(1.0, 0.55, Y);
                byte g = (byte)(a * 255 + 0.5);
                px[y * w + x] = new Color32(g, g, g, 255); // additive: brightness lives in RGB
            }
            return Save(dir, "Forest_LightShaft", w, h, px, srgb: false, repeat: false, alphaFromGray: false);
        }

        public static Texture2D Haze(string dir)
        {
            const int w = 16, h = 128;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                byte a = (byte)(Smooth(0.0, 0.45, (y + 0.5) / h) * 255 + 0.5);
                for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, a);
            }
            return Save(dir, "Forest_Haze", w, h, px, srgb: false, repeat: false, alphaFromGray: false);
        }

        private static Texture2D Save(string dir, string name, int w, int h, Color32[] px, bool srgb, bool repeat, bool alphaFromGray)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            string path = $"{dir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = srgb;
            imp.alphaSource = alphaFromGray ? TextureImporterAlphaSource.FromGrayScale : TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = false;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
