// Hookfall - checks the Heartstone's rule "the model proposes, the code decides" (course final, 2026-12-20): a good
// reply is taken, every bad one is refused, and the written fallback reads the wish's keywords. No model is loaded.
// AI disclosure: written with Claude (Anthropic) on 2026-12-20. Prompts and changes are recorded in Docs/PromptLog.md.
using System;
using System.Reflection;
using NUnit.Framework;

namespace Hookfall.Tests
{
    public class OracleTests
    {
        private static readonly Type Bargain = Type.GetType("Hookfall.AI.OracleBargain, Assembly-CSharp");

        private static object Parse(string json) =>
            Bargain.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { json, null });

        private static object Field(object bargain, string name) => Bargain.GetField(name).GetValue(bargain);

        [Test]
        public void AGoodReplyIsTakenAndClamped()
        {
            object b = Parse("noise {\"boon\": \"FlightSpeed\", \"power\": 9, \"price\": \"Wyverns\", \"line\": \"Fly, <b>Warden</b>.\"} noise");
            Assert.IsNotNull(b);
            Assert.AreEqual("FlightSpeed", Field(b, "Boon").ToString());
            Assert.AreEqual(3, Field(b, "Power"));
            Assert.AreEqual("Wyverns", Field(b, "Price").ToString());
            StringAssert.DoesNotContain("<", (string)Field(b, "Line"));
            Assert.IsTrue((bool)Field(b, "FromModel"));
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"boon\": \"Godmode\", \"power\": 1, \"price\": \"Horde\", \"line\": \"All yours.\"}")]
        [TestCase("{\"boon\": \"Damage\", \"power\": 1, \"price\": \"Nothing\", \"line\": \"Free power.\"}")]
        [TestCase("{\"boon\": \"7\", \"power\": 1, \"price\": \"Horde\", \"line\": \"A number.\"}")]
        [TestCase("{\"boon\": \"Damage\", \"power\": 1, \"price\": \"Horde\", \"line\": \"\"}")]
        public void ABadReplyIsRefused(string json) => Assert.IsNull(Parse(json));

        [TestCase("I am too slow", "FlightSpeed")]
        [TestCase("biraz daha hasar ver", "Damage")]
        [TestCase("kancam yetişmiyor", "HookRange")]
        [TestCase("", "Damage")]
        public void TheFallbackReadsTheWish(string wish, string boon)
        {
            object b = Bargain.GetMethod("Fallback", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { wish, null });
            Assert.AreEqual(boon, Field(b, "Boon").ToString());
            Assert.IsFalse((bool)Field(b, "FromModel"));
        }
    }
}
