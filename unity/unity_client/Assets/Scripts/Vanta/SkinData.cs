using UnityEngine;

namespace Vanta
{
    public struct GunSkin
    {
        public string name;
        public Color body;
        public Color accent;
        public Color glow;
        public GunSkin(string name, Color body, Color accent, Color glow)
        {
            this.name = name;
            this.body = body;
            this.accent = accent;
            this.glow = glow;
        }
    }

    /// <summary>Original Valorant-style colorways (not Riot assets).</summary>
    public static class SkinData
    {
        public static readonly GunSkin[] Skins = new GunSkin[]
        {
            new GunSkin("Standard Issue",
                new Color(0.16f, 0.16f, 0.18f),
                new Color(0.95f, 0.75f, 0.20f),
                new Color(1.00f, 0.80f, 0.25f)),
            new GunSkin("Crimson Fang",
                new Color(0.28f, 0.05f, 0.07f),
                new Color(0.90f, 0.12f, 0.16f),
                new Color(1.00f, 0.15f, 0.20f)),
            new GunSkin("Glacier Veil",
                new Color(0.75f, 0.82f, 0.88f),
                new Color(0.20f, 0.60f, 0.90f),
                new Color(0.35f, 0.90f, 1.00f)),
        };
    }
}
