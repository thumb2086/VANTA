using UnityEngine;

namespace Vanta
{
    public static class MapBuilder
    {
        static Material Mat(Color c)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            return m;
        }

        static Color ColorFor(string material)
        {
            switch (material)
            {
                case "concrete": return new Color(0.55f, 0.55f, 0.58f);
                case "wood": return new Color(0.6f, 0.42f, 0.25f);
                default: return new Color(0.15f, 0.15f, 0.18f); // unbreakable + unknown
            }
        }

        public static int BuildFromData(Transform parent)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4, 1, 4); // 40x40m
            ground.GetComponent<Renderer>().material = Mat(new Color(0.25f, 0.35f, 0.25f));
            if (parent) ground.transform.SetParent(parent, true);

            int n = 0;
            foreach (var w in MapData.Walls)
            {
                Vector3 size = w.max - w.min;
                Vector3 center = (w.min + w.max) * 0.5f;
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = $"Wall_{n}_{w.material}";
                box.transform.position = new Vector3(center.x, size.y * 0.5f, center.z);
                box.transform.localScale = new Vector3(Mathf.Max(size.x, 0.1f), Mathf.Max(size.y, 0.1f), Mathf.Max(size.z, 0.1f));
                box.GetComponent<Renderer>().material = Mat(ColorFor(w.material));
                if (parent) box.transform.SetParent(parent, true);
                n++;
            }

            foreach (var s in MapData.Sites)
            {
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = $"Site_{s.name}";
                disc.transform.position = new Vector3(s.center.x, 0.03f, s.center.z);
                disc.transform.localScale = new Vector3(s.radius, 0.03f, s.radius);
                disc.GetComponent<Renderer>().material = Mat(s.name == "A" ? Color.green : new Color(1.0f, 0.55f, 0.1f));
                var col = disc.GetComponent<Collider>();
                if (col) Object.DestroyImmediate(col); // marker only, no collision
                if (parent) disc.transform.SetParent(parent, true);
            }

            return n;
        }
    }
}
