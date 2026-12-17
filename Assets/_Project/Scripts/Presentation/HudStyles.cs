using UnityEngine;

namespace EmberCovenant.Presentation
{
    /// <summary>
    /// The IMGUI styles and textures shared by the battle HUD and the progression screens.
    /// Built lazily inside OnGUI (GUI.skin is only available there).
    /// </summary>
    public sealed class HudStyles
    {
        public GUIStyle Panel, Title, Text, Small, Hint, Button, BigButton, Chip, Float, Label, BigTitle;
        public GUIStyle Tab, TabSelected, Badge;
        /// <summary>Talent node boxes, one per state.</summary>
        public GUIStyle NodeLearned, NodeMaxed, NodeCanLearn, NodeLocked, NodePlanned;
        public Texture2D PanelTex, ChipHero, ChipEnemy, ChipNow, BarBack, White;

        // Talent state colors, also used for the legend swatches.
        public static readonly Color LearnedFill = new Color(0.36f, 0.27f, 0.06f, 1f);
        public static readonly Color LearnedBorder = Palette.Gold;
        public static readonly Color CanLearnFill = new Color(0.08f, 0.3f, 0.16f, 1f);
        public static readonly Color CanLearnBorder = new Color(0.42f, 1f, 0.55f, 1f);
        public static readonly Color LockedFill = new Color(0.17f, 0.19f, 0.23f, 1f);
        public static readonly Color LockedBorder = new Color(0.35f, 0.38f, 0.44f, 1f);
        public static readonly Color PlannedFill = new Color(0.1f, 0.11f, 0.13f, 1f);
        public static readonly Color PlannedBorder = new Color(0.2f, 0.21f, 0.24f, 1f);
        public static readonly Color BadgeColor = new Color(0.95f, 0.55f, 0.15f, 1f);

        public bool Ready => Panel != null && PanelTex != null;

        public void Build()
        {
            PanelTex = Solid(new Color(0.08f, 0.1f, 0.14f, 0.88f));
            ChipHero = Solid(new Color(0.16f, 0.32f, 0.5f, 1f));
            ChipEnemy = Solid(new Color(0.48f, 0.18f, 0.16f, 1f));
            ChipNow = Solid(new Color(0.7f, 0.55f, 0.15f, 1f));
            BarBack = Solid(new Color(0, 0, 0, 0.65f));
            White = Solid(Color.white);

            Panel = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 8, 10),
                margin = new RectOffset(0, 0, 0, 0),
                alignment = TextAnchor.UpperLeft,
            };
            Panel.normal.background = PanelTex;

            Text = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, richText = true };
            Text.normal.textColor = new Color(0.9f, 0.92f, 0.95f);
            Small = new GUIStyle(Text) { fontSize = 11 };
            Small.normal.textColor = new Color(0.78f, 0.82f, 0.88f);
            Hint = new GUIStyle(Text) { fontSize = 12, fontStyle = FontStyle.Italic };
            Hint.normal.textColor = new Color(0.7f, 0.76f, 0.85f);
            Title = new GUIStyle(Text) { fontSize = 14, fontStyle = FontStyle.Bold, wordWrap = false };
            Title.normal.textColor = Palette.Gold;
            BigTitle = new GUIStyle(Title) { fontSize = 24 };
            Button = new GUIStyle(GUI.skin.button) { fontSize = 13, richText = true, padding = new RectOffset(8, 8, 6, 6) };
            BigButton = new GUIStyle(Button) { fontSize = 15, fontStyle = FontStyle.Bold };
            Chip = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                padding = new RectOffset(6, 6, 3, 3),
                margin = new RectOffset(2, 2, 2, 2),
                alignment = TextAnchor.MiddleCenter,
            };
            Chip.normal.textColor = Color.white;
            Float = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Label = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

            Tab = new GUIStyle(Button) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
            TabSelected = new GUIStyle(Tab) { fontStyle = FontStyle.Bold };
            TabSelected.normal.background = Framed(new Color(0.22f, 0.3f, 0.42f, 1f), Palette.Gold);
            TabSelected.hover.background = TabSelected.normal.background;
            TabSelected.normal.textColor = TabSelected.hover.textColor = Color.white;
            TabSelected.border = new RectOffset(3, 3, 3, 3);

            Badge = new GUIStyle(Chip) { fontStyle = FontStyle.Bold, fontSize = 12 };
            Badge.normal.background = Solid(BadgeColor);
            Badge.normal.textColor = Color.black;

            NodeLearned = Node(LearnedFill, LearnedBorder);
            NodeMaxed = Node(LearnedFill, LearnedBorder);
            NodeCanLearn = Node(CanLearnFill, CanLearnBorder);
            NodeLocked = Node(LockedFill, LockedBorder);
            NodePlanned = Node(PlannedFill, PlannedBorder);
        }

        private GUIStyle Node(Color fill, Color border)
        {
            var s = new GUIStyle(Panel)
            {
                padding = new RectOffset(8, 8, 6, 6),
                margin = new RectOffset(0, 0, 0, 6),
                border = new RectOffset(3, 3, 3, 3),
            };
            s.normal.background = Framed(fill, border);
            return s;
        }

        /// <summary>A labelled bar like "HP [=====   ] 80/120".</summary>
        public void Bar(string label, int value, int max, Color color, float labelWidth = 24, float valueWidth = 60)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, Small, GUILayout.Width(labelWidth));
            var r = GUILayoutUtility.GetRect(100, 12, GUILayout.ExpandWidth(true));
            r.y += 4;
            r.height = 9;
            GUI.DrawTexture(r, BarBack);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(max > 0 ? (float)value / max : 0), r.height - 2), White);
            GUI.color = Color.white;
            GUILayout.Label($"{value}/{max}", Small, GUILayout.Width(valueWidth));
            GUILayout.EndHorizontal();
        }

        /// <summary>A small colored square followed by a label, for legends.</summary>
        public void Swatch(Color fill, Color border, string text)
        {
            var r = GUILayoutUtility.GetRect(16, 16, GUILayout.Width(16), GUILayout.Height(16));
            r.y += 1;
            GUI.color = border;
            GUI.DrawTexture(r, White);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), White);
            GUI.color = Color.white;
            GUILayout.Label(text, Small, GUILayout.ExpandWidth(false));
            GUILayout.Space(10);
        }

        public static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        /// <summary>An 8x8 texture with a 2-pixel border, drawn 9-sliced with a 3-pixel style border.</summary>
        public static Texture2D Framed(Color fill, Color border)
        {
            const int n = 8;
            var t = new Texture2D(n, n) { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Point };
            for (int x = 0; x < n; x++)
            for (int y = 0; y < n; y++)
                t.SetPixel(x, y, x < 2 || y < 2 || x >= n - 2 || y >= n - 2 ? border : fill);
            t.Apply();
            return t;
        }
    }
}
