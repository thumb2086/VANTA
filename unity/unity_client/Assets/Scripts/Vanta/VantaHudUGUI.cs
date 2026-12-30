using UnityEngine;

namespace Vanta
{
    /// <summary>IMGUI HUD (zero packages required): settings-driven crosshair
    /// (color/outlines/dot/inner+outer lines/movement+firing error), HP bar,
    /// ammo, skin name, match timer, kill feed, mouse-lock hint.</summary>
    public class VantaHudUGUI : MonoBehaviour
    {
        public HitscanFire gun;
        public FpsController fps;

        int ammoMag = 25;
        int ammoReserve = 75;
        string skinName = "";
        string[] feed = new string[4];
        float matchT = 100f;
        float lastShotT = -99f;

        GUIStyle big;
        GUIStyle med;
        GUIStyle small;
        GUIStyle feedStyle;
        GUIStyle hintStyle;
        GUIStyle rightStyle;
        GUIStyle skinStyle;
        GUIStyle timerStyle;
        Texture2D black;
        Texture2D hpGreen;

        static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        public void Setup(HitscanFire gun, FpsController fps)
        {
            this.gun = gun;
            this.fps = fps;

            // NOTE: GUIStyle creation touches GUI.skin and is only legal
            // inside OnGUI (see EnsureStyles). Textures are fine here.
            black = Tex(new Color(0, 0, 0, 0.55f));
            hpGreen = Tex(new Color(0.2f, 1f, 0.5f));

            if (gun) { ammoMag = gun.mag; ammoReserve = gun.reserve; skinName = gun.SkinName; }
        }

