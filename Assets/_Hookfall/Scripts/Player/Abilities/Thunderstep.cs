// Hookfall - the Storm Herald's right click, Thunderstep (2026-11-13): the herald of the thunder giants becomes a bolt of
// lightning and strikes along the aim, arriving at once wherever the bolt ends (short of an island). Every foe along the
// bolt and round its end is struck and shocked, and the herald flies on along it. Two charges.
// AI disclosure: written with Claude (Anthropic) on 2026-11-13. Prompts and changes are recorded in Docs/PromptLog.md.
using Hookfall.Audio;
using Hookfall.Enemies;
using UnityEngine;

namespace Hookfall.Player.Abilities
{
    public class Thunderstep : SignatureAbility
    {
        [SerializeField] private float distance = 40f;
        [Tooltip("Foes within this distance of the bolt's line are struck; twice this round its end.")]
        [SerializeField] private float strikeWidth = 3.5f;
        [SerializeField] private float damage = 45f;
        [SerializeField] private float shockTime = 3f;
        [Tooltip("The herald flies on along the bolt at least this fast.")]
        [SerializeField] private float minSpeed = 22f;
        [SerializeField] private float boltTime = 0.3f;

        private static readonly Color Yellow = new Color(1f, 0.92f, 0.35f), Blue = new Color(0.55f, 0.75f, 1f);
        private const int BoltPoints = 12;

        private LineRenderer bolt;
        private float flash;

        public override SignatureKind Kind => SignatureKind.Thunderstep;

        protected override void Start()
        {
            base.Start();
            bolt = MakeLine("Thunderstep Bolt", 0.8f);
            bolt.positionCount = BoltPoints;
        }

        protected override bool Activate()
        {
            Vector3 from = Body.position;
            Vector3 dir = AimDirection(distance + 30f);
            float reach = Physics.SphereCast(from, 0.7f, dir, out RaycastHit hit, distance, WorldMask, QueryTriggerInteraction.Ignore)
                ? hit.distance - 1f : distance;
            Vector3 to = from + dir * reach;
            // Never into an island: step back along the bolt until the Warden fits.
            for (int i = 0; i < 8 && reach > 0f && Physics.CheckSphere(to, 0.8f, WorldMask, QueryTriggerInteraction.Ignore); i++)
            {
                reach -= distance / 8f;
                to = from + dir * reach;
            }
            if (reach < 4f) return false;   // an island right in front: no step, and the charge is kept

            for (int i = 0; i < BoltPoints; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (BoltPoints - 1f));
                if (i > 0 && i < BoltPoints - 1) p += Random.insideUnitSphere * 2.2f;
                bolt.SetPosition(i, p);
            }
            bolt.enabled = true;
            flash = boltTime;

            float speed = Mathf.Max(minSpeed, Body.linearVelocity.magnitude);
            Teleport(to);
            Body.linearVelocity = dir * speed;
            Controller.Boost(speed);

            float dealt = damage * Power;
            Found.Clear();
            foreach (EnemyBase enemy in EnemyBase.Active)
            {
                if (enemy.IsDead) continue;
                float reachOf = strikeWidth + enemy.HitRadius;
                if (DistanceToSegment(enemy.transform.position, from, to) <= reachOf ||
                    (enemy.transform.position - to).sqrMagnitude <= 4f * reachOf * reachOf) Found.Add(enemy);
            }
            foreach (EnemyBase enemy in Found)
            {
                enemy.Shock(shockTime);
                enemy.TakeDamage(dealt);
            }
            if (Vfx != null) Vfx.Ring(to, 50, Yellow, strikeWidth * 4f);
            Burst(to, 50, Yellow, 14f, 0.35f, 0.5f);
            Burst(from, 20, Blue, 8f, 0.3f, 0.4f);
            for (int i = 1; i < BoltPoints - 1; i += 2) Burst(bolt.GetPosition(i), 4, Yellow, 5f, 0.35f, 0.35f);   // sparks along the bolt
            Play(SoundId.BossSlam);
            Shake(0.4f);
            return true;
        }

        protected override void Update()
        {
            base.Update();
            if (flash <= 0f) return;
            flash -= Time.deltaTime;
            Fade(bolt, Yellow, Blue, flash / boltTime);
        }
    }
}
