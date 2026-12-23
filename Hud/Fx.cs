using Il2CppTMPro;
using UnityEngine.UI;

namespace Orderwise.Hud
{
    /// <summary>
    /// The short-lived pictures around the block: sparks, rings, glows and the falling "+1". UI images from a pool, so a
    /// busy day creates no more objects than a quiet one. Each piece is placed by its age alone.
    /// </summary>
    internal sealed class Fx
    {
        private sealed class Piece
        {
            internal Image Image;
            internal RectTransform Rect;
            internal bool Active;
            internal float Born, Life, Gravity, Spin;
            internal Vector2 From, Velocity, SizeFrom, SizeTo;
            internal Color Color;
            internal bool Glow;
        }

        private const int Limit = 90;
        private const float PlusSeconds = 2f;
        private const float DropSeconds = 0.5f;
        internal static readonly Color Gold = new Color(1f, 0.82f, 0.3f, 1f);
        internal static readonly Color Mint = new Color(0.45f, 1f, 0.68f, 1f);

        private readonly RectTransform _back, _front;
        private readonly List<Piece> _pieces = new();
        private TextMeshProUGUI _plus;
        private float _plusBorn = -10f;
        private Vector3 _plusAt;

        private Fx(RectTransform back, RectTransform front)
        {
            _back = back;
            _front = front;
        }

