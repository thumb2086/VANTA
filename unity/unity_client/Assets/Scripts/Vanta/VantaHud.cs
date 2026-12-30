using UnityEngine;

namespace Vanta
{
    public class VantaHud : MonoBehaviour
    {
        public HitscanFire gun;

        void OnGUI()
        {
            float cx = Screen.width / 2.0f;
            float cy = Screen.height / 2.0f;
            GUI.Label(new Rect(cx - 8, cy - 8, 200, 20), "+");
            GUI.Label(new Rect(10, 10, 400, 20), "VANTA-Unity Showcase (placeholder art)");
            GUI.Label(new Rect(10, 30, 400, 20), "WASD move | Shift sprint | Space jump | Click fire");
            if (gun) GUI.Label(new Rect(10, 50, 400, 20), $"shots={gun.shots} hits={gun.hits}");
        }
    }
}
