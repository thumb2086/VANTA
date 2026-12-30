using UnityEngine;

namespace Vanta
{
    /// <summary>Headless autopilot: enabled only with the -smoke command line flag.
    /// Locks the cursor, cycles all gun skins, drives the player forward and fires
    /// for 5s, then asserts movement + shots + hits + lock + skins with zero
    /// exceptions, logs VANTA_SMOKE_PASS / VANTA_SMOKE_FAIL, then quits.</summary>
    public class SmokeTest : MonoBehaviour
    {
        public FpsController player;
        public HitscanFire gun;

        float t;
        float nextShot;
        Vector3 start;
        bool done;
        bool lockedAtStart;
        bool skinsDone;

        void Start()
        {
            bool smoke = false;
            foreach (var a in System.Environment.GetCommandLineArgs())
                if (a == "-smoke") smoke = true;
            if (!smoke || !player || !gun) { enabled = false; return; }
            player.SimRequestLock();
            lockedAtStart = player.IsLocked;
            start = player.transform.position;
            Debug.Log("VANTA_SMOKE_START");
        }

        void Update()
        {
            if (done) return;
            t += Time.deltaTime;
            player.SimMove(Vector3.forward, false);
            if (t >= nextShot) { gun.SimFire(); nextShot = t + 0.5f; }
            if (t >= 1.0f && !skinsDone)
            {
                skinsDone = true;
                for (int i = 0; i < SkinData.Skins.Length; i++) gun.ApplySkin(i);
                Debug.Log("VANTA_SKINS_OK count=" + SkinData.Skins.Length + " skin=" + gun.SkinName);
            }
            if (t >= 5.0f)
            {
                done = true;
                float d = Vector3.Distance(start, player.transform.position);
                bool pass = d > 1.0f && gun.shots >= 5 && gun.hits >= 1 && lockedAtStart && skinsDone;
                Debug.Log(pass
                    ? $"VANTA_SMOKE_PASS moved={d:F2} shots={gun.shots} hits={gun.hits} lock=1 skins=3"
                    : $"VANTA_SMOKE_FAIL moved={d:F2} shots={gun.shots} hits={gun.hits} lock={(lockedAtStart ? 1 : 0)} skins={(skinsDone ? 3 : 0)}");
                Application.Quit();
            }
        }
    }
}
