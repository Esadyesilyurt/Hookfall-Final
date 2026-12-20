// Hookfall - the dangers the Heartstone may ask as the price of a boon (course final, 2026-12-20). The model names one
// of these by name; anything else is refused by OracleBargain.
// AI disclosure: written with Claude (Anthropic) on 2026-12-20. Prompts and changes are recorded in Docs/PromptLog.md.
namespace Hookfall.AI
{
    public enum OraclePrice
    {
        Horde,     // more of the horde spawns for a while
        Wyverns,   // more wyverns among the spawns for a while
        Golems,    // golems rise on the islands now
        Elites,    // an elite wave comes now
        Tougher    // enemies spawn with more health for a while
    }
}
