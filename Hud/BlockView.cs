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
            internal float PunchSize;
            internal float CheckAt = -10f;
            internal float FlashAt = -10f;
            internal Color FlashColor;
            internal float CelebrateAt = -1f;
            internal bool Pulse;

            internal void Punch(float size)
            {
                PunchAt = Time.unscaledTime;
                PunchSize = size;
            }

            internal void Flash(Color color)
            {
                FlashAt = Time.unscaledTime;
                FlashColor = color;
            }
        }

        // The game's own slide-in of an entry takes about this long; the block bounces once it has arrived.
        private const float SlideSeconds = 0.35f;
        private const float BounceSeconds = 0.9f;
        private const float BigCheck = 2.3f;
        private const float SpringSeconds = 0.8f;
        private const float CheckSeconds = 1.1f;
        private const float FlashSeconds = 1.4f;
        private const float CheckSize = 21f;

        private GameObject _root;
        private TextMeshProUGUI _title;
        private RectTransform _entries;
        private RectTransform _shade;
        private VerticalLayoutGroup _layout;
        private Animation _animation;
        private Transform _iconHolder;
        private Transform _icon;
        private Fx _fx;
        private float _popAt = -10f;
        private bool _landing;
        private float _titleAt = -10f;
        private float _newAt = -1f;
        private int _newCount;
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
                view._icon = icon.transform;
            }
            else Core.Log.Warning("[Hud] the deal icon is missing, the block has none.");

            // The pop and the bumps grow from the left, where the text starts.
            SetPivot(root.GetComponent<RectTransform>(), new Vector2(0f, 1f));
            SetPivot(view._title.rectTransform, new Vector2(0f, 0.5f));
            view._fx = Fx.Create(root.transform, view._entries, view._title);

            root.SetActive(false);
            return view;
        }

        // Moving the pivot alone would move the picture with it.
        private static void SetPivot(RectTransform rect, Vector2 pivot)
        {
            var shift = pivot - rect.pivot;
            var size = rect.rect.size;
            rect.pivot = pivot;
            rect.anchoredPosition += new Vector2(shift.x * size.x, shift.y * size.y);
        }

        internal void Show()
        {
            _root.SetActive(true);
            Play(_animation, "Quest enter");
            foreach (var row in _rows)
                if (row.Root.activeSelf) Play(row.Animation, "Quest entry enter");
            if (!Preferences.Animations) return;
            _popAt = Time.unscaledTime + SlideSeconds;
            _landing = true;
        }

        internal void Hide()
        {
            _fx.Clear();
            _newAt = -1f;
            _popAt = -10f;
            _landing = false;
            foreach (var row in _rows) row.CelebrateAt = -1f;
            _root.SetActive(false);
        }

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
            if (pop && Preferences.Animations) row.CheckAt = Time.unscaledTime;
        }

        private static Image CreateCheck(Transform parent)
        {
            var sprite = Assets.Sprite("check.png");
            if (sprite == null) return null;
            var go = new GameObject("Orderwise check");
            var rect = go.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(CheckSize, CheckSize);
            rect.anchoredPosition = new Vector2(-14f, -10f);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = new Color(0.37f, 0.9f, 0.6f, 1f);
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A product is carried in full: the line lights up and springs, sparks fly from its tick.</summary>
        internal void Celebrate(Row row, float delay)
        {
            if (!Preferences.Animations) return;
            row.CelebrateAt = Time.unscaledTime + delay;
        }

        /// <summary>Deals that were not there before: "+n" drops in beside the title.</summary>
        internal void NewDeal(int count, float delay)
        {
            if (!Preferences.Animations) return;
            _newCount = count;
            _newAt = Time.unscaledTime + delay;
        }

        internal void Relayout()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_root.GetComponent<RectTransform>());
            if (_shade != null && _layout != null) _shade.sizeDelta = new Vector2(550f, _layout.preferredHeight + 120f);
            var parent = _root.transform.parent.GetComponent<RectTransform>();
            if (parent != null) LayoutRebuilder.MarkLayoutForRebuild(parent);
        }

        /// <summary>Per frame: the pop of the block, the springs, the flashes, the sparks and the pulse of a tight deadline.</summary>
        internal void Animate()
        {
            float now = Time.unscaledTime;

            float since = now - _popAt;
            float block = 1f;
            if (since >= 0f && since < BounceSeconds) block += 0.3f * Mathf.Exp(-4f * since) * Mathf.Sin(since * 14f);
            _root.transform.localScale = new Vector3(block, block, 1f);
            if (_landing && since >= 0f)
            {
                _landing = false;
                BurstAtIcon(Color.white, 10, 55f);
            }

            if (_newAt >= 0f && now >= _newAt) Arrive();

            float title = 1f + Spring(now - _titleAt, 0.3f);
            _title.rectTransform.localScale = new Vector3(title, title, 1f);
            if (_icon != null)
            {
                float icon = 1f + Spring(now - _titleAt, 0.8f);
                _icon.localScale = new Vector3(icon, icon, 1f);
            }

            foreach (var row in _rows)
            {
                if (!row.Root.activeSelf) continue;
                if (row.CelebrateAt >= 0f && now >= row.CelebrateAt) Sparkle(row);

                float scale = 1f + Spring(now - row.PunchAt, row.PunchSize);
                var color = Color.white;
                float flash = Mathf.Clamp01((now - row.FlashAt) / FlashSeconds);
                if (flash < 1f) color = Color.Lerp(row.FlashColor, Color.white, flash * flash);
                if (row.Pulse && Preferences.Animations)
                {
                    color.a = 0.7f + 0.3f * Mathf.Cos(now * 4f);
                    scale += 0.025f * (1f - Mathf.Cos(now * 4f));
                }
                row.Label.rectTransform.localScale = new Vector3(scale, scale, 1f);
                row.Label.color = color;

                if (row.Check != null && row.Check.gameObject.activeSelf)
                {
                    float t = Mathf.Clamp01((now - row.CheckAt) / CheckSeconds);
                    float size = CheckScale(t);
                    var check = row.Check.rectTransform;
                    check.localScale = new Vector3(size, size, 1f);
                    check.localRotation = Quaternion.Euler(0f, 0f, t < 0.25f ? 70f * (1f - OvershootOut(t / 0.25f)) : 0f);
                    // Grows away from the text.
                    check.anchoredPosition = new Vector2(-14f - 11f * Mathf.Max(0f, size - 1f), -10f);
                }
            }

            _fx.Update(now);
        }

        private void Arrive()
        {
            _newAt = -1f;
            _titleAt = Time.unscaledTime;
            var rect = _title.rectTransform.rect;
            var left = _title.rectTransform.TransformPoint(new Vector3(rect.xMin, rect.center.y, 0f));
            var end = _title.rectTransform.TransformPoint(new Vector3(rect.xMin + _title.preferredWidth + 12f, rect.center.y, 0f));
            _fx.Plus(end, _newCount);
            _fx.Glow(left, _title.preferredWidth + 90f, rect.height + 4f, Fx.Gold, 1.6f);
            BurstAtIcon(Fx.Gold, 12, 60f);
        }

        private void BurstAtIcon(Color color, int sparks, float reach)
        {
            var icon = _iconHolder != null ? _iconHolder.GetComponent<RectTransform>() : null;
            if (icon != null) _fx.Burst(icon.TransformPoint(icon.rect.center), color, sparks, reach);
        }

        // Springs out to its big size, holds it, and settles back.
        private static float CheckScale(float t)
        {
            if (t >= 1f) return 1f;
            if (t < 0.25f) return BigCheck * Mathf.Max(0f, OvershootOut(t / 0.25f));
            if (t < 0.65f) return BigCheck;
            float back = (t - 0.65f) / 0.35f;
            return Mathf.Lerp(BigCheck, 1f, back * back * (3f - 2f * back));
        }

        private void Sparkle(Row row)
        {
            row.CelebrateAt = -1f;
            row.Punch(0.4f);
            row.Flash(Fx.Mint);
            var label = row.Label.rectTransform;
            var rect = label.rect;
            float width = Mathf.Min(row.Label.preferredWidth, rect.width);
            var light = Fx.Mint;
            light.a = 0.75f;
            _fx.Glow(label.TransformPoint(new Vector3(rect.xMin - 22f, rect.center.y, 0f)), width + 90f, rect.height + 6f, light, 1.7f);
            if (row.Check == null) return;
            var check = row.Check.rectTransform;
            _fx.Burst(check.TransformPoint(check.rect.center), Fx.Mint, 22, 75f);
        }

        // A damped swing that starts outwards: out, a little in, rest.
        private static float Spring(float age, float size)
        {
            if (age < 0f || age >= SpringSeconds || !Preferences.Animations) return 0f;
            return size * Mathf.Exp(-5f * age) * Mathf.Sin(age * 17f);
        }

        // Runs from 0 to 1 and past it before it settles.
        private static float OvershootOut(float t)
        {
            const float c = 2.2f;
            float u = t - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }

        private static void Play(Animation animation, string clip)
        {
            if (animation == null || !animation.gameObject.activeInHierarchy) return;
            if (animation.isPlaying) animation.Stop();
            animation.Play(clip);
        }
    }
}
