// Hookfall - the Frost Seer's right click, Winter's Gaze (2026-11-13): the seer of the frozen north looks round once, and
// every foe near her freezes solid for a few seconds, then stays chilled a little longer. Bosses do not freeze, but the
// cold still bites them. Works on the ground too: it holds the horde off, it does not fight it.
// AI disclosure: written with Claude (Anthropic) on 2026-11-13. Prompts and changes are recorded in Docs/PromptLog.md.
using Hookfall.Audio;
using Hookfall.Enemies;
using UnityEngine;

namespace Hookfall.Player.Abilities
{
    public class WintersGaze : SignatureAbility
    {
        [SerializeField] private float radius = 24f;
        [SerializeField] private float freezeTime = 3f;
        [SerializeField] private float damage = 20f;
        [Tooltip("The chill left once the ice thaws: how much it slows, and for how many more seconds.")]
        [SerializeField] private float chillSlow = 0.5f;
        [SerializeField] private float chillTime = 2f;

        private static readonly Color Ice = new Color(0.6f, 0.92f, 1f);

        public override SignatureKind Kind => SignatureKind.WintersGaze;

        protected override bool Activate()
        {
            Vector3 at = transform.position;
            if (Vfx != null)
            {
                // The ring's particles live half a second: twice the radius as speed carries them to its edge.
                Vfx.Ring(at, 120, Ice, radius * 2f);
                Vfx.Ring(at + Vector3.up * 2f, 80, Color.white, radius * 1.4f);
            }
            Burst(at, 40, Ice, 8f, 0.4f, 0.8f);
            float dealt = damage * Power;
            foreach (EnemyBase enemy in EnemiesWithin(at, radius))
            {
                enemy.Freeze(freezeTime);
                enemy.Chill(chillSlow, freezeTime + chillTime);
                enemy.TakeDamage(dealt);
            }
            Play(SoundId.TowerCacheBeam);
            Shake(0.3f);
            return true;
        }
    }
}
