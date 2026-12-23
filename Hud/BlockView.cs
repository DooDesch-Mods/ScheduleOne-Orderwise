using Il2CppScheduleOne.UI;
using Il2CppScheduleOne.UI.Phone;
using Il2CppTMPro;
using UnityEngine.UI;

namespace Orderwise.Hud
{
    /// <summary>
    /// The block itself, built from the game's own HUD prefabs so font, icon, shade and spacing match the entries
    /// it stands in for.
    /// </summary>
    internal sealed class BlockView
    {
        internal sealed class Row
        {
            internal GameObject Root;
            internal TextMeshProUGUI Label;
            internal Animation Animation;
            internal Image Check;
            internal float PunchAt = -10f;
            internal float CheckAt = -10f;
            internal float FlashAt = -10f;
            internal bool Pulse;
        }

        private const float PunchSeconds = 0.35f;
        private const float CheckSeconds = 0.4f;
        private const float FlashSeconds = 0.9f;
        private static readonly Color FlashColor = new Color(1f, 0.82f, 0.35f, 1f);

        private GameObject _root;
        private TextMeshProUGUI _title;
        private RectTransform _entries;
        private RectTransform _shade;
        private VerticalLayoutGroup _layout;
        private Animation _animation;
        private Transform _iconHolder;
        private readonly List<Row> _rows = new();

        internal bool Alive => _root != null;
        internal bool Visible => _root != null && _root.activeSelf;
        internal Transform Transform => _root.transform;

        internal static BlockView Create(RectTransform container, RectTransform iconPrefab)
        {
            var prefab = PlayerSingleton<JournalApp>.Instance.QuestHUDUIPrefab;
            var root = UnityEngine.Object.Instantiate(prefab.gameObject, container);
            root.name = "Orderwise block";
            var source = root.GetComponent<QuestHUDUI>();

            var view = new BlockView
            {
                _root = root,
                _title = source.MainLabel,
                _entries = source.EntryContainer,
                _shade = source.Shade,
                _layout = source.hudUILayout,
                _animation = source.Animation,
            };
            // The component belongs to a quest; without one it must not stay.
            UnityEngine.Object.DestroyImmediate(source);

            view._iconHolder = root.transform.Find("Title/IconContainer");
            if (view._iconHolder != null && iconPrefab != null)
            {
                var icon = UnityEngine.Object.Instantiate(iconPrefab.gameObject, view._iconHolder);
                icon.GetComponent<RectTransform>().sizeDelta = new Vector2(20f, 20f);
            }
            else Core.Log.Warning("[Hud] the deal icon is missing, the block has none.");

            root.SetActive(false);
            return view;
        }

        internal void Destroy()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _rows.Clear();
        }

        internal void Show()
        {
            _root.SetActive(true);
            Play(_animation, "Quest enter");
            foreach (var row in _rows)
                if (row.Root.activeSelf) Play(row.Animation, "Quest entry enter");
        }

        internal void Hide() => _root.SetActive(false);

        internal void SetTitle(string text)
        {
            if (_title.text == text) return;
            _title.text = text;
            _title.ForceMeshUpdate();
        }

        internal int RowCount => _rows.Count;

        internal Row RowAt(int index)
        {
            while (_rows.Count <= index) _rows.Add(CreateRow());
            return _rows[index];
        }

        internal void TrimRows(int count)
        {
            for (int i = count; i < _rows.Count; i++) _rows[i].Root.SetActive(false);
        }

        internal bool Use(Row row)
        {
            if (row.Root.activeSelf) return false;
            row.Root.SetActive(true);
            Play(row.Animation, "Quest entry enter");
            return true;
        }

        private Row CreateRow()
        {
            var prefab = PlayerSingleton<JournalApp>.Instance.QuestEntryHUDUIPrefab;
            var go = UnityEngine.Object.Instantiate(prefab.gameObject, _entries);
            var source = go.GetComponent<QuestEntryHUDUI>();
            var row = new Row { Root = go, Label = source.MainLabel, Animation = source.Animation };
            UnityEngine.Object.DestroyImmediate(source);
            row.Label.color = Color.white;
            row.Label.richText = true;
            // The number bump grows from the left edge, where the text starts.
            row.Label.rectTransform.pivot = new Vector2(0f, 0.5f);
            go.SetActive(false);
            return row;
        }

        /// <summary>The tick sits in the indent to the left of the row, so long names can wrap freely.</summary>
        internal void SetCheck(Row row, bool on, bool pop)
        {
            if (!on)
            {
                if (row.Check != null) row.Check.gameObject.SetActive(false);
                return;
            }
            if (row.Check == null) row.Check = CreateCheck(row.Label.transform);
            if (row.Check == null) return;
            row.Check.gameObject.SetActive(true);
            if (pop) row.CheckAt = Time.unscaledTime;
        }

        private static Image CreateCheck(Transform parent)
        {
            var sprite = Assets.CheckSprite();
            if (sprite == null) return null;
            var go = new GameObject("Orderwise check");
            var rect = go.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(16f, 16f);
            rect.anchoredPosition = new Vector2(-13f, -10f);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = new Color(0.37f, 0.82f, 0.6f, 1f);
            image.raycastTarget = false;
            return image;
        }

        internal void BopIcon()
        {
            var bop = _iconHolder != null ? _iconHolder.GetComponent<Animation>() : null;
            if (bop != null) bop.Play();
        }

        internal void Relayout()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_root.GetComponent<RectTransform>());
            if (_shade != null && _layout != null) _shade.sizeDelta = new Vector2(550f, _layout.preferredHeight + 120f);
            var parent = _root.transform.parent.GetComponent<RectTransform>();
            if (parent != null) LayoutRebuilder.MarkLayoutForRebuild(parent);
        }

        /// <summary>Per frame: the number bump, the tick pop, the flash of a new order and the pulse of a tight deadline.</summary>
        internal void Animate()
        {
            float now = Time.unscaledTime;
            foreach (var row in _rows)
            {
                if (!row.Root.activeSelf) continue;

                float punch = Mathf.Clamp01((now - row.PunchAt) / PunchSeconds);
                float scale = 1f + 0.12f * Mathf.Sin(punch * Mathf.PI);
                row.Label.rectTransform.localScale = new Vector3(scale, scale, 1f);

                var color = Color.white;
                float flash = Mathf.Clamp01((now - row.FlashAt) / FlashSeconds);
                if (flash < 1f) color = Color.Lerp(FlashColor, Color.white, flash);
                if (row.Pulse) color.a = 0.7f + 0.3f * Mathf.Cos(now * 4f);
                row.Label.color = color;

                if (row.Check != null && row.Check.gameObject.activeSelf)
                {
                    float t = Mathf.Clamp01((now - row.CheckAt) / CheckSeconds);
                    // Overshoots to 1.35 and settles at 1.
                    float size = t >= 1f ? 1f : Mathf.Sin(t * Mathf.PI * 0.5f) + 0.5f * Mathf.Sin(t * Mathf.PI);
                    row.Check.rectTransform.localScale = new Vector3(size, size, 1f);
                }
            }
        }

        private static void Play(Animation animation, string clip)
        {
            if (animation == null || !animation.gameObject.activeInHierarchy) return;
            if (animation.isPlaying) animation.Stop();
            animation.Play(clip);
        }
    }
}
