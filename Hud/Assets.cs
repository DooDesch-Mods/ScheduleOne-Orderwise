using System.IO;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace Orderwise.Hud
{
    /// <summary>The embedded tick picture.</summary>
    internal static class Assets
    {
        private static Sprite _check;
        private static bool _checkFailed;

        internal static void Reset() => _checkFailed = false;

        internal static byte[] Bytes(string name)
        {
            using var stream = typeof(Assets).Assembly.GetManifestResourceStream("Orderwise." + name);
            if (stream == null) throw new FileNotFoundException("resource missing in the DLL: " + name);
            var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }

        internal static Sprite CheckSprite()
        {
            if (_check != null || _checkFailed) return _check;
            try
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(texture, (Il2CppStructArray<byte>)Bytes("check.png")))
                    throw new InvalidDataException("check.png could not be decoded");
                texture.hideFlags = HideFlags.HideAndDontSave;
                _check = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                _check.hideFlags = HideFlags.HideAndDontSave;
            }
            catch (Exception e)
            {
                _checkFailed = true;
                Core.Log.Warning("[Hud] no tick for filled orders: " + e.Message);
            }
            return _check;
        }
    }
}