        /// <summary>One layer behind the block's text and one over it, both outside its layout.</summary>
        internal static Fx Create(Transform root, Transform entries, TextMeshProUGUI title)
        {
            var back = Layer(root, "Orderwise glow");
            // In front of the shade, behind every text.
            int text = Math.Min(Branch(root, title.transform), Branch(root, entries));
            back.SetSiblingIndex(text == int.MaxValue ? 0 : text);
            var fx = new Fx(back, Layer(root, "Orderwise sparks"));
            fx._plus = UnityEngine.Object.Instantiate(title.gameObject, fx._front).GetComponent<TextMeshProUGUI>();
            var rect = fx._plus.rectTransform;
            // Only the text is wanted, nothing that hangs under the title.
            for (int i = rect.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(rect.GetChild(i).gameObject);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(120f, 34f);
            fx._plus.enableWordWrapping = false;
            fx._plus.fontSize = title.fontSize * 1.5f;
            fx._plus.fontStyle = FontStyles.Bold;
            fx._plus.gameObject.SetActive(false);
            return fx;
        }

        // The position among root's children of the one that holds this part.
        private static int Branch(Transform root, Transform part)
        {
            while (part != null && part.parent != root) part = part.parent;
            return part != null ? part.GetSiblingIndex() : int.MaxValue;
        }

        private static RectTransform Layer(Transform root, string name)
        {
            var go = new GameObject(name);
            var rect = go.AddComponent<RectTransform>();
            rect.SetParent(root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            return rect;
        }

        /// <summary>Sparks and an expanding ring at <paramref name="world"/>.</summary>
        internal void Burst(Vector3 world, Color color, int sparks, float reach)
        {
            float now = Time.unscaledTime;
            var ring = Take("ring.png", _front, world);
            if (ring != null)
                Start(ring, now, 0.55f, color, new Vector2(12f, 12f), new Vector2(reach * 0.9f, reach * 0.9f), Vector2.zero, 0f, 0f);

            for (int i = 0; i < sparks; i++)
            {
                var piece = Take("spark.png", _front, world);
                if (piece == null) return;
                float angle = (i + UnityEngine.Random.Range(-0.4f, 0.4f)) / sparks * Mathf.PI * 2f;
                float speed = reach * UnityEngine.Random.Range(0.9f, 1.9f);
                float size = UnityEngine.Random.Range(9f, 18f);
                var tint = i % 3 == 0 ? Color.white : i % 3 == 1 ? color : Gold;
                Start(piece, now, UnityEngine.Random.Range(0.6f, 1.1f), tint, new Vector2(size, size), new Vector2(size, size) * 0.35f,
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed, -reach * 2.2f, UnityEngine.Random.Range(-360f, 360f));
            }
        }

        /// <summary>A soft bar of light behind a line of text, from its left edge.</summary>
        internal void Glow(Vector3 world, float width, float height, Color color, float life)
        {
            var piece = Take("glow.png", _back, world);
            if (piece == null) return;
            Start(piece, Time.unscaledTime, life, color, new Vector2(width * 0.35f, height), new Vector2(width, height * 1.5f),
                Vector2.zero, 0f, 0f);
            piece.Glow = true;
            piece.Rect.pivot = new Vector2(0f, 0.5f);
        }

        /// <summary>"+1" drops in beside the title, bounces and fades.</summary>
        internal void Plus(Vector3 world, int count)
        {
            if (_plus == null) return;
            _plus.text = "+" + count;
            _plusAt = _front.InverseTransformPoint(world);
            _plusBorn = Time.unscaledTime;
            _plus.gameObject.SetActive(true);
            _plus.transform.SetAsLastSibling();
        }

        internal void Clear()
        {
            foreach (var piece in _pieces)
            {
                piece.Active = false;
                piece.Image.enabled = false;
            }
            if (_plus != null) _plus.gameObject.SetActive(false);
            _plusBorn = -10f;
        }

        internal void Update(float now)
        {
            foreach (var piece in _pieces)
            {
                if (!piece.Active) continue;
                float age = now - piece.Born, t = age / piece.Life;
                if (t >= 1f)
                {
                    piece.Active = false;
                    piece.Image.enabled = false;
                    continue;
                }

                var color = piece.Color;
                // A glow swells quickly and fades slowly; everything else fades towards its end.
                color.a *= piece.Glow ? Mathf.Clamp01(age / 0.12f) * (1f - t) : 1f - t * t;
                piece.Image.color = color;
                float grow = 1f - (1f - t) * (1f - t);
                piece.Rect.sizeDelta = Vector2.Lerp(piece.SizeFrom, piece.SizeTo, grow);
                var at = piece.From + piece.Velocity * age + new Vector2(0f, 0.5f * piece.Gravity * age * age);
                piece.Rect.localPosition = new Vector3(at.x, at.y, 0f);
                piece.Rect.localRotation = Quaternion.Euler(0f, 0f, piece.Spin * age);
            }

            if (_plus == null || !_plus.gameObject.activeSelf) return;
            float plusAge = now - _plusBorn;
            if (plusAge >= PlusSeconds)
            {
                _plus.gameObject.SetActive(false);
                return;
            }
            float drop = 1f - Bounce(Mathf.Clamp01(plusAge / DropSeconds));
            _plus.rectTransform.localPosition = _plusAt + new Vector3(0f, 55f * drop, 0f);
            var gold = Gold;
            gold.a = Mathf.Clamp01(plusAge / 0.1f) * Mathf.Clamp01((PlusSeconds - plusAge) / 0.5f);
            _plus.color = gold;
        }

        // Falls, hits the line and hops twice.
        private static float Bounce(float t)
        {
            const float n = 7.5625f, d = 2.75f;
            if (t < 1f / d) return n * t * t;
            if (t < 2f / d) { t -= 1.5f / d; return n * t * t + 0.75f; }
            if (t < 2.5f / d) { t -= 2.25f / d; return n * t * t + 0.9375f; }
            t -= 2.625f / d;
            return n * t * t + 0.984375f;
        }

        private void Start(Piece piece, float now, float life, Color color, Vector2 sizeFrom, Vector2 sizeTo, Vector2 velocity,
            float gravity, float spin)
        {
            piece.Born = now;
            piece.Life = life;
            piece.Color = color;
            piece.SizeFrom = sizeFrom;
            piece.SizeTo = sizeTo;
            piece.Velocity = velocity;
            piece.Gravity = gravity;
            piece.Spin = spin;
            piece.Glow = false;
            piece.Rect.sizeDelta = sizeFrom;
            piece.Image.color = color;
        }

        private Piece Take(string picture, RectTransform layer, Vector3 world)
        {
            var sprite = Assets.Sprite(picture);
            if (sprite == null) return null;
            Piece piece = null;
            foreach (var candidate in _pieces)
                if (!candidate.Active) { piece = candidate; break; }
            if (piece == null)
            {
                if (_pieces.Count >= Limit) return null;
                var go = new GameObject("Orderwise piece");
                var rect = go.AddComponent<RectTransform>();
                rect.SetParent(layer, false);
                var image = go.AddComponent<Image>();
                image.raycastTarget = false;
                _pieces.Add(piece = new Piece { Image = image, Rect = rect });
            }
            if (piece.Rect.parent != layer) piece.Rect.SetParent(layer, false);
            piece.Active = true;
            piece.Image.enabled = true;
            piece.Image.sprite = sprite;
            piece.Rect.anchorMin = piece.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            piece.Rect.pivot = new Vector2(0.5f, 0.5f);
            var at = layer.InverseTransformPoint(world);
            piece.From = new Vector2(at.x, at.y);
            piece.Rect.localPosition = new Vector3(at.x, at.y, 0f);
            piece.Rect.localRotation = Quaternion.identity;
            return piece;
        }
    }
}
