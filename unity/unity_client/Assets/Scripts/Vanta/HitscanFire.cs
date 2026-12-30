using UnityEngine;

namespace Vanta
{
    public class HitscanFire : MonoBehaviour
    {
        public Transform muzzle;
        public Transform gunView;
        public Vector3 gunRestPos;
        public GunSkinApplier applier;
        public Light muzzleLight;
        public ParticleSystem flashPS;
        public ParticleSystem[] impactPool;
        public VantaHudUGUI hud;
        public FpsController fps;

        public float range = 100.0f;
        public float fireInterval = 0.125f;
        public int magSize = 25;
        public int mag = 25;
        public int reserve = 75;
        public float reloadTime = 1.6f;
        public int shots;
        public int hits;
        public int skinIndex;

        public LineRenderer tracer;
        public string SkinName => SkinData.Skins[skinIndex].name;

        float cooldown;
        float reloadT;
        int poolIdx;
        float tracerT;

        void Awake()
        {
            if (tracer)
            {
                tracer.positionCount = 2;
                tracer.enabled = false;
            }
            gunRestPos = gunView ? gunView.localPosition : Vector3.zero;
        }

        void Update()
        {
            cooldown -= Time.deltaTime;
            if (reloadT > 0)
            {
                reloadT -= Time.deltaTime;
                if (reloadT <= 0)
                {
                    int take = Mathf.Min(magSize - mag, reserve);
                    mag += take;
                    reserve -= take;
                    hud?.SetAmmo(mag, reserve);
                }
            }
            if (Input.GetMouseButton(0)) TryFire();
            if (Input.GetKeyDown(KeyCode.R)) StartReload();
            if (Input.GetKeyDown(KeyCode.Alpha1)) ApplySkin(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) ApplySkin(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) ApplySkin(2);
            if (tracer && tracer.enabled && VantaSettings.TracerOn)
            {
                tracerT -= Time.deltaTime;
                if (tracerT <= 0) tracer.enabled = false;
            }
            if (muzzleLight) muzzleLight.intensity = Mathf.Max(0f, muzzleLight.intensity - Time.deltaTime * 40f);
            if (gunView) gunView.localPosition = Vector3.Lerp(gunView.localPosition, gunRestPos, Time.deltaTime * 12f);
        }

        public void StartReload()
        {
            if (reloadT <= 0 && mag < magSize && reserve > 0)
            {
                reloadT = reloadTime;
                hud?.SetAmmo(mag, reserve);
            }
        }

        public void ApplySkin(int i)
        {
            skinIndex = ((i % SkinData.Skins.Length) + SkinData.Skins.Length) % SkinData.Skins.Length;
            var s = SkinData.Skins[skinIndex];
            applier?.ApplySkin(s);
            hud?.SetSkin(s.name);
            Debug.Log("VANTA_SKIN skin=" + s.name);
        }

        public bool SimFire() => TryFire();

        public bool TryFire()
        {
            if (cooldown > 0 || reloadT > 0) return false;
            if (mag <= 0) { StartReload(); return false; }
            cooldown = fireInterval;
            mag--;
            hud?.SetAmmo(mag, reserve);
            hud?.NotifyShot();

            shots++;
            Vector3 o = muzzle ? muzzle.position : transform.position;
            Vector3 d = muzzle ? muzzle.forward : transform.forward;
            Vector3 end = o + d * range;
            bool hit = false;
            if (Physics.Raycast(o, d, out RaycastHit h, range))
            {
                hit = true;
                hits++;
                end = h.point;
                PlayImpact(end, h.normal);
                if (h.collider.name.Contains("Bot") || (h.collider.transform.parent && h.collider.transform.parent.name.Contains("Bot")))
                    hud?.AddFeed("Hit " + (h.collider.transform.parent ? h.collider.transform.parent.name : h.collider.name));
            }
            if (tracer && VantaSettings.TracerOn)
            {
                tracer.SetPosition(0, o);
                tracer.SetPosition(1, end);
                tracer.enabled = true;
                tracerT = 0.06f;
            }
            if (muzzleLight && VantaSettings.ParticlesOn) muzzleLight.intensity = 2.0f;
            if (flashPS && VantaSettings.ParticlesOn) flashPS.Play();
            if (gunView) gunView.localPosition = gunRestPos + new Vector3(0, 0.012f, -0.07f);
            fps?.AddKick(2.0f);
            return hit;
        }

        void PlayImpact(Vector3 pos, Vector3 normal)
        {
            if (!VantaSettings.ParticlesOn) return;
            if (impactPool == null || impactPool.Length == 0) return;
            var ps = impactPool[poolIdx];
            poolIdx = (poolIdx + 1) % impactPool.Length;
            if (!ps) return;
            ps.transform.position = pos + normal * 0.05f;
            ps.Play();
        }
    }
}
