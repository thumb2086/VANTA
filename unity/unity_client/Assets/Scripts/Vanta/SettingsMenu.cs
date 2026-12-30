using UnityEngine;

namespace Vanta
{
    /// <summary>Valorant-style settings menu (IMGUI, original implementation):
    /// General (effects toggles) / Controls (sensitivity) / Crosshair (full
    /// parameter set mirroring the well-known menu) / Video (quality) / Audio.
    /// Esc toggles; persisted via VantaSettings.</summary>
    public class SettingsMenu : MonoBehaviour
    {
        public bool open;

        string[] tabs = { "General", "Controls", "Crosshair", "Video", "Audio" };
        int tab;
        bool wasLocked;
        float openTime;

        GUIStyle titleStyle;
        GUIStyle tabStyle;
        GUIStyle labelStyle;

        void Awake()
        {
            VantaSettings.Load();
            VantaSettings.ApplyRuntime();
        }

        void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, normal = { textColor = Color.white } };
            tabStyle = new GUIStyle(GUI.skin.button) { fontSize = 20 };
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, normal = { textColor = Color.white } };
        }

        void Update()
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            // Esc is consumed by the engine to unlock; opening on lock-loss
            // covers that case, direct Esc key covers the rest.
            if (Input.GetKeyDown(KeyCode.Escape)) Toggle();
            else if (!open && wasLocked && !locked && Time.timeSinceLevelLoad > 2f) Toggle();
            wasLocked = locked;
            if (open && !locked) { Cursor.visible = true; }
        }

        public void Toggle()
        {
            open = !open;
            openTime = Time.timeSinceLevelLoad;
            if (open)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            VantaSettings.Save();
        }

        void Slider(string label, ref float v, float min, float max, float step)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label + ": " + v.ToString("0.0"), labelStyle, GUILayout.Width(320));
            float nv = GUILayout.HorizontalSlider(v, min, max, GUILayout.Width(300));
            v = Mathf.Round(nv / step) * step;
            GUILayout.EndHorizontal();
        }

        void IntSlider(string label, ref int v, int min, int max)
        {
            float f = v;
            Slider(label, ref f, min, max, 1f);
            v = Mathf.RoundToInt(f);
        }

        void ToggleRow(string label, ref bool v)
        {
            v = GUILayout.Toggle(v, " " + label, GUILayout.Height(30));
        }

        void OnGUI()
        {
            if (!open) return;
            EnsureStyles();

            float w = 940, h = 640;
            Rect r = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
            GUI.Box(r, "");
            GUILayout.BeginArea(new Rect(r.x + 24, r.y + 16, w - 48, h - 32));

            GUILayout.Label("SETTINGS", titleStyle);
            GUILayout.Space(8);
            int nt = GUILayout.SelectionGrid(tab, tabs, tabs.Length, tabStyle, GUILayout.Height(40));
            if (nt != tab) { tab = nt; VantaSettings.Save(); }
            GUILayout.Space(12);

            var c = VantaSettings.Ch;
            switch (tab)
            {
                case 0: // General
                    {
                        bool p = VantaSettings.ParticlesOn, t = VantaSettings.TracerOn;
                        ToggleRow("Particles (muzzle flash / impact sparks)", ref p);
                        ToggleRow("Bullet tracers", ref t);
                        if (p != VantaSettings.ParticlesOn || t != VantaSettings.TracerOn)
                        {
                            VantaSettings.ParticlesOn = p;
                            VantaSettings.TracerOn = t;
                            VantaSettings.Save();
                        }
                        GUILayout.Label("Lower particle counts and a fast fade keep the sightline clear.", labelStyle);
                        break;
                    }
                case 1: // Controls
                    {
                        float s = VantaSettings.Sensitivity;
                        Slider("Mouse sensitivity", ref s, 0.1f, 5f, 0.1f);
                        if (!Mathf.Approximately(s, VantaSettings.Sensitivity))
                        {
                            VantaSettings.Sensitivity = s;
                            VantaSettings.Save();
                        }
                        GUILayout.Label("WASD move | Shift sprint | Space jump | LMB fire | R reload | 1/2/3 skins | Esc menu", labelStyle);
                        break;
                    }
                case 2: // Crosshair
                    {
                        GUILayout.Label("Color", labelStyle);
                        GUILayout.BeginHorizontal();
                        for (int i = 0; i < VantaSettings.CrosshairColors.Length; i++)
                        {
                            var old = GUI.backgroundColor;
                            GUI.backgroundColor = VantaSettings.CrosshairColors[i];
                            if (GUILayout.Button(i == c.colorIdx ? "[x]" : " ", GUILayout.Width(64), GUILayout.Height(30)))
                            {
                                c.colorIdx = i;
                                VantaSettings.Ch = c;
                                VantaSettings.Save();
                            }
                            GUI.backgroundColor = old;
                        }
                        GUILayout.EndHorizontal();
                        bool b = c.outlines; ToggleRow("Outlines", ref b); c.outlines = b;
                        if (b) IntSlider("Outline thickness", ref c.outlineThick, 1, 3);
                        bool d = c.centerDot; ToggleRow("Center dot", ref d); c.centerDot = d;
                        if (d) IntSlider("Dot size", ref c.dotSize, 1, 4);
                        bool io = c.innerOn; ToggleRow("Inner lines", ref io); c.innerOn = io;
                        if (io)
                        {
                            IntSlider("Inner length", ref c.innerLen, 2, 20);
                            IntSlider("Inner thickness", ref c.innerThick, 1, 6);
                            IntSlider("Inner offset", ref c.innerOffset, 0, 20);
                        }
                        {
                            float m = c.moveErr, f2 = c.fireErr;
                            Slider("Movement error", ref m, 0f, 2f, 0.1f);
                            Slider("Firing error", ref f2, 0f, 2f, 0.1f);
                            c.moveErr = m; c.fireErr = f2;
                        }
                        bool oo = c.outerOn; ToggleRow("Outer lines", ref oo); c.outerOn = oo;
                        if (oo)
                        {
                            IntSlider("Outer length", ref c.outerLen, 2, 20);
                            IntSlider("Outer thickness", ref c.outerThick, 1, 6);
                            IntSlider("Outer offset", ref c.outerOffset, 0, 20);
                        }
                        bool fade = c.fadeWithFire; ToggleRow("Fade crosshair with firing error", ref fade); c.fadeWithFire = fade;
                        VantaSettings.Ch = c;
                        VantaSettings.Save();
                        break;
                    }
                case 3: // Video
                    {
                        string[] names = QualitySettings.names;
                        int q = GUILayout.SelectionGrid(Mathf.Clamp(VantaSettings.Quality, 0, names.Length - 1), names, names.Length, GUILayout.Height(36));
                        if (q != VantaSettings.Quality)
                        {
                            VantaSettings.Quality = q;
                            VantaSettings.ApplyRuntime();
                            VantaSettings.Save();
                        }
                        break;
                    }
                case 4: // Audio
                    {
                        float v = VantaSettings.Volume;
                        Slider("Master volume", ref v, 0f, 1f, 0.05f);
                        if (!Mathf.Approximately(v, VantaSettings.Volume))
                        {
                            VantaSettings.Volume = v;
                            VantaSettings.ApplyRuntime();
                            VantaSettings.Save();
                        }
                        break;
                    }
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close (Esc) — click game to re-lock mouse", GUILayout.Height(40))) Toggle();
            GUILayout.EndArea();
        }
    }
}
