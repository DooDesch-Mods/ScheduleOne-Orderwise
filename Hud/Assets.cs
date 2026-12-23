using System.IO;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace Orderwise.Hud
{
    /// <summary>The embedded pictures and sounds.</summary>
    internal static class Assets
    {
        private static readonly Dictionary<string, Sprite> Sprites = new();
        private static readonly HashSet<string> Failed = new();

        internal static void Reset() => Failed.Clear();

        internal static byte[] Bytes(string name)
        {
            using var stream = typeof(Assets).Assembly.GetManifestResourceStream("Orderwise." + name);
            if (stream == null) throw new FileNotFoundException("resource missing in the DLL: " + name);
            var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }

        /// <summary>Null when the picture cannot be read; that is logged once per scene.</summary>
        internal static Sprite Sprite(string name)
        {
            if (Sprites.TryGetValue(name, out var sprite) && sprite != null) return sprite;
            if (Failed.Contains(name)) return null;
            try
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, (Il2CppStructArray<byte>)Bytes(name)))
                    throw new InvalidDataException(name + " could not be decoded");
                texture.hideFlags = HideFlags.HideAndDontSave;
                texture.wrapMode = TextureWrapMode.Clamp;
                sprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return Sprites[name] = sprite;
            }
            catch (Exception e)
            {
                Failed.Add(name);
                Core.Log.Warning("[Hud] picture " + name + " is missing: " + e.Message);
                return null;
            }
        }
    }
}
