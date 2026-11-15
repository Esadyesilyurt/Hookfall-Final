// Hookfall - marks an island: the hook can attach to it and standing on it turns combat off.
// Since 2026-11-16 an island also tires of the hook: held for a few seconds it starts to crack (it darkens and sheds
// rock), then breaks, throws the hook off and cannot be hooked until it has mended. The strain fades while it is not
// held, so letting go just before the end and hooking again does not reset it. Circling one island for ever is over.
// AI disclosure: written with Claude (Anthropic) on 2026-11-04 as part of the midterm project skeleton,
// extended on 2026-11-07 (registry, golem occupant), 2026-11-08 (top height, for the tower deck) and 2026-11-16
// (cracking under the hook). Prompts and changes are recorded in Docs/PromptLog.md.
using System;
using System.Collections.Generic;
using Hookfall.Audio;
using Hookfall.VFX;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hookfall.World
{
    public class Island : MonoBehaviour
    {
        /// <summary>Every island in the arena (golem and chest placement read this).</summary>
        public static readonly List<Island> All = new List<Island>();

        /// <summary>An island broke under the hook (its top).</summary>
        public static event Action<Vector3> Broke;

        [SerializeField] private IslandKind kind = IslandKind.Inner;
        [SerializeField] private float width = 10f;
        [Tooltip("Height of the walkable top above this object's origin (the tower's deck; 0 for islands).")]
        [SerializeField] private float topHeight;

        [Header("Under the hook (2026-11-16)")]
        [Tooltip("Seconds the hook can hold the island before it starts to crack.")]
        [SerializeField] private float holdTime = 5f;
        [Tooltip("Seconds of cracking before it breaks and throws the hook off.")]
        [SerializeField] private float crackTime = 2f;
        [Tooltip("Seconds a broken island takes to mend; until then the hook cannot catch it.")]
        [SerializeField] private float mendTime = 8f;
        [Tooltip("How fast the strain fades while the island is not held, per second of holding.")]
        [SerializeField] private float recoverRate = 0.5f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Rock = new Color(0.55f, 0.5f, 0.45f), Dust = new Color(0.8f, 0.74f, 0.66f);
        private static VfxManager vfx;
        private static AudioManager sound;

        private float strain, brokenUntil = -1f, shedTimer;
        private bool held;
        private Renderer[] views;
        private Color[] colours;
        private MaterialPropertyBlock block;
        private float shownDark = -1f;

        public IslandKind Kind => kind;
        public float Width => width;
        /// <summary>The top surface centre in world space.</summary>
        public Vector3 Top => transform.position + Vector3.up * topHeight;
        /// <summary>The golem standing on this island, if any.</summary>
        public Component Occupant { get; set; }
        /// <summary>Broken under the hook and not mended yet: the hook cannot catch it.</summary>
        public bool Broken => Time.time < brokenUntil;
        /// <summary>0 until it starts to crack, 1 when it breaks.</summary>
        public float Crack01 => Mathf.Clamp01((strain - holdTime) / Mathf.Max(0.01f, crackTime));

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void Setup(IslandKind islandKind, float islandWidth, float islandTopHeight = 0f)
        {
            topHeight = islandTopHeight;
            kind = islandKind;
            width = islandWidth;
        }

        /// <summary>The hook holds the island for another dt seconds (GrappleHook, every frame it is attached).</summary>
        public void Hold(float dt)
        {
            if (Broken) return;
            held = true;
            strain += dt;
            if (strain >= holdTime + crackTime) Break();
        }

        private void Break()
        {
            strain = 0f;
            brokenUntil = Time.time + mendTime;
            Shed(40, 9f, 0.6f);
            if (Sound() != null) sound.Play(SoundId.BoulderBreak, Top);
            Broke?.Invoke(Top);
        }

        private void Update()
        {
            if (!held) strain = Mathf.Max(0f, strain - recoverRate * Time.deltaTime);
            held = false;

            // Darker as it cracks; broken, it turns to grey dead stone that keeps crumbling; its colour comes back over
            // the last second of mending.
            float left = brokenUntil - Time.time;
            float dark = left > 0f ? 1f + Mathf.Clamp01(left) : 0.4f * Crack01;   // above 1: the grey of a broken island
            if (left > 0f && (shedTimer -= Time.deltaTime) <= 0f)
            {
                shedTimer = 0.5f;
                Shed(3, 2f, 0.6f);
            }
            else if (left <= 0f && Crack01 > 0f && (shedTimer -= Time.deltaTime) <= 0f)
            {
                shedTimer = Mathf.Lerp(0.35f, 0.1f, Crack01);
                Shed(5 + Mathf.RoundToInt(Crack01 * 8f), 5f, 0.6f);
                dark += 0.15f * Random.value;   // a flicker as the cracks run
            }
            if (left <= 0f && dark <= 0f) dark = 0f;
            if (Mathf.Abs(dark - shownDark) > 0.01f) Tint(dark);
        }

        /// <summary>Rock chips and dust from round the island's rim.</summary>
        private void Shed(int count, float speed, float size)
        {
            if (Vfx() == null) return;
            Vector2 around = Random.insideUnitCircle * width * 0.45f;
            Vector3 at = Top + new Vector3(around.x, -0.5f, around.y);
            vfx.Burst(at, count, Random.value < 0.5f ? Rock : Dust, speed, size, 0.9f);
        }

        /// <summary>0..1 darkens every renderer of the island by that share, keeping each one's hue; 1..2 turns it towards a
        /// dark grey (broken), all the way at 2. 0 = its own colours.</summary>
        private void Tint(float dark)
        {
            shownDark = dark;
            if (views == null)
            {
                views = GetComponentsInChildren<Renderer>();
                colours = new Color[views.Length];
                for (int i = 0; i < views.Length; i++)
                {
                    Material m = views[i].sharedMaterial;
                    colours[i] = m != null && m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white;
                }
                block = new MaterialPropertyBlock();
            }
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] == null) continue;
                if (dark <= 0f) { views[i].SetPropertyBlock(null); continue; }
                Color c = colours[i];
                Color shade = dark <= 1f ? new Color(c.r * (1f - dark), c.g * (1f - dark), c.b * (1f - dark), c.a)
                    : Color.Lerp(c, new Color(0.3f, 0.29f, 0.3f, c.a), Mathf.Clamp01((dark - 1f) * 1.4f));
                block.SetColor(BaseColor, shade);
                views[i].SetPropertyBlock(block);
            }
        }

        private static VfxManager Vfx() => vfx != null ? vfx : vfx = FindAnyObjectByType<VfxManager>();
        private static AudioManager Sound() => sound != null ? sound : sound = FindAnyObjectByType<AudioManager>();
    }
}
