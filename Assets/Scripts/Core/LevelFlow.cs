using UnityEngine;

namespace EchoIslands
{
    public class LevelFlow : MonoBehaviour
    {
        public static LevelFlow Instance { get; private set; }
        public Transform player;
        public ToolController tools;
        public GameObject forestRoot;
        public Transform forestSpawn;
        Transform activeSpawn;
        GameObject ActiveRoot => current == 1 ? forestRoot : generatedDungeon;
        public int current = 1;

        public const float FinalTime = 240f;
        public const float BeatLength = 6f;
        public bool ClockRunning { get; private set; }
        public float BeatRemaining => BeatLength - (FinalTime-Level5Remaining)%BeatLength;
        WorldKind BeatWorld => Mathf.FloorToInt((FinalTime-Level5Remaining)/BeatLength)%2==0
            ? WorldKind.Dark : WorldKind.Light;
        VaultClock vaultClock;

        public void StartClock(VaultClock source)
        {
            if (current != 5 || ClockRunning || InTransit || finished || source == null || source != vaultClock) return;
            ClockRunning = true;
            vaultClock.Unlock();
            WorldState.Instance.SetWorld(BeatWorld);
            SaveCurrent();
            EchoSound.Play(Cue.Tick,1f,.77f);
        }
        public FirstPersonController Controller { get; private set; }
        public bool HasBegun { get; private set; }
        public float Level5Remaining { get; private set; } = FinalTime;
        CheckpointTrigger checkpoint;
        GameObject generatedDungeon;
        DungeonVisibility visibility;
        PortalFrame levelPortal;
        Orb levelOrb;
        public Orb CarriedOrb => levelOrb != null && levelOrb.carried ? levelOrb : null;
        Camera playCamera;
        GameHUD hud;
        float lastDeath = -10f;
        bool finished;
        TransitionVeil veil;
        enum Passage { None, Fall, Portal, Timeout }
        Passage passage;
        int destination;
        bool revealing;
        float progress;
        public bool InTransit => passage != Passage.None;

        public static readonly string[] LevelNames = {
            "", "Берег двух миров", "Залы испытаний", "Перевёрнутый храм",
            "Лабиринт отражений", "Предел времени"
        };

        void Awake()
        {
            Instance = this;
            gameObject.AddComponent<EchoSound>();
            Application.targetFrameRate = 60;
            Controller = player != null ? player.GetComponent<FirstPersonController>() : null;
        }

        void Start()
        {
            hud = FindAnyObjectByType<GameHUD>();
            playCamera = Camera.main;
            if (playCamera != null)
            {
                veil = playCamera.gameObject.AddComponent<TransitionVeil>();
                playCamera.allowHDR = false;
                playCamera.allowMSAA = false;
                playCamera.farClipPlane = 80f;
            }
        }

        void Update()
        {
            if (InTransit)
            {
                AdvancePassage();
                return;
            }
            if (!HasBegun || finished || Time.timeScale <= 0f) return;
            if (current > 1 && player != null && player.position.y < -18f)
            {
                Respawn();
                return;
            }
            if (current != 5 || !ClockRunning) return;
            float before = BeatRemaining;
            Level5Remaining = Mathf.Max(0f,Level5Remaining-Time.deltaTime);
            if (Level5Remaining > 0f)
            {
                if ((before>1f && BeatRemaining<=1f) || (before>.5f && BeatRemaining<=.5f))
                    EchoSound.Play(Cue.Tick,.66f,BeatRemaining>.5f ? .95f : 1.18f);
                var state = WorldState.Instance;
                if (state != null && state.Target != BeatWorld) state.SetWorld(BeatWorld);
                return;
            }
            StartPassage(Passage.Timeout,5);
        }

        void MovePlayer(Vector3 position, Quaternion rotation)
        {
            if (player == null) return;
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.SetPositionAndRotation(position,rotation);
            if (Controller != null) Controller.ResetGravity();
            if (visibility != null) visibility.Refresh(position);
            if (cc != null) cc.enabled = true;
        }

        void MovePlayer(Transform target)
        {
            if (target != null) MovePlayer(target.position,target.rotation);
        }