        void EnsureStyles()
        {
            if (big != null) return;
            big = new GUIStyle(GUI.skin.label) { fontSize = 40, normal = { textColor = Color.white } };
            med = new GUIStyle(GUI.skin.label) { fontSize = 22, normal = { textColor = Color.white } };
            small = new GUIStyle(GUI.skin.label) { fontSize = 20, normal = { textColor = new Color(1, 1, 1, 0.8f) } };
            feedStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, normal = { textColor = new Color(1, 0.45f, 0.45f) }, alignment = TextAnchor.MiddleRight };
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, normal = { textColor = Color.yellow }, alignment = TextAnchor.MiddleCenter };
            rightStyle = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            skinStyle = new GUIStyle(med) { alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(1, 0.85f, 0.3f) } };
            timerStyle = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter };
            rightStyle = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            skinStyle = new GUIStyle(med) { alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(1, 0.85f, 0.3f) } };
            timerStyle = new GUIStyle(big) { alignment = TextAnchor.MiddleCenter };
        }

        public void SetAmmo(int mag, int reserve)
        {
            ammoMag = mag;
            ammoReserve = reserve;
        }

        public void SetSkin(string name)
        {
            skinName = name;
        }

        public void AddFeed(string line)
        {
            for (int i = feed.Length - 1; i > 0; i--) feed[i] = feed[i - 1];
            feed[0] = line;
        }

        public void NotifyShot()
        {
            lastShotT = Time.time;
        }

        void Update()
        {
            if (matchT > 0) matchT -= Time.deltaTime;
        }

        void Bar(float x, float y, float w, float h, Color col, int outline)
        {
            if (outline > 0)
                GUI.DrawTexture(new Rect(x - outline, y - outline, w + outline * 2, h + outline * 2),
                    black == null ? Texture2D.whiteTexture : black);
            GUI.DrawTexture(new Rect(x, y, w, h), crossTex(col));
        }

        static Texture2D _crossTex;
        static Color _crossCol = new Color(-1, -1, -1, -1);

        static Texture2D crossTex(Color c)
        {
            if (_crossTex == null || _crossCol != c)
            {
                if (_crossTex == null) { _crossTex = new Texture2D(1, 1, TextureFormat.RGBA32, false); }
                _crossCol = c;
                _crossTex.SetPixel(0, 0, c);
                _crossTex.Apply();
            }
            return _crossTex;
        }

        void OnGUI()
        {
            EnsureStyles();
            var ch = VantaSettings.Ch;
            Color col = VantaSettings.CrosshairColors[ch.colorIdx];
            int ot = ch.outlines ? ch.outlineThick : 0;

            bool locked = fps && fps.IsLocked;
            float cx = Screen.width / 2f;
            float cy = Screen.height / 2f;

            // spread: base offsets + movement error + firing error
            Vector3 vel = fps ? fps.Velocity : Vector3.zero;
            float moveSpread = new Vector2(vel.x, vel.z).magnitude * 1.4f * ch.moveErr;
            float fireSpread = (Time.time - lastShotT < 0.3f) ? 10f * ch.fireErr : 0f;
            if (ch.fadeWithFire && Time.time - lastShotT < 0.3f)
                col.a *= 1f - (Time.time - lastShotT) / 0.3f * 0.5f;

            if (locked)
            {
                if (ch.centerDot)
                {
                    float d = ch.dotSize * 2f;
                    Bar(cx - d / 2, cy - d / 2, d, d, col, ot);
                }
                if (ch.innerOn)
                {
                    float off = ch.innerOffset + moveSpread + fireSpread;
                    Bar(cx - ch.innerThick / 2f, cy - off - ch.innerLen, ch.innerThick, ch.innerLen, col, ot);
                    Bar(cx - ch.innerThick / 2f, cy + off, ch.innerThick, ch.innerLen, col, ot);
                    Bar(cx - off - ch.innerLen, cy - ch.innerThick / 2f, ch.innerLen, ch.innerThick, col, ot);
                    Bar(cx + off, cy - ch.innerThick / 2f, ch.innerLen, ch.innerThick, col, ot);
                }
                if (ch.outerOn)
                {
                    float off = ch.outerOffset + moveSpread + fireSpread;
                    Bar(cx - ch.outerThick / 2f, cy - off - ch.outerLen, ch.outerThick, ch.outerLen, col, ot);
                    Bar(cx - ch.outerThick / 2f, cy + off, ch.outerThick, ch.outerLen, col, ot);
                    Bar(cx - off - ch.outerLen, cy - ch.outerThick / 2f, ch.outerLen, ch.outerThick, col, ot);
                    Bar(cx + off, cy - ch.outerThick / 2f, ch.outerLen, ch.outerThick, col, ot);
                }
            }
            else
            {
                GUI.Label(new Rect(cx - 250, cy + 60, 500, 36), "Click to lock mouse (LMB) — Esc for settings", hintStyle);
            }

            // HP bottom-left
            GUI.DrawTexture(new Rect(40, Screen.height - 60, 220, 20), black);
            GUI.DrawTexture(new Rect(42, Screen.height - 58, 216, 16), hpGreen);
            GUI.Label(new Rect(40, Screen.height - 88, 220, 26), "100 HP", med);

            // ammo bottom-right
            GUI.Label(new Rect(Screen.width - 340, Screen.height - 100, 300, 50),
                ammoMag + " / " + ammoReserve, big);
            GUI.Label(new Rect(Screen.width - 340, Screen.height - 140, 300, 24),
                "ASSAULT RIFLE  [1/2/3]", rightStyle);
            GUI.Label(new Rect(Screen.width - 340, Screen.height - 168, 300, 26), skinName, skinStyle);

            // timer top-center
            float t = Mathf.Max(matchT, 0);
            GUI.Label(new Rect(cx - 100, 16, 200, 48),
                $"{Mathf.FloorToInt(t / 60)}:{Mathf.FloorToInt(t % 60):D2}", timerStyle);

            // kill feed top-right
            for (int i = 0; i < feed.Length; i++)
                if (!string.IsNullOrEmpty(feed[i]))
                    GUI.Label(new Rect(Screen.width - 450, 70 + i * 30, 420, 26), feed[i], feedStyle);

            // title top-left
            GUI.Label(new Rect(16, 12, 560, 28), "VANTA-Unity Showcase (Valorant-style, placeholder art)", small);
        }
    }
}
