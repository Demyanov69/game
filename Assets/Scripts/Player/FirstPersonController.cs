using UnityEngine;

namespace EchoIslands
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public float walkSpeed=4.65f;
        public float jumpHeight=1.08f;
        public float gravity=-26f;
        public float lookSensitivity=2.2f;
        public Transform cameraPivot;
        public const float DungeonSpeed = 5.65f;
        public const float DungeonJumpHeight = 1.27f;
        public const float DungeonGravity = -25f;
        bool dungeonMovement;
        public void SetDungeonMovement(bool active) => dungeonMovement = active;
        CharacterController cc;
        float pitch,verticalSpeed,slipUntil;
        float coyoteTimer;
        Collider lastSurface;
        bool charged, boosted;
        float lostFootingUntil;
        float stride, airTime;
        bool rightFoot;
        void Footfalls(bool grounded, Vector3 motion)
        {
            if (!grounded)
            {
                airTime += Time.deltaTime;
                return;
            }
            if (airTime > .18f && verticalSpeed < -3.2f)
            {
                EchoSound.Play(Cue.Land,Mathf.Clamp(-verticalSpeed*.062f,.24f,.72f));
                stride = 0f;
            }
            airTime = 0f;
            if (Time.time<slipUntil) return;
            stride += motion.magnitude*Time.deltaTime;
            if (stride < 2.12f) return;
            stride %= 2.12f;
            rightFoot = !rightFoot;
            EchoSound.Play(dungeonMovement ? Cue.Stone : Cue.Grass,.33f,rightFoot ? 1.06f : .93f);
        }

        // A failing pane cannot be used as a springboard with a buffered jump.
        public void LoseFooting(float duration)
        {
            lostFootingUntil = Time.time + duration;
            jumpBufferTimer = coyoteTimer = 0f;
        }

        public bool OnSpring => charged && coyoteTimer > 0f;
        float jumpBufferTimer;
        const float CoyoteSeconds = .10f;
        const float JumpBufferSeconds = .12f;
        Vector3 momentum;
        bool locked=true;
        CapsuleCollider wallSensor;
        const float Skin = .025f;

        // A rotated capsule sweep uses the same feet, radius and head on every face.
        // Its trigger companion keeps the player's interactions live off the floor.
        void EnableWallSensor(bool active)
        {
            if (active && wallSensor == null)
            {
                var sensor = new GameObject("Oriented player capsule");
                sensor.transform.SetParent(transform, false);
                wallSensor = sensor.AddComponent<CapsuleCollider>();
                wallSensor.center = cc.center;
                wallSensor.height = cc.height;
                wallSensor.radius = cc.radius;
                wallSensor.isTrigger = true;
                var body = sensor.AddComponent<Rigidbody>();
                body.useGravity = false;
                body.isKinematic = true;
            }
            if (wallSensor != null) wallSensor.gameObject.SetActive(active);
        }

        bool CastBody(Vector3 direction, float length, out RaycastHit hit)
        {
            Vector3 center = transform.TransformPoint(cc.center);
            Vector3 axis = transform.up * (cc.height * .5f - cc.radius);
            return Physics.CapsuleCast(center - axis, center + axis, cc.radius - Skin,
                direction, out hit, length, ~0, QueryTriggerInteraction.Ignore);
        }

        void MoveOnFace(Vector3 motion)
        {
            for (int i = 0; i < 3 && motion.sqrMagnitude > .000001f; i++)
            {
                float length = motion.magnitude;
                Vector3 direction = motion / length;
                if (!CastBody(direction, length + Skin, out var hit))
                {
                    transform.position += motion;
                    break;
                }
                float advance = Mathf.Clamp(hit.distance - Skin, 0f, length);
                transform.position += direction * advance;
                motion = Vector3.ProjectOnPlane(motion - direction * advance, hit.normal);
                if (Vector3.Dot(hit.normal, transform.up) < -.6f && verticalSpeed > 0f)
                    verticalSpeed = 0f;
            }
        }
        const float GravityTurnSeconds = .83f;
        float turnTime;
        Vector3 turnStart, turnControl, turnEnd;
        Quaternion turnFrom, turnTo;
        public bool IsTurningGravity => turnTime > 0f;
        public GravitySide GravityOrientation { get; private set; }=GravitySide.Floor;

        void Awake()
        {
            cc=GetComponent<CharacterController>();
            if(cameraPivot==null&&Camera.main!=null)cameraPivot=Camera.main.transform;
        }
        void Start()
        {
            lookSensitivity=PlayerPrefs.GetFloat("echo_sensitivity",lookSensitivity);
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
        }
        void Update()
        {
            if(!locked||cc==null||Time.timeScale<=0f)return;
            if (IsTurningGravity)
            {
                AnimateGravityTurn();
                return;
            }
            bool wall = GravityOrientation != GravitySide.Floor;
            if (!wall && !cc.enabled) return;
            float speed = dungeonMovement ? DungeonSpeed : walkSpeed;
            float jump = dungeonMovement ? DungeonJumpHeight : jumpHeight;
            float accelerationDown = dungeonMovement ? DungeonGravity : gravity;
            float sens=lookSensitivity;
            transform.Rotate(0f,Input.GetAxis("Mouse X")*sens,0f,Space.Self);
            pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*sens,-85f,85f);
            if(cameraPivot!=null)cameraPivot.localRotation=Quaternion.Euler(pitch,0f,0f);
            Vector3 up=transform.up;
            RaycastHit support = default;
            bool grounded = verticalSpeed <= 0f && ((!wall && cc.isGrounded) ||
                (CastBody(-up,Skin+.09f,out support) && Vector3.Dot(support.normal,up) > .64f));
            Footfalls(grounded,momentum);
            if (grounded)
            {
                coyoteTimer = CoyoteSeconds;
                if (verticalSpeed < 0f) verticalSpeed = -2f;
                boosted = false;
                // CharacterController can sit slightly inside the slab. Probe
                // from above its skin and keep the last charge through coyote time.
                if (dungeonMovement)
                {
                    if (support.collider == null)
                        Physics.Raycast(transform.position+up*.22f,-up,out support,.36f,~0,QueryTriggerInteraction.Ignore);
                    if (support.collider != null && support.collider != lastSurface)
                    {
                        lastSurface = support.collider;
                        charged = lastSurface.TryGetComponent<SpringPad>(out _);
                        if (lastSurface.TryGetComponent<FragileStep>(out var tile)) tile.Land(this);
                    }
                }
            }
            else
            {
                lastSurface = null;
                coyoteTimer -= Time.deltaTime;
            }
            if (Input.GetKeyDown(KeyCode.Space)) jumpBufferTimer = JumpBufferSeconds;
            else jumpBufferTimer -= Time.deltaTime;
            if (jumpBufferTimer > 0f && coyoteTimer > 0f && Time.time >= lostFootingUntil)
            {
                boosted = OnSpring;
                EchoSound.Play(boosted ? Cue.Spring : Cue.Jump,.58f);
                if (boosted) jump = SpringPad.JumpHeight;
                verticalSpeed = Mathf.Sqrt(jump * -2f * accelerationDown);
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
            }
            if (!boosted && Input.GetKeyUp(KeyCode.Space) && verticalSpeed > 0f) verticalSpeed *= .58f;
            verticalSpeed += accelerationDown * Time.deltaTime;
            Vector3 wish=transform.right*Input.GetAxisRaw("Horizontal")+
                         transform.forward*Input.GetAxisRaw("Vertical");
            if(wish.sqrMagnitude>1f)wish.Normalize();
            bool slippery=Time.time<slipUntil;
            float acceleration=slippery?1.0f:(grounded?18f:8.5f);
            momentum=Vector3.Lerp(momentum,wish * speed * (slippery ? .88f : 1f),1f-Mathf.Exp(-acceleration*Time.deltaTime));
            // Preserve precise air steering but avoid acceleration past the course's measured gap size.
            Vector3 displacement = (momentum + up * verticalSpeed) * Time.deltaTime;
            if (wall)
            {
                MoveOnFace(displacement);
                // The stone shell is solid. Missing a suspended landing should
                // never leave the player running behind the course on that shell.
                if (Vector3.Dot(transform.position-turnEnd, up) < -.56f && LevelFlow.Instance != null)
                    LevelFlow.Instance.Respawn();
            }
            else cc.Move(displacement);
        }

        public void SetSlippery(bool active) { slipUntil = active ? Time.time+.12f : 0f; }

        public bool CanRide => isActiveAndEnabled && !IsTurningGravity && verticalSpeed <= 0f;

        public void ApplyExternalMotion(Vector3 motion)
        {
            if (!enabled || cc == null || IsTurningGravity) return;
            if (GravityOrientation == GravitySide.Floor && cc.enabled) cc.Move(motion);
            else MoveOnFace(motion);
        }

        public void SetGravitySide(GravitySide side, Vector3 landing, Vector3 up, Vector3 routeForward)
        {
            if (cc == null || IsTurningGravity || side == GravityOrientation) return;
            Quaternion currentFrame = Quaternion.LookRotation(routeForward, transform.up);
            Quaternion targetFrame = Quaternion.LookRotation(routeForward, up);
            turnFrom = transform.rotation;
            turnTo = targetFrame * Quaternion.Inverse(currentFrame) * turnFrom;
            turnStart = transform.position;
            turnEnd = landing;
            turnControl = (turnStart + turnEnd) * .5f + (transform.up + up) * 1.15f;
            turnTime = GravityTurnSeconds;
            stride = airTime = 0f;
            EchoSound.Play(Cue.Gravity,.66f);
            GravityOrientation = side;
            cc.enabled = false;
            EnableWallSensor(false);
            verticalSpeed = 0f;
            momentum = Vector3.zero;
            slipUntil = 0f;
            lastSurface = null;
            charged = boosted = false;
            coyoteTimer = jumpBufferTimer = 0f;
        }

        void AnimateGravityTurn()
        {
            turnTime = Mathf.Max(0f,turnTime-Time.deltaTime);
            float t = Mathf.SmoothStep(0f,1f,1f-turnTime/GravityTurnSeconds);
            Vector3 position = Vector3.Lerp(Vector3.Lerp(turnStart,turnControl,t),
                Vector3.Lerp(turnControl,turnEnd,t),t);
            transform.SetPositionAndRotation(position,Quaternion.Slerp(turnFrom,turnTo,t));
            if (turnTime > 0f) return;
            bool floor = GravityOrientation == GravitySide.Floor;
            cc.enabled = floor;
            EnableWallSensor(!floor);
        }

        public void ResetGravity()
        {
            lostFootingUntil = 0f;
            stride = airTime = 0f;
            turnTime = 0f;
            EnableWallSensor(false);
            pitch = 0f;
            if(cameraPivot!=null) cameraPivot.localRotation=Quaternion.identity;
            Vector3 forward=Vector3.ProjectOnPlane(transform.forward,Vector3.up);
            if(forward.sqrMagnitude<.01f)forward=Vector3.forward;
            transform.rotation=Quaternion.LookRotation(forward,Vector3.up);
            GravityOrientation=GravitySide.Floor;
            verticalSpeed=0f;
            momentum=Vector3.zero;
            slipUntil=0f;
            lastSurface = null;
            charged = boosted = false;
            coyoteTimer=0f;
            jumpBufferTimer=0f;
        }
        public void SetControl(bool active)
        {
            enabled=active;
            locked=active;
            Cursor.lockState=active?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!active;
        }
    }
}