        public void Respawn()
        {
            if (!HasBegun || finished || InTransit || Time.timeScale<=0f || Time.time-lastDeath<.25f) return;
            lastDeath = Time.time;
            StartPassage(Passage.Fall,current);
        }

        // Freeze physics and the vault clock together. Only the screen effect and
        // the score advance until the new view has been revealed.
        void StartPassage(Passage kind,int next)
        {
            passage = kind;
            revealing = false;
            progress = 0f;
            destination = next;
            Time.timeScale = 0f;
            if (hud != null) hud.Clear();
            EchoSound.Play(kind == Passage.Portal ? Cue.Crossing : Cue.Death,.88f);
            if (veil != null) veil.Show(kind == Passage.Portal,false,0f);
        }

        void AdvancePassage()
        {
            bool portal = passage == Passage.Portal;
            float seconds = portal ? (revealing ? .64f : .57f) : (revealing ? .47f : .43f);
            // Do not skip the reveal on the frame spent building the dungeon.
            progress = Mathf.Min(1f,progress+Mathf.Min(.055f,Time.unscaledDeltaTime)/seconds);
            if (veil != null) veil.Show(portal,revealing,progress);
            if (progress < 1f) return;
            if (revealing)
            {
                bool timeout = passage == Passage.Timeout;
                EndPassage();
                if (timeout && hud != null) hud.Notify("Время вышло");
                return;
            }

            // The outgoing and incoming animations meet at an opaque frame.
            if (destination > 5)
            {
                finished = true;
                GameProgress.Finish();
                EndPassage();
                if (hud != null) hud.ShowWin();
                return;
            }
            revealing = true;
            progress = 0f;
            if (passage == Passage.Fall)
            {
                MovePlayer(checkpoint != null ? checkpoint.checkpoint : activeSpawn);
                if (WorldState.Instance != null) WorldState.Instance.SnapTo(ClockRunning ? BeatWorld : WorldKind.Light);
            }
            else Begin(destination);
            if (veil != null) veil.Show(portal,true,0f);
            EchoSound.Play(portal ? Cue.Arrival : Cue.Rebirth,.76f);
        }

        void EndPassage()
        {
            passage = Passage.None;
            if (veil != null) veil.Clear();
            Time.timeScale = 1f;
        }

        public void SetCheckpoint(CheckpointTrigger next)
        {
            if (!HasBegun || next == null || next.checkpoint == null ||
                (checkpoint != null && checkpoint.id >= next.id)) return;
            checkpoint = next;
            SaveCurrent();
            EchoSound.Play(Cue.Checkpoint,.68f);
        }

        public void SaveCurrent()
        {
            if (!HasBegun || player == null || finished) return;
            Transform anchor = checkpoint != null ? checkpoint.checkpoint : activeSpawn;
            bool carriedOrb = levelOrb != null && levelOrb.carried;
            GameProgress.Save(current,anchor != null ? anchor.position : player.position,
                tools != null && tools.staff,ClockRunning,
                current != 5 && WorldState.Instance != null ? WorldState.Instance.Target : WorldKind.Light,
                carriedOrb || (levelPortal != null && levelPortal.IsAbsorbing),Level5Remaining,checkpoint != null ? checkpoint.id : 0,
                levelPortal != null && levelPortal.HasOrb,levelPortal != null && levelPortal.HasStaff);
        }

