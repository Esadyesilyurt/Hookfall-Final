// Hookfall - the names, words, icons and colours of the right-click abilities (2026-11-13), for the HUD, the pause
// menu's controls and the character select.
// AI disclosure: written with Claude (Anthropic) on 2026-11-13. Prompts and changes are recorded in Docs/PromptLog.md.
using Hookfall.Core;
using UnityEngine;

namespace Hookfall.Player
{
    public static class SignatureInfo
    {
        public static string Name(SignatureKind kind)
        {
            switch (kind)
            {
                case SignatureKind.Retrace: return Loc.T("Retrace");
                case SignatureKind.Bastion: return Loc.T("Bastion");
                case SignatureKind.LightLance: return Loc.T("Heartlight Lance");
                case SignatureKind.CinderTrail: return Loc.T("Cinder Trail");
                case SignatureKind.WintersGaze: return Loc.T("Winter's Gaze");
                case SignatureKind.Thunderstep: return Loc.T("Thunderstep");
                default: return Loc.T("Zip");
            }
        }

        public static string Description(SignatureKind kind)
        {
            switch (kind)
            {
                case SignatureKind.Retrace: return Loc.T("Run back along your own trail: return to where you were 3 s ago, with the health you had then.");
                case SignatureKind.Bastion: return Loc.T("Raise the vault gate: for 3 s a golden dome takes every blow and beats back the foes inside it.");
                case SignatureKind.LightLance: return Loc.T("In the air: a lance of Heartstone light along your aim pierces every foe in its path.");
                case SignatureKind.CinderTrail: return Loc.T("For 5 s your flight leaves a trail of fire that burns every foe that crosses it.");
                case SignatureKind.WintersGaze: return Loc.T("Every foe within 24 m freezes solid for 3 s.");
                case SignatureKind.Thunderstep: return Loc.T("Become a bolt of lightning: strike up to 40 m along your aim and shock every foe on the way. Two charges.");
                default: return Loc.T("A power swing; keep holding to reel in.");
            }
        }

        /// <summary>The icon's name in the UI icon set.</summary>
        public static string Icon(SignatureKind kind) => kind.ToString();

        public static Color Color(SignatureKind kind)
        {
            switch (kind)
            {
                case SignatureKind.Retrace: return new Color(1f, 0.62f, 0.25f);
                case SignatureKind.Bastion: return new Color(1f, 0.8f, 0.3f);
                case SignatureKind.LightLance: return new Color(0.82f, 0.68f, 1f);
                case SignatureKind.CinderTrail: return new Color(1f, 0.45f, 0.15f);
                case SignatureKind.WintersGaze: return new Color(0.6f, 0.92f, 1f);
                case SignatureKind.Thunderstep: return new Color(1f, 0.9f, 0.3f);
                default: return new Color(0.3f, 0.95f, 1f);
            }
        }
    }
}
