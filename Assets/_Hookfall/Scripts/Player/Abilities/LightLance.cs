// Hookfall - Lumen's right click, the Heartlight Lance (2026-11-13): the mystic of the Heartstone throws a lance of its
// light along the aim. It pierces every foe in its path until it meets an island. Only in the air, like every weapon.
// AI disclosure: written with Claude (Anthropic) on 2026-11-13. Prompts and changes are recorded in Docs/PromptLog.md.
using Hookfall.Audio;
using Hookfall.Enemies;
using UnityEngine;

namespace Hookfall.Player.Abilities
{
    public class LightLance : SignatureAbility
    {
        [SerializeField] private float damage = 90f;
        [SerializeField] private float length = 70f;
        [Tooltip("How close to the lance's line a foe's body must be to be struck.")]
        [SerializeField] private float width = 2.2f;
        [SerializeField] private float flashTime = 0.45f;

        private static readonly Color Core = new Color(1f, 0.96f, 0.82f), Edge = new Color(0.82f, 0.68f, 1f);

        private LineRenderer beam;
        private float flash;

        public override SignatureKind Kind => SignatureKind.LightLance;
        protected override bool NeedsFlight => true;

        protected override void Start()
        {
            base.Start();
            beam = MakeLine("Heartlight Lance", width * 0.9f);
            beam.positionCount = 2;
        }

        protected override bool Activate()
        {
            Vector3 from = transform.position + Vector3.up * 0.8f;
            Vector3 dir = AimDirection(length);
            float reach = Physics.Raycast(from, dir, out RaycastHit hit, length, WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance : length;
            Vector3 to = from + dir * reach;

            float dealt = damage * Power;
            Found.Clear();
            foreach (EnemyBase enemy in EnemyBase.Active)
                if (!enemy.IsDead && DistanceToSegment(enemy.transform.position, from, to) <= width + enemy.HitRadius) Found.Add(enemy);
            foreach (EnemyBase enemy in Found) enemy.TakeDamage(dealt);   // a kill changes Active: strike from a copy

            beam.SetPosition(0, from);
            beam.SetPosition(1, to);
            beam.enabled = true;
            flash = flashTime;
            Burst(from, 20, Edge, 6f, 0.45f, 0.4f);
            Burst(to, 30, Core, 10f, 0.4f, 0.5f);
            for (int i = 1; i <= 5; i++) Burst(Vector3.Lerp(from, to, i / 6f), 6, Edge, 4f, 0.3f, 0.4f);
            Play(SoundId.BossVolley);
            Shake(0.3f);
            return true;
        }

        protected override void Update()
        {
            base.Update();
            if (flash <= 0f) return;
            flash -= Time.deltaTime;
            Fade(beam, Core, Edge, flash / flashTime);
        }
    }
}
