// Hookfall - the Bulwark's right click, Bastion (2026-11-13): the knight of the vault gates raises a golden dome round
// himself for a few seconds. Nothing hurts him inside it, and every foe that reaches into it is struck and thrown back,
// pulse after pulse. Works on the ground too: it is a shield, not a weapon.
// AI disclosure: written with Claude (Anthropic) on 2026-11-13. Prompts and changes are recorded in Docs/PromptLog.md.
using Hookfall.Audio;
using Hookfall.Core;
using Hookfall.Enemies;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hookfall.Player.Abilities
{
    public class Bastion : SignatureAbility
    {
        [SerializeField] private float duration = 3f;
        [SerializeField] private float radius = 5.5f;
        [Tooltip("Damage to each foe inside the dome, every pulse (the hit also throws it back).")]
        [SerializeField] private float damage = 12f;
        [SerializeField] private float pulseEvery = 0.4f;
        [Tooltip("The dome's see-through material; it is tinted gold here.")]
        [SerializeField] private Material domeMaterial;

        private static readonly Color Gold = new Color(1f, 0.8f, 0.3f), Deep = new Color(1f, 0.85f, 0.25f);

        private Transform dome;
        private float timer, pulseTimer;

        public override SignatureKind Kind => SignatureKind.Bastion;
        public override bool Running => timer > 0f;

        protected override void Start()
        {
            base.Start();
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.SetActive(false);   // before the next physics step: its collider must never push the Warden
            Destroy(sphere.GetComponent<Collider>());
            sphere.name = "Bastion Dome";
            sphere.layer = Layers.NoOutline;
            sphere.transform.SetParent(transform, false);
            var view = sphere.GetComponent<MeshRenderer>();
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            if (domeMaterial != null)
            {
                var tinted = new Material(domeMaterial);
                tinted.SetColor("_BaseColor", new Color(Deep.r, Deep.g, Deep.b, 0.3f));
                view.sharedMaterial = tinted;
            }
            dome = sphere.transform;
        }

        protected override bool Activate()
        {
            timer = duration;
            pulseTimer = 0f;
            Stats.Protect(duration);
            dome.gameObject.SetActive(true);
            Burst(transform.position, 50, Gold, 10f, 0.35f, 0.6f);
            Play(SoundId.TowerCacheOpen);
            Shake(0.25f);
            return true;
        }

        protected override void Update()
        {
            base.Update();
            if (timer <= 0f) return;
            timer -= Time.deltaTime;
            // It swells up in a moment, shimmers, and sinks away in its last fifth of a second.
            float rise = Mathf.Clamp01((duration - timer) / 0.15f), sink = Mathf.Clamp01(timer / 0.2f);
            dome.localScale = Vector3.one * (radius * 2f * rise * sink * (1f + 0.03f * Mathf.Sin(Time.time * 18f)));
            if (timer <= 0f)
            {
                dome.gameObject.SetActive(false);
                return;
            }
            if ((pulseTimer -= Time.deltaTime) > 0f) return;
            pulseTimer = pulseEvery;
            float dealt = damage * Power;
            foreach (EnemyBase enemy in EnemiesWithin(transform.position, radius)) enemy.TakeDamage(dealt);
            if (Vfx != null) Vfx.Ring(transform.position, 36, Gold, radius * 2f);   // each pulse runs round the dome's rim
        }
    }
}
