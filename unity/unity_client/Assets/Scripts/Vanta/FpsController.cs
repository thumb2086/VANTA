using UnityEngine;

namespace Vanta
{
    [RequireComponent(typeof(CharacterController))]
    public class FpsController : MonoBehaviour
    {
        public float walkSpeed = 5.0f;
        public float sprintMult = 1.35f;
        public float jumpSpeed = 5.5f;
        public float gravity = -18.0f;
        public float lookSens = 2.2f;
        public Transform cameraMount;

        float pitch;
        float vy;
        float kick; // recoil pitch offset in degrees, decays to 0
        CharacterController cc;

        public bool IsLocked => Cursor.lockState == CursorLockMode.Locked;
        public Vector3 Velocity => cc ? cc.velocity : Vector3.zero;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
        }

        void Update()
        {
            if (Input.GetMouseButtonDown(0) && !IsLocked) SimRequestLock();
            var dir = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            SimMove(dir, Input.GetKey(KeyCode.LeftShift));
            if (IsLocked) SimLook(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
            if (Input.GetKeyDown(KeyCode.Space)) SimJump();
            if (kick > 0f)
            {
                kick = Mathf.Max(0f, kick - Time.deltaTime * 30f);
                ApplyCamera();
            }
        }

        public void SimRequestLock()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Debug.Log("VANTA_CURSOR_LOCKED=" + (IsLocked ? "1" : "0"));
        }

        public void SimReleaseLock()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void AddKick(float degrees)
        {
            kick = Mathf.Min(kick + degrees, 8f);
            ApplyCamera();
        }

        public void SimMove(Vector3 localDir, bool sprint = false)
        {
            float sp = walkSpeed * (sprint ? sprintMult : 1.0f);
            Vector3 w = transform.TransformDirection(localDir.normalized) * sp;
            vy += gravity * Time.deltaTime;
            if (cc.isGrounded && vy < 0) vy = -1.0f;
            w.y = vy;
            cc.Move(w * Time.deltaTime);
        }

        public void SimLook(float yawDelta, float pitchDelta)
        {
            float s = lookSens * VantaSettings.Sensitivity;
            transform.Rotate(0, yawDelta * s, 0);
            pitch = Mathf.Clamp(pitch - pitchDelta * s, -85.0f, 85.0f);
            ApplyCamera();
        }

        void ApplyCamera()
        {
            if (cameraMount) cameraMount.localEulerAngles = new Vector3(pitch + kick, 0, 0);
        }

        public void SimJump()
        {
            if (cc.isGrounded) vy = jumpSpeed;
        }
    }
}