        public void Begin(int level, bool restore = false)
        {
            if (generatedDungeon != null)
            {
                generatedDungeon.SetActive(false);
                Destroy(generatedDungeon);
                generatedDungeon = null;
                visibility = null;
            }
            if (levelOrb != null && levelOrb.carried)
            {
                levelOrb.gameObject.SetActive(false);
                Destroy(levelOrb.gameObject);
            }

            current = Mathf.Clamp(level,1,5);
            if (Controller != null) Controller.SetDungeonMovement(current > 1);
            if (playCamera != null) playCamera.farClipPlane = current == 1 ? 80f : current == 4 ? 26f : 35f;
            HasBegun = true;
            finished = false;
            checkpoint = null;
            lastDeath = -10f;
            Level5Remaining = FinalTime;
            ClockRunning = false;
            vaultClock = null;

            if (tools != null) tools.ClearTools();
            var world = WorldState.Instance;
            if (world != null)
            {
                world.transitionDuration = current == 1 ? .9f : current == 4 ? .63f : .52f;
                world.SnapTo(WorldKind.Light);
            }

            forestRoot.SetActive(current == 1);
            if (current == 1)
                activeSpawn = forestSpawn;
            else
            {
                generatedDungeon = DungeonCampaignBuilder.Build(current,player,out activeSpawn);
                visibility = generatedDungeon.GetComponent<DungeonVisibility>();
                generatedDungeon.SetActive(true);
            }

            var root = ActiveRoot;
            levelPortal = root != null ? root.GetComponentInChildren<PortalFrame>(true) : null;
            levelOrb = root != null ? root.GetComponentInChildren<Orb>(true) : null;
            if (levelPortal != null && levelOrb != null)
            {
                if (!root.TryGetComponent<OrbGuide>(out var guide)) guide = root.AddComponent<OrbGuide>();
                var gate = current == 1 ? root.transform.Find("Fence/FENCE/PT_Medieval_Village_Gate_01") : null;
                guide.Bind(levelPortal,gate);
            }
            MovePlayer(activeSpawn);

            if (tools != null && current >= 2 && current <= 4) tools.GiveStaff();
            if (current == 5) vaultClock = root.GetComponentInChildren<VaultClock>(true);

            if (hud == null) hud = FindAnyObjectByType<GameHUD>();
            if (hud != null) hud.SetLevel(current);

            if (restore && GameProgress.HasSave && GameProgress.SavedLevel == current)
                Restore();
            else SaveCurrent();

            // Starting or loading a chapter from the menu only needs the second
            // half of the portal animation. A portal already owns its own reveal.
            if (!InTransit)
            {
                passage = Passage.Portal;
                destination = current;
                progress = 0f;
                revealing = true;
                Time.timeScale = 0f;
                if (veil != null) veil.Show(true,true,0f);
                EchoSound.Play(Cue.Arrival,.57f);
            }
        }

        void Restore()
        {
            // Checkpoints from earlier floor plans no longer map to safe landings.
            // The saved chapter and campaign unlocks still apply.
            if (current > 1 && !GameProgress.HasCurrentDungeonLayout)
            {
                SaveCurrent();
                return;
            }

            var root = ActiveRoot;
            if (root == null) return;
            if (GameProgress.SavedCheckpoint > 0)
            {
                foreach (var candidate in root.GetComponentsInChildren<CheckpointTrigger>(true))
                    if (candidate.id == GameProgress.SavedCheckpoint)
                    {
                        checkpoint = candidate;
                        MovePlayer(candidate.checkpoint);
                        break;
                    }
            }

            if (tools != null)
            {
                if (current != 5 && GameProgress.SavedStaff && !tools.staff) tools.GiveStaff();
                if (current == 4 && GameProgress.SavedDepositedStaff) tools.RemoveStaff();
                if (tools.staff && current == 1)
                    foreach (var pickup in root.GetComponentsInChildren<ToolPickup>(true))
                        pickup.gameObject.SetActive(false);
            }

            if (current == 5 && GameProgress.SavedClockRunning && vaultClock != null)
            {
                Level5Remaining = Mathf.Clamp(GameProgress.SavedLevel5Time,.01f,FinalTime);
                ClockRunning = true;
                vaultClock.Unlock();
            }
            if (levelPortal != null)
                levelPortal.RestoreRequirements(GameProgress.SavedDepositedOrb,GameProgress.SavedDepositedStaff);
            if (levelOrb != null && GameProgress.SavedDepositedOrb) levelOrb.gameObject.SetActive(false);
            else if (levelOrb != null && GameProgress.SavedOrb && playCamera != null)
            {
                if (!levelOrb.gameObject.activeInHierarchy) levelOrb.transform.SetParent(playCamera.transform,true);
                levelOrb.Pick(playCamera.transform);
            }

            if (WorldState.Instance != null)
                WorldState.Instance.SnapTo(ClockRunning ? BeatWorld : GameProgress.SavedDepositedStaff ? WorldKind.Light : GameProgress.SavedWorld);
        }

        public void CompleteLevel(int next)
        {
            if (!HasBegun || InTransit || finished || (current == 5 && !ClockRunning)) return;
            if (next <= 5) GameProgress.Unlock(next);
            StartPassage(Passage.Portal,next);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
