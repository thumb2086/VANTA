using System.Collections.Generic;
using UnityEngine;

namespace Vanta
{
    /// <summary>Holds the repaintable renderers of one gun instance.
    /// Part lists are re-collected in Awake (readonly fields are not
    /// serialized, so scene reloads would otherwise lose them).</summary>
    public class GunSkinApplier : MonoBehaviour
    {
        static readonly string[] BodyNames =
            { "Receiver", "TopRail", "Barrel", "Handguard", "Stock", "Magazine" };
        static readonly string[] AccentNames = { "AccentStripe", "MuzzleTip" };

        public readonly List<Renderer> bodyParts = new List<Renderer>();
        public readonly List<Renderer> accentParts = new List<Renderer>();
        public string skinName = "";

        void Awake()
        {
            bodyParts.Clear();
            accentParts.Clear();
            foreach (Transform c in transform)
            {
                var r = c.GetComponent<Renderer>();
                if (!r) continue;
                if (System.Array.IndexOf(BodyNames, c.name) >= 0) bodyParts.Add(r);
                else if (System.Array.IndexOf(AccentNames, c.name) >= 0) accentParts.Add(r);
            }
        }

        public void ApplySkin(GunSkin s)
        {
            skinName = s.name;
            foreach (var r in bodyParts)
                if (r) r.material.color = s.body;
            foreach (var r in accentParts)
            {
                if (!r) continue;
                var m = r.material;
                m.color = s.accent;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", s.glow);
            }
        }
    }

    /// <summary>Original Valorant-style rifle viewmodel, assembled from
    /// boxes/cylinders in camera space. No external meshes.</summary>
    public static class GunView
    {
        static Material Mat(Color c, bool emissive)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c);
            }
            return m;
        }

        static GameObject Part(GameObject parent, string name, PrimitiveType type,
            Vector3 pos, Vector3 scale, Vector3 euler, Material mat, List<Renderer> bucket)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.transform.localEulerAngles = euler;
            g.GetComponent<Renderer>().material = mat;
            var col = g.GetComponent<Collider>();
            if (col) Object.DestroyImmediate(col); // viewmodel never blocks rays
            if (bucket != null) bucket.Add(g.GetComponent<Renderer>());
            return g;
        }

        /// <summary>Builds the rifle under the camera. Outputs the muzzle tip
        /// transform and the skin applier via out params on the applier.</summary>
        public static GameObject Build(Transform camera, GunSkin skin, out Transform muzzleTip)
        {
            var root = new GameObject("GunView");
            root.transform.SetParent(camera, false);
            root.transform.localPosition = new Vector3(0.28f, -0.26f, 0.55f);
            root.transform.localEulerAngles = new Vector3(0, -4, 0);
            var applier = root.AddComponent<GunSkinApplier>();

            var bodyMat = Mat(skin.body, false);
            var darkMat = Mat(new Color(0.07f, 0.07f, 0.09f), false);
            var accentMat = Mat(skin.accent, true);
            accentMat.SetColor("_EmissionColor", skin.glow);

            Part(root, "Receiver", PrimitiveType.Cube,
                new Vector3(0, 0, 0), new Vector3(0.09f, 0.13f, 0.5f), Vector3.zero, bodyMat, applier.bodyParts);
            Part(root, "TopRail", PrimitiveType.Cube,
                new Vector3(0, 0.08f, 0.02f), new Vector3(0.05f, 0.03f, 0.45f), Vector3.zero, bodyMat, applier.bodyParts);
            var barrel = Part(root, "Barrel", PrimitiveType.Cylinder,
                new Vector3(0, 0.015f, 0.4f), new Vector3(0.044f, 0.4f, 0.044f), new Vector3(90, 0, 0), bodyMat, applier.bodyParts);
            barrel.name = "Barrel";
            Part(root, "Handguard", PrimitiveType.Cube,
                new Vector3(0, -0.005f, 0.28f), new Vector3(0.085f, 0.1f, 0.32f), Vector3.zero, bodyMat, applier.bodyParts);
            Part(root, "Stock", PrimitiveType.Cube,
                new Vector3(0, -0.03f, -0.36f), new Vector3(0.08f, 0.13f, 0.28f), Vector3.zero, bodyMat, applier.bodyParts);
            Part(root, "Grip", PrimitiveType.Cube,
                new Vector3(0, -0.13f, -0.1f), new Vector3(0.07f, 0.17f, 0.09f), new Vector3(18, 0, 0), darkMat, null);
            Part(root, "Magazine", PrimitiveType.Cube,
                new Vector3(0, -0.14f, 0.1f), new Vector3(0.06f, 0.2f, 0.11f), new Vector3(-10, 0, 0), bodyMat, applier.bodyParts);
            Part(root, "RearSight", PrimitiveType.Cube,
                new Vector3(0, 0.095f, -0.18f), new Vector3(0.07f, 0.05f, 0.05f), Vector3.zero, darkMat, null);
            Part(root, "FrontSight", PrimitiveType.Cube,
                new Vector3(0, 0.09f, 0.3f), new Vector3(0.025f, 0.07f, 0.025f), Vector3.zero, darkMat, null);
            Part(root, "AccentStripe", PrimitiveType.Cube,
                new Vector3(0, 0.035f, 0.02f), new Vector3(0.095f, 0.025f, 0.42f), Vector3.zero, accentMat, applier.accentParts);
            Part(root, "MuzzleBrake", PrimitiveType.Cylinder,
                new Vector3(0, 0.015f, 0.58f), new Vector3(0.07f, 0.1f, 0.07f), new Vector3(90, 0, 0), darkMat, null);
            Part(root, "MuzzleTip", PrimitiveType.Cylinder,
                new Vector3(0, 0.015f, 0.62f), new Vector3(0.056f, 0.04f, 0.056f), new Vector3(90, 0, 0), accentMat, applier.accentParts);

            var tip = new GameObject("MuzzleTipRef");
            tip.transform.SetParent(root.transform, false);
            tip.transform.localPosition = new Vector3(0, 0.015f, 0.66f);
            muzzleTip = tip.transform;

            applier.skinName = skin.name;
            return root;
        }
    }
}
