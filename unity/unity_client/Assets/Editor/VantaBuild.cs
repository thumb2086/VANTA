using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Vanta.Editor
{
    public static class VantaBuild
    {
        static Material BakedMat(Color c, bool emissive)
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

        static ParticleSystem BuildBurstFX(string name, Color color, float speed, float size, float lifetime, int count)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = lifetime;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.maxParticles = 128;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.enabled = true;
            em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, count) });
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.08f;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.material = BakedMat(color, true);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        static void AddSiteLabel(string name, string text, Vector3 pos)
        {
            var g = new GameObject(name);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0, 180, 0);
            var t = g.AddComponent<TextMesh>();
            t.text = text;
            t.fontSize = 100;
            t.characterSize = 0.12f;
            t.anchor = TextAnchor.MiddleCenter;
            t.color = Color.white;
        }

        [MenuItem("Vanta/Build Showcase")]
        public static void BuildShowcase()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            int walls = MapBuilder.BuildFromData(null);
            AddSiteLabel("SiteLabel_A", "A", new Vector3(9, 3.2f, 13));
            AddSiteLabel("SiteLabel_B", "B", new Vector3(-9, 3.2f, 13));

            // Player (segmented placeholder agent, attacker spawn #2, facing +Z)
            var s = MapData.AttackerSpawns[2];
            var player = AgentView.Build("Player", new Vector3(s.x, 0, s.z), AgentSpec.Primary, AgentSpec.Accent);
            player.layer = 2; // Ignore Raycast: own body never blocks own shots
            foreach (Transform c in player.GetComponentsInChildren<Transform>())
                c.gameObject.layer = 2;
            player.AddComponent<CharacterController>();
            var fps = player.AddComponent<FpsController>();

            var camGO = new GameObject("PlayerCamera");
            camGO.transform.SetParent(player.transform, false);
            camGO.transform.localPosition = new Vector3(0, 1.6f, 0);
            camGO.tag = "MainCamera";
            camGO.AddComponent<Camera>();
            fps.cameraMount = camGO.transform;

            // Rifle viewmodel + muzzle
            Transform muzzleTip;
            var gunGO = GunView.Build(camGO.transform, SkinData.Skins[0], out muzzleTip);
            var fire = camGO.AddComponent<HitscanFire>();
            fire.muzzle = muzzleTip;
            fire.gunView = gunGO.transform;
            fire.applier = gunGO.GetComponent<GunSkinApplier>();
            fire.fps = fps;

            // Muzzle flash light + burst (baked, no runtime Shader.Find)
            var flashGO = new GameObject("MuzzleFlashLight");
            flashGO.transform.SetParent(camGO.transform, false);
            flashGO.transform.localPosition = muzzleTip.localPosition;
            var flashLight = flashGO.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(1f, 0.7f, 0.3f);
            flashLight.intensity = 0f;
            flashLight.range = 6f;
            fire.muzzleLight = flashLight;
            // Slimmed so the flash never covers the sightline (user feedback).
            var flashPS = BuildBurstFX("MuzzleFlashPS", new Color(1f, 0.75f, 0.3f), 5f, 0.1f, 0.09f, 6);
            flashPS.transform.SetParent(camGO.transform, false);
            flashPS.transform.localPosition = muzzleTip.localPosition;
            fire.flashPS = flashPS;

            // Impact spark pool (baked)
            fire.impactPool = new ParticleSystem[4];
            for (int i = 0; i < fire.impactPool.Length; i++)
                fire.impactPool[i] = BuildBurstFX("ImpactPS" + i, new Color(1f, 0.9f, 0.5f), 6f, 0.06f, 0.22f, 8);

            // Tracer (baked)
            var tracerGO = new GameObject("Tracer");
            tracerGO.transform.SetParent(camGO.transform, false);
            var tracer = tracerGO.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.012f;
            tracer.endWidth = 0.012f;
            tracer.material = BakedMat(Color.yellow, true);
            tracer.enabled = false;
            fire.tracer = tracer;

            // 4 defender bots on defender spawns, facing the player (-Z)
            var def = new Color(0.85f, 0.25f, 0.25f);
            for (int i = 0; i < 4; i++)
            {
                var ds = MapData.DefenderSpawns[i];
                var b = AgentView.Build("Bot_D" + i, new Vector3(ds.x, 0, ds.z), def, Color.black);
                b.transform.rotation = Quaternion.Euler(0, 180, 0);
            }

            // UGUI HUD
            var hud = new GameObject("HUD").AddComponent<VantaHudUGUI>();
            hud.Setup(fire, fps);
            fire.hud = hud;

            // Settings menu (Esc). Loads + applies saved prefs in Awake.
            new GameObject("SettingsMenu").AddComponent<SettingsMenu>();

            var sm = new GameObject("SmokeTest").AddComponent<SmokeTest>();
            sm.player = fps;
            sm.gun = fire;

            var sun = new GameObject("Sun");
            sun.AddComponent<Light>().type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);

            const string path = "Assets/Scenes/Showcase.unity";
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };

            Debug.Log($"VANTA_BUILD_PASS walls={walls} bots=4 agent={AgentSpec.Codename} skins={SkinData.Skins.Length} settings=1");
        }
    }
}
