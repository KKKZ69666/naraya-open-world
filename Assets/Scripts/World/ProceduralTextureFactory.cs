using System.Collections.Generic;
using UnityEngine;

namespace Naraya.World
{
    /// <summary>
    /// Generates handcrafted-feeling PS2-era moderate-resolution textures and cached materials.
    /// Avoids modern plastic specular look by keeping low smoothness and subtle surface grain.
    /// </summary>
    public static class ProceduralTextureFactory
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static Shader _cachedShader;

        private static Shader GetBaseShader()
        {
            if (_cachedShader == null)
            {
                _cachedShader = Shader.Find("Legacy Shaders/Diffuse")
                    ?? Shader.Find("Mobile/Diffuse")
                    ?? Shader.Find("Standard");
            }
            return _cachedShader;
        }

        public static void ClearCache()
        {
            MaterialCache.Clear();
        }

        public static Material GetSolidMaterial(string key, Color color, float noiseStrength = 0.04f, float tileScale = 1f)
        {
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Texture2D tex = CreateNoisyTexture(64, 64, color, noiseStrength, key.GetHashCode());
            Material mat = CreateMaterial(tex, tileScale);
            MaterialCache[key] = mat;
            return mat;
        }

        public static Material GetAsphaltMaterial()
        {
            const string key = "mat_asphalt";
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            System.Random rng = new System.Random(101);
            Color baseCol = new Color(0.24f, 0.24f, 0.25f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (float)(rng.NextDouble() * 0.07 - 0.035);
                    float track = (Mathf.Abs(x - 32) < 8 || Mathf.Abs(x - 96) < 8) ? -0.025f : 0f;
                    Color c = new Color(
                        Mathf.Clamp01(baseCol.r + n + track),
                        Mathf.Clamp01(baseCol.g + n + track),
                        Mathf.Clamp01(baseCol.b + n + track));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            Material mat = CreateMaterial(tex, 6f);
            MaterialCache[key] = mat;
            return mat;
        }

        public static Material GetSidewalkMaterial()
        {
            const string key = "mat_sidewalk";
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            System.Random rng = new System.Random(202);
            Color baseCol = new Color(0.68f, 0.65f, 0.59f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool seam = (x % 32 == 0) || (y % 32 == 0);
                    float n = (float)(rng.NextDouble() * 0.05 - 0.025);
                    float s = seam ? -0.14f : 0f;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseCol.r + n + s),
                        Mathf.Clamp01(baseCol.g + n + s),
                        Mathf.Clamp01(baseCol.b + n + s)));
                }
            }
            tex.Apply();

            Material mat = CreateMaterial(tex, 10f);
            MaterialCache[key] = mat;
            return mat;
        }

        public static Material GetPlasterWallMaterial(string key, Color wallColor, Color windowColor, int windowCols = 3, int windowRows = 2)
        {
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            System.Random rng = new System.Random(key.GetHashCode());

            for (int y = 0; y < size; y++)
            {
                // Subtle weathering darker near base
                float baseGrime = y < 18 ? (1f - y / 18f) * -0.12f : 0f;
                for (int x = 0; x < size; x++)
                {
                    float n = (float)(rng.NextDouble() * 0.045 - 0.0225);
                    Color c = new Color(
                        Mathf.Clamp01(wallColor.r + n + baseGrime),
                        Mathf.Clamp01(wallColor.g + n + baseGrime),
                        Mathf.Clamp01(wallColor.b + n + baseGrime));

                    // Window grid
                    int cellW = size / Mathf.Max(1, windowCols);
                    int cellH = (size - 24) / Mathf.Max(1, windowRows);
                    if (y >= 20 && y < size - 8)
                    {
                        int localX = x % cellW;
                        int localY = (y - 20) % cellH;
                        if (localX > cellW * 0.24f && localX < cellW * 0.76f &&
                            localY > cellH * 0.22f && localY < cellH * 0.76f)
                        {
                            // Window frame
                            if (localX < cellW * 0.29f || localX > cellW * 0.71f ||
                                localY < cellH * 0.28f || localY > cellH * 0.70f ||
                                Mathf.Abs(localX - cellW * 0.5f) < 1.2f)
                            {
                                c = new Color(0.28f, 0.26f, 0.24f);
                            }
                            else
                            {
                                float reflection = localY > cellH * 0.52f ? 0.08f : 0f;
                                c = new Color(
                                    Mathf.Clamp01(windowColor.r + reflection),
                                    Mathf.Clamp01(windowColor.g + reflection),
                                    Mathf.Clamp01(windowColor.b + reflection));
                            }
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            Material mat = CreateMaterial(tex, 1f);
            MaterialCache[key] = mat;
            return mat;
        }

        public static Material GetCorrugatedMetalMaterial(string key, Color baseColor)
        {
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            System.Random rng = new System.Random(key.GetHashCode());
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float stripe = Mathf.Sin(x * 0.78f) * 0.06f;
                    float n = (float)(rng.NextDouble() * 0.04 - 0.02);
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseColor.r + stripe + n),
                        Mathf.Clamp01(baseColor.g + stripe + n),
                        Mathf.Clamp01(baseColor.b + stripe + n)));
                }
            }
            tex.Apply();
            Material mat = CreateMaterial(tex, 2f);
            MaterialCache[key] = mat;
            return mat;
        }

        public static Material GetRoofTileMaterial(string key, Color tileColor)
        {
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            System.Random rng = new System.Random(key.GetHashCode());
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool ridge = (y % 8 == 0);
                    float wave = Mathf.Sin(x * 0.9f) * 0.04f;
                    float n = (float)(rng.NextDouble() * 0.03 - 0.015);
                    float d = ridge ? -0.11f : 0f;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(tileColor.r + wave + n + d),
                        Mathf.Clamp01(tileColor.g + wave + n + d),
                        Mathf.Clamp01(tileColor.b + wave + n + d)));
                }
            }
            tex.Apply();
            Material mat = CreateMaterial(tex, 3f);
            MaterialCache[key] = mat;
            return mat;
        }

        public static Material GetFlannelPlaidMaterial()
        {
            const string key = "mat_flannel_plaid";
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool vBand = (x % 16) < 4;
                    bool hBand = (y % 16) < 4;
                    bool vThin = (x % 16) == 9;
                    bool hThin = (y % 16) == 9;
                    Color c = new Color(0.24f, 0.25f, 0.27f);
                    if (vBand && hBand) c = new Color(0.11f, 0.12f, 0.13f);
                    else if (vBand || hBand) c = new Color(0.16f, 0.17f, 0.19f);
                    if (vThin || hThin) c = new Color(0.54f, 0.50f, 0.44f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            Material mat = CreateMaterial(tex, 1f);
            MaterialCache[key] = mat;
            return mat;
        }

        public static Material GetJersey12Material()
        {
            const string key = "mat_jersey_12";
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            Color baseCol = new Color(0.14f, 0.15f, 0.17f);
            Color stripeCol = new Color(0.86f, 0.85f, 0.82f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool stripe = (y >= 46 && y <= 49) || (y >= 38 && y <= 40);
                    // Simple pixel glyph "12" in center
                    bool digit1 = x >= 22 && x <= 26 && y >= 18 && y <= 44;
                    bool digit2 =
                        (x >= 31 && x <= 43 && y >= 40 && y <= 44) ||
                        (x >= 39 && x <= 43 && y >= 31 && y <= 44) ||
                        (x >= 31 && x <= 43 && y >= 28 && y <= 32) ||
                        (x >= 31 && x <= 35 && y >= 18 && y <= 32) ||
                        (x >= 31 && x <= 43 && y >= 18 && y <= 22);

                    Color c = (digit1 || digit2) ? stripeCol : (stripe ? new Color(0.28f, 0.29f, 0.31f) : baseCol);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            Material mat = CreateMaterial(tex, 1f);
            MaterialCache[key] = mat;
            return mat;
        }

        public static Material GetEmissiveMaterial(string key, Color color)
        {
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Shader shader = Shader.Find("Unlit/Color") ?? GetBaseShader();
            Material mat = new Material(shader);
            mat.color = color;
            MaterialCache[key] = mat;
            return mat;
        }

        private static Texture2D CreateNoisyTexture(int width, int height, Color baseColor, float noiseStrength, int seed)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            System.Random rng = new System.Random(seed);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float n = (float)(rng.NextDouble() * 2.0 - 1.0) * noiseStrength;
                    tex.SetPixel(x, y, new Color(
                        Mathf.Clamp01(baseColor.r + n),
                        Mathf.Clamp01(baseColor.g + n),
                        Mathf.Clamp01(baseColor.b + n)));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Material CreateMaterial(Texture2D tex, float tileScale)
        {
            Material mat = new Material(GetBaseShader());
            mat.mainTexture = tex;
            mat.mainTextureScale = new Vector2(tileScale, tileScale);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.08f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
            return mat;
        }
    }
}
