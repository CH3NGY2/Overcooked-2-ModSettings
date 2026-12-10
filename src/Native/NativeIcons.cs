using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OC2ModSettings
{
    internal static class NativeIcons
    {
        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static Sprite gear;
        private static Sprite clear;
        internal static Sprite Clear
        {
            get
            {
                if (clear != null) return clear;
                const int size = 32;
                Texture2D texture = new Texture2D(size, size, TextureFormat.ARGB32, false);
                Color32[] pixels = new Color32[size * size];
                for (int y = 7; y < 25; y++) for (int x = 7; x < 25; x++)
                    if (Mathf.Abs(x - y) <= 1 || Mathf.Abs(x + y - (size - 1)) <= 1)
                        pixels[y * size + x] = new Color32(255, 255, 255, 255);
                texture.SetPixels32(pixels); texture.Apply(); texture.name = "ModSettings_Clear";
                clear = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
                UnityEngine.Object.DontDestroyOnLoad(texture); UnityEngine.Object.DontDestroyOnLoad(clear);
                return clear;
            }
        }
        internal static Sprite Gear
        {
            get
            {
                if (gear != null) return gear;
                Texture2D texture = new Texture2D(64, 64, TextureFormat.ARGB32, false);
                Color32[] pixels = new Color32[64 * 64];
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float dx = x - 31.5f, dy = y - 31.5f, radius = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx), tooth = Mathf.Abs(Mathf.Sin(angle * 4));
                    if ((radius >= 18 && radius <= 23) || (radius > 23 && radius <= 29 && tooth < .42f)
                        || (radius >= 4 && radius <= 8)) pixels[y * 64 + x] = new Color32(255, 255, 255, 255);
                }
                texture.SetPixels32(pixels); texture.Apply(); texture.name = "ModSettings_Gear";
                gear = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f));
                UnityEngine.Object.DontDestroyOnLoad(texture); UnityEngine.Object.DontDestroyOnLoad(gear);
                return gear;
            }
        }
        internal static Sprite Get(string name)
        {
            Sprite sprite;
            if (sprites.TryGetValue(name, out sprite)) return sprite;
            byte[] data;
            using (Stream stream = typeof(NativeIcons).Assembly.GetManifestResourceStream("OC2ModSettings.Assets." + name + ".png"))
            {
                if (stream == null) throw new InvalidOperationException("Missing settings icon: " + name);
                using (BinaryReader reader = new BinaryReader(stream)) data = reader.ReadBytes((int)stream.Length);
            }
            Texture2D texture = new Texture2D(2, 2, TextureFormat.ARGB32, false);
            if (!ImageConversion.LoadImage(texture, data, true))
            { UnityEngine.Object.Destroy(texture); throw new InvalidOperationException("Invalid settings icon: " + name); }
            texture.name = "ModSettings_" + name; texture.filterMode = FilterMode.Bilinear; texture.wrapMode = TextureWrapMode.Clamp;
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            UnityEngine.Object.DontDestroyOnLoad(texture); UnityEngine.Object.DontDestroyOnLoad(sprite);
            sprites.Add(name, sprite); return sprite;
        }
        internal static void Dispose()
        {
            foreach (Sprite sprite in sprites.Values)
                if (sprite != null) { UnityEngine.Object.Destroy(sprite.texture); UnityEngine.Object.Destroy(sprite); }
            sprites.Clear();
            if (gear != null) { UnityEngine.Object.Destroy(gear.texture); UnityEngine.Object.Destroy(gear); gear = null; }
            if (clear != null) { UnityEngine.Object.Destroy(clear.texture); UnityEngine.Object.Destroy(clear); clear = null; }
        }
    }
}
