// Hookfall - a character's own right-click ability (2026-11-13). The Warden's right click is the Zip (GrappleHook); every
// other character has one of these instead: they all sit on the player, off, and CharacterLoadout turns on the one its
// character names. Charges come back one at a time, and Ability cooldown cards shorten the wait. Abilities that only
// deal damage work only in the air, like the attacks: the islands stay a place without weapons.
// AI disclosure: written with Claude (Anthropic) on 2026-11-13. Prompts and changes are recorded in Docs/PromptLog.md.
using System.Collections.Generic;
using Hookfall.Audio;
using Hookfall.Combat;
using Hookfall.Core;
using Hookfall.Enemies;
using Hookfall.Feel;
using Hookfall.VFX;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Hookfall.Player
{
    public abstract class SignatureAbility : MonoBehaviour
    {
        [Tooltip("Seconds for a used charge to come back, before Ability cooldown cards.")]
        [SerializeField] protected float cooldown = 10f;
        [SerializeField] protected int maxCharges = 1;
        [Tooltip("The particle material; lines and trails are drawn with a copy of it.")]
        [SerializeField] protected Material effectMaterial;

        /// <summary>The ability of the character being played, or null when the right click is the Zip.</summary>
        public static SignatureAbility Current { get; private set; }

        public abstract SignatureKind Kind { get; }
        public int Charges { get; private set; }
        public int MaxCharges => maxCharges;
        public float CooldownSeconds => cooldown * (Stats != null ? Stats.AbilityCooldownFactor : 1f);
        /// <summary>0..1 progress of the next charge; 1 when every charge is ready.</summary>
        public float Recharge01 => Charges >= maxCharges ? 1f : Mathf.Clamp01(recharge / Mathf.Max(0.1f, CooldownSeconds));
        /// <summary>A charge is ready and the ability works where the Warden is now.</summary>
        public bool Usable => Charges > 0 && (!NeedsFlight || Controller == null || Controller.IsAirborne);
        /// <summary>True while a lasting effect runs (a dome, a fire trail).</summary>
        public virtual bool Running => false;
        protected virtual bool NeedsFlight => false;

        protected PlayerController Controller { get; private set; }
        protected PlayerStats Stats { get; private set; }
        protected GrappleHook Hook { get; private set; }
        protected Rigidbody Body { get; private set; }
        protected VfxManager Vfx { get; private set; }
        private SynergySystem synergy;
        private AudioManager sound;
        private FeelDirector feel;
        private float recharge;
        private bool filled;
        private static Material lineMaterial;
        protected static readonly List<EnemyBase> Found = new List<EnemyBase>();

        protected virtual void OnEnable()
        {
            Current = this;
            Controller = GetComponent<PlayerController>();
            Stats = GetComponent<PlayerStats>();
            Hook = GetComponent<GrappleHook>();
            Body = GetComponent<Rigidbody>();
            synergy = GetComponent<SynergySystem>();
            if (filled) return;
            filled = true;
            Charges = maxCharges;
        }

        protected virtual void OnDisable()
        {
            if (Current == this) Current = null;
        }

        protected virtual void Start()
        {
            Vfx = FindAnyObjectByType<VfxManager>();
            sound = FindAnyObjectByType<AudioManager>();
            feel = FindAnyObjectByType<FeelDirector>();
        }

        protected virtual void Update()
        {
            if (Charges < maxCharges && (recharge += Time.deltaTime) >= CooldownSeconds)
            {
                recharge = 0f;
                Charges++;
            }
            GameManager gm = GameManager.Instance;
            if (Time.timeScale <= 0f || (gm != null && gm.State != RunState.Playing)) return;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame) TryUse();
        }

        /// <summary>Uses a charge if one is ready and the ability goes off (tests call this directly).</summary>
        public bool TryUse()
        {
            if (!Usable || !Activate()) return false;
            Charges--;
            return true;
        }

        /// <summary>The ability's effect; false when there was nothing to do, and the charge is kept.</summary>
        protected abstract bool Activate();

        // ---------- What the abilities share ----------

        /// <summary>Damage scaled the way the items' is: Damage cards, level-ups, set bonuses.</summary>
        protected float Power => (Stats != null ? Stats.DamageMultiplier : 1f) * (synergy != null ? synergy.DamageMultiplier : 1f);

        protected static int WorldMask => 1 << Layers.World;

        /// <summary>Where the crosshair points, at most range metres past the Warden: the first island in the way, or open sky.</summary>
        protected Vector3 AimPoint(float range)
        {
            Camera cam = Camera.main;
            if (cam == null) return transform.position + transform.forward * range;
            Vector3 origin = cam.transform.position, dir = cam.transform.forward;
            float far = range + Vector3.Distance(origin, transform.position);
            return Physics.Raycast(origin, dir, out RaycastHit hit, far, WorldMask, QueryTriggerInteraction.Ignore) ? hit.point : origin + dir * far;
        }

        /// <summary>The way from the Warden's chest to the crosshair's point.</summary>
        protected Vector3 AimDirection(float range)
        {
            Vector3 dir = AimPoint(range) - (transform.position + Vector3.up * 0.8f);
            return dir.sqrMagnitude > 1f ? dir.normalized : transform.forward;
        }

        /// <summary>Moves the Warden at once, rope let go first. The body moves too, or interpolation would undo it.</summary>
        protected void Teleport(Vector3 to)
        {
            if (Hook != null) Hook.Release();
            Body.position = to;
            transform.position = to;
        }

        /// <summary>Living enemies whose bodies reach within radius of the centre, in a list every call reuses.</summary>
        protected static List<EnemyBase> EnemiesWithin(Vector3 centre, float radius)
        {
            EnemyQuery.InRadius(centre, radius, Found);
            return Found;
        }

        protected static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(p, a + ab * t);
        }

        protected void Play(SoundId id)
        {
            if (sound != null) sound.Play(id, transform.position);
        }

        protected void Shake(float force)
        {
            if (feel != null) feel.Shake(force);
        }

        protected void Burst(Vector3 at, int count, Color color, float speed, float size, float life)
        {
            if (Vfx != null) Vfx.Burst(at, count, color, speed, size, life);
        }

        /// <summary>The particle material with a plain white texture, so lines and trails take their colours whole.</summary>
        protected Material LineMaterial
        {
            get
            {
                if (lineMaterial == null && effectMaterial != null)
                {
                    lineMaterial = new Material(effectMaterial);
                    lineMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
                }
                return lineMaterial;
            }
        }

        /// <summary>A line in the world (a beam, a bolt, a path), off until shown.</summary>
        protected LineRenderer MakeLine(string name, float width)
        {
            var go = new GameObject(name) { layer = Layers.NoOutline };
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.sharedMaterial = LineMaterial;
            line.widthMultiplier = width;
            line.numCapVertices = 4;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
            return line;
        }

        /// <summary>Fades a line: left01 is 1 when shown, 0 when gone (then it is switched off).</summary>
        protected static void Fade(LineRenderer line, Color head, Color tail, float left01)
        {
            float a = Mathf.Clamp01(left01);
            line.startColor = new Color(head.r, head.g, head.b, a);
            line.endColor = new Color(tail.r, tail.g, tail.b, a);
            if (a <= 0f) line.enabled = false;
        }
    }
}
