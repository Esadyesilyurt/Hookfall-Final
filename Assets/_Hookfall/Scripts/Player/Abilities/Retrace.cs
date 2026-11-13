// Hookfall - the Skyrunner's right click, Retrace (2026-11-13): she runs back along her own trail to where she was a few
// seconds ago, with the speed and the health she had then, and a moment of safety on arrival. The fragile scout's way
// out of a bad dive, or of the abyss. The path she takes back shows for a moment in her scarf's orange.
// AI disclosure: written with Claude (Anthropic) on 2026-11-13. Prompts and changes are recorded in Docs/PromptLog.md.
using System.Collections.Generic;
using Hookfall.Audio;
using Hookfall.World;
using UnityEngine;

namespace Hookfall.Player.Abilities
{
    public class Retrace : SignatureAbility
    {
        [Tooltip("How far back she goes, in seconds.")]
        [SerializeField] private float seconds = 3f;
        [SerializeField] private float sampleEvery = 0.1f;
        [Tooltip("Seconds without damage after arriving, so the step back is not into a bite.")]
        [SerializeField] private float safeTime = 0.6f;
        [SerializeField] private float pathTime = 0.7f;

        private static readonly Color Scarf = new Color(1f, 0.62f, 0.25f), Pale = new Color(1f, 0.95f, 0.85f);

        private struct Moment
        {
            public Vector3 position, velocity;
            public float health;
        }

        private readonly List<Moment> trail = new List<Moment>();
        private LineRenderer path;
        private float sampleTimer, pathLeft;

        public override SignatureKind Kind => SignatureKind.Retrace;

        protected override void Start()
        {
            base.Start();
            path = MakeLine("Retrace Path", 0.55f);
            StageDirector.StageStarted += OnStage;
        }

        private void OnDestroy() => StageDirector.StageStarted -= OnStage;

        private void OnStage(int stage) => trail.Clear();   // a new map: the old places are gone

        protected override void Update()
        {
            base.Update();
            if (pathLeft > 0f)
            {
                pathLeft -= Time.deltaTime;
                Fade(path, Pale, Scarf, pathLeft / pathTime);
            }
            if (Time.deltaTime <= 0f || (sampleTimer -= Time.deltaTime) > 0f) return;
            sampleTimer = sampleEvery;
            trail.Add(new Moment { position = Body.position, velocity = Body.linearVelocity, health = Stats.CurrentHealth });
            int keep = Mathf.CeilToInt(seconds / sampleEvery) + 1;
            if (trail.Count > keep) trail.RemoveRange(0, trail.Count - keep);
        }

        protected override bool Activate()
        {
            if (trail.Count < 2) return false;
            Moment then = trail[0];

            // The way back, from now to then.
            path.positionCount = trail.Count + 1;
            path.SetPosition(0, Body.position);
            for (int i = 0; i < trail.Count; i++) path.SetPosition(i + 1, trail[trail.Count - 1 - i].position);
            path.enabled = true;
            pathLeft = pathTime;
            Burst(Body.position, 30, Scarf, 6f, 0.3f, 0.6f);

            Teleport(then.position);
            Body.linearVelocity = then.velocity;
            if (then.health > Stats.CurrentHealth) Stats.Heal(then.health - Stats.CurrentHealth);
            Stats.Protect(safeTime);
            Burst(then.position, 40, Scarf, 9f, 0.35f, 0.7f);
            trail.Clear();
            Play(SoundId.PortalEnter);
            return true;
        }
    }
}
