using UnityEngine;

namespace Vanta
{
    /// <summary>All tunable player-facing settings. Persisted via PlayerPrefs,
    /// applied live. Original implementation, Valorant-style categories.</summary>
    public static class VantaSettings
    {
        public static float Sensitivity = 1.0f;   // 0.1 - 5.0
        public static float Volume = 0.8f;        // 0 - 1
        public static int Quality = 2;            // index into QualitySettings.names
        public static bool ParticlesOn = true;
        public static bool TracerOn = true;

        public static readonly Color[] CrosshairColors = new Color[]
        {
            new Color(0.2f, 1f, 0.5f),   // green
            new Color(1f, 0.85f, 0.2f),  // yellow
            new Color(0.25f, 0.9f, 1f),  // cyan
            new Color(1f, 0.25f, 0.3f),  // red
            Color.white,                 // white
            new Color(1f, 0.45f, 0.85f), // pink
        };

        public struct Crosshair
        {
            public int colorIdx;
            public bool outlines;
            public int outlineThick;   // px
            public bool centerDot;
            public int dotSize;        // px
            public bool innerOn;
            public int innerLen;       // px
            public int innerThick;     // px
            public int innerOffset;    // px
            public float moveErr;      // 0 - 2
            public float fireErr;      // 0 - 2
            public bool outerOn;
            public int outerLen;
            public int outerThick;
            public int outerOffset;
            public bool fadeWithFire;
        }

        public static Crosshair Ch;

        static int GetInt(string k, int d) => PlayerPrefs.GetInt(k, d);
        static float GetFloat(string k, float d) => PlayerPrefs.GetFloat(k, d);

        public static void SetDefaults()
        {
            Sensitivity = 1.0f;
            Volume = 0.8f;
            Quality = 2;
            ParticlesOn = true;
            TracerOn = true;
            Ch = new Crosshair
            {
                colorIdx = 0, outlines = true, outlineThick = 1,
                centerDot = false, dotSize = 2,
                innerOn = true, innerLen = 8, innerThick = 2, innerOffset = 4,
                moveErr = 1.0f, fireErr = 1.0f,
                outerOn = false, outerLen = 4, outerThick = 2, outerOffset = 10,
                fadeWithFire = true,
            };
        }

        public static void Load()
        {
            SetDefaults();
            Sensitivity = GetFloat("vanta_sens", Sensitivity);
            Volume = GetFloat("vanta_vol", Volume);
            Quality = GetInt("vanta_quality", Quality);
            ParticlesOn = GetInt("vanta_particles", 1) == 1;
            TracerOn = GetInt("vanta_tracer", 1) == 1;
            var c = Ch;
            c.colorIdx = Mathf.Clamp(GetInt("vanta_ch_color", c.colorIdx), 0, CrosshairColors.Length - 1);
            c.outlines = GetInt("vanta_ch_outlines", 1) == 1;
            c.outlineThick = GetInt("vanta_ch_outlineThick", c.outlineThick);
            c.centerDot = GetInt("vanta_ch_dot", 0) == 1;
            c.dotSize = GetInt("vanta_ch_dotSize", c.dotSize);
            c.innerOn = GetInt("vanta_ch_innerOn", 1) == 1;
            c.innerLen = GetInt("vanta_ch_innerLen", c.innerLen);
            c.innerThick = GetInt("vanta_ch_innerThick", c.innerThick);
            c.innerOffset = GetInt("vanta_ch_innerOffset", c.innerOffset);
            c.moveErr = GetFloat("vanta_ch_moveErr", c.moveErr);
            c.fireErr = GetFloat("vanta_ch_fireErr", c.fireErr);
            c.outerOn = GetInt("vanta_ch_outerOn", 0) == 1;
            c.outerLen = GetInt("vanta_ch_outerLen", c.outerLen);
            c.outerThick = GetInt("vanta_ch_outerThick", c.outerThick);
            c.outerOffset = GetInt("vanta_ch_outerOffset", c.outerOffset);
            c.fadeWithFire = GetInt("vanta_ch_fade", 1) == 1;
            Ch = c;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("vanta_sens", Sensitivity);
            PlayerPrefs.SetFloat("vanta_vol", Volume);
            PlayerPrefs.SetInt("vanta_quality", Quality);
            PlayerPrefs.SetInt("vanta_particles", ParticlesOn ? 1 : 0);
            PlayerPrefs.SetInt("vanta_tracer", TracerOn ? 1 : 0);
            var c = Ch;
            PlayerPrefs.SetInt("vanta_ch_color", c.colorIdx);
            PlayerPrefs.SetInt("vanta_ch_outlines", c.outlines ? 1 : 0);
            PlayerPrefs.SetInt("vanta_ch_outlineThick", c.outlineThick);
            PlayerPrefs.SetInt("vanta_ch_dot", c.centerDot ? 1 : 0);
            PlayerPrefs.SetInt("vanta_ch_dotSize", c.dotSize);
            PlayerPrefs.SetInt("vanta_ch_innerOn", c.innerOn ? 1 : 0);
            PlayerPrefs.SetInt("vanta_ch_innerLen", c.innerLen);
            PlayerPrefs.SetInt("vanta_ch_innerThick", c.innerThick);
            PlayerPrefs.SetInt("vanta_ch_innerOffset", c.innerOffset);
            PlayerPrefs.SetFloat("vanta_ch_moveErr", c.moveErr);
            PlayerPrefs.SetFloat("vanta_ch_fireErr", c.fireErr);
            PlayerPrefs.SetInt("vanta_ch_outerOn", c.outerOn ? 1 : 0);
            PlayerPrefs.SetInt("vanta_ch_outerLen", c.outerLen);
            PlayerPrefs.SetInt("vanta_ch_outerThick", c.outerThick);
            PlayerPrefs.SetInt("vanta_ch_outerOffset", c.outerOffset);
            PlayerPrefs.SetInt("vanta_ch_fade", c.fadeWithFire ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void ApplyRuntime()
        {
            AudioListener.volume = Mathf.Clamp01(Volume);
            int q = Mathf.Clamp(Quality, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            if (QualitySettings.GetQualityLevel() != q) QualitySettings.SetQualityLevel(q, true);
        }
    }
}
