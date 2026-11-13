// Hookfall - the Ember Witch's right click, the Cinder Trail (2026-11-13): for a few seconds her flight leaves a trail of
// fire in the sky. Every foe that crosses it is burnt and set alight. Fire is laid only while she flies.
// AI disclosure: written with Claude (Anthropic) on 2026-11-13. Prompts and changes are recorded in Docs/PromptLog.md.
using System.Collections.Generic;
using Hookfall.Audio;
using Hookfall.Core;
using Hookfall.Enemies;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hookfall.Player.Abilities
{
    public class CinderTrail : SignatureAbility
    {
        [SerializeField] private float duration = 5f;
        [Tooltip("Seconds each patch of fire burns.")]
        [SerializeField] private float fireLife = 2.5f;
        [SerializeField] private float dropEvery = 0.12f;
        [SerializeField] private float radius = 3f;
        [SerializeField] private float damage = 14f;
        [SerializeField] private float tickEvery = 0.4f;
        [Tooltip("The burn each touched foe keeps: damage per second as a share of a tick's damage, and seconds.")]
        [SerializeField] private float burnShare = 0.6f;
        [SerializeField] private float burnTime = 3f;

        private static readonly Color Fire = new Color(1f, 0.45f, 0.12f), Ember = new Color(1f, 0.82f, 0.35f);

        private struct Patch
        {
            public Vector3 at;
            public float until;
        }

        private readonly List<Patch> patches = new List<Patch>();
        private readonly HashSet<EnemyBase> burnt = new HashSet<EnemyBase>();
        private TrailRenderer trail;
        private float active, dropTimer, tickTimer;

        public override SignatureKind Kind => SignatureKind.CinderTrail;
        public override bool Running => active > 0f;

        protected override void Start()
        {
            base.Start();
            var go = new GameObject("Cinder Trail") { layer = Layers.NoOutline };
            go.transform.SetParent(transform, false);
            trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = LineMaterial;
            trail.time = fireLife;
            trail.minVertexDistance = 0.6f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1.2f), new Keyframe(1f, 0.2f));
            var colours = new Gradient();
            colours.SetKeys(new[] { new GradientColorKey(Ember, 0f), new GradientColorKey(Fire, 0.35f), new GradientColorKey(new Color(0.6f, 0.1f, 0.05f), 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = colours;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
        }

        protected override bool Activate()
        {
            active = duration;
            Burst(transform.position, 40, Fire, 9f, 0.4f, 0.6f);
            Play(SoundId.PortalOpen);
            return true;
        }

        protected override void Update()
        {
            base.Update();
            bool laying = active > 0f && Controller.IsAirborne;
            if (active > 0f) active -= Time.deltaTime;
            trail.emitting = laying;
            if (laying && (dropTimer -= Time.deltaTime) <= 0f)
            {
                dropTimer = dropEvery;
                patches.Add(new Patch { at = transform.position, until = Time.time + fireLife });
                Burst(transform.position, 4, Fire, 2.5f, 0.8f, 0.9f);
            }
            if (patches.Count == 0 || (tickTimer -= Time.deltaTime) > 0f) return;
            tickTimer = tickEvery;
            patches.RemoveAll(patch => patch.until <= Time.time);
            // Each patch flickers while it burns, so the trail reads as flames, not as a ribbon.
            foreach (Patch patch in patches) Burst(patch.at + Random.insideUnitSphere * 0.6f, 1, Random.value < 0.5f ? Fire : Ember, 2f, 0.9f, 0.6f);
            float dealt = damage * Power;
            burnt.Clear();
            foreach (Patch patch in patches)
                foreach (EnemyBase enemy in EnemiesWithin(patch.at, radius))
                {
                    if (enemy.IsDead || !burnt.Add(enemy)) continue;   // each foe once a tick, however many patches it touches
                    enemy.Burn(dealt * burnShare, burnTime);
                    enemy.TakeDamage(dealt);
                }
        }
    }
}
