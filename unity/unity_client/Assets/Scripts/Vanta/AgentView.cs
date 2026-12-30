using UnityEngine;

namespace Vanta
{
    /// <summary>Segmented placeholder agent (~15 parts): pelvis, torso, chest
    /// trim, head, visor, shoulder pads, arms, legs, boots, sidearm.
    /// Original Valorant-style proportions. NOT final art.</summary>
    public static class AgentView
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

        static void Part(GameObject parent, string name, PrimitiveType type,
            Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().material = mat;
        }

        public static GameObject Build(string name, Vector3 pos, Color primary, Color accent)
        {
            var root = new GameObject(name);
            root.transform.position = pos;

            var primaryMat = Mat(primary, false);
            var accentMat = Mat(accent, true);
            var skinMat = Mat(new Color(1.0f, 0.8f, 0.65f), false);
            var darkMat = Mat(new Color(0.1f, 0.1f, 0.12f), false);

            Part(root, "Pelvis", PrimitiveType.Cube,
                new Vector3(0, 0.95f, 0), new Vector3(0.34f, 0.2f, 0.22f), darkMat);
            Part(root, "Torso", PrimitiveType.Cube,
                new Vector3(0, 1.3f, 0), new Vector3(0.42f, 0.5f, 0.26f), primaryMat);
            Part(root, "ChestTrim", PrimitiveType.Cube,
                new Vector3(0, 1.44f, 0), new Vector3(0.44f, 0.1f, 0.28f), accentMat);
            Part(root, "Head", PrimitiveType.Sphere,
                new Vector3(0, 1.82f, 0), Vector3.one * 0.4f, skinMat);
            Part(root, "Visor", PrimitiveType.Cube,
                new Vector3(0, 1.82f, 0.17f), new Vector3(0.28f, 0.09f, 0.06f), accentMat);
            Part(root, "Pad_L", PrimitiveType.Sphere,
                new Vector3(-0.3f, 1.5f, 0), Vector3.one * 0.2f, primaryMat);
            Part(root, "Pad_R", PrimitiveType.Sphere,
                new Vector3(0.3f, 1.5f, 0), Vector3.one * 0.2f, primaryMat);
            Part(root, "ArmUL", PrimitiveType.Cube,
                new Vector3(-0.3f, 1.28f, 0), new Vector3(0.12f, 0.3f, 0.12f), primaryMat);
            Part(root, "ArmUR", PrimitiveType.Cube,
                new Vector3(0.3f, 1.28f, 0), new Vector3(0.12f, 0.3f, 0.12f), primaryMat);
            Part(root, "ArmFL", PrimitiveType.Cube,
                new Vector3(-0.3f, 1.0f, 0), new Vector3(0.1f, 0.28f, 0.1f), skinMat);
            Part(root, "ArmFR", PrimitiveType.Cube,
                new Vector3(0.3f, 1.0f, 0), new Vector3(0.1f, 0.28f, 0.1f), skinMat);
            Part(root, "LegUL", PrimitiveType.Cube,
                new Vector3(-0.12f, 0.68f, 0), new Vector3(0.15f, 0.4f, 0.15f), darkMat);
            Part(root, "LegUR", PrimitiveType.Cube,
                new Vector3(0.12f, 0.68f, 0), new Vector3(0.15f, 0.4f, 0.15f), darkMat);
            Part(root, "LegLL", PrimitiveType.Cube,
                new Vector3(-0.12f, 0.28f, 0), new Vector3(0.13f, 0.4f, 0.13f), darkMat);
            Part(root, "LegLR", PrimitiveType.Cube,
                new Vector3(0.12f, 0.28f, 0), new Vector3(0.13f, 0.4f, 0.13f), darkMat);
            Part(root, "Boot_L", PrimitiveType.Cube,
                new Vector3(-0.12f, 0.06f, 0.04f), new Vector3(0.15f, 0.12f, 0.28f), darkMat);
            Part(root, "Boot_R", PrimitiveType.Cube,
                new Vector3(0.12f, 0.06f, 0.04f), new Vector3(0.15f, 0.12f, 0.28f), darkMat);
            Part(root, "Sidearm", PrimitiveType.Cube,
                new Vector3(0.34f, 1.1f, 0.25f), new Vector3(0.1f, 0.16f, 0.5f), darkMat);

            return root;
        }
    }
}
