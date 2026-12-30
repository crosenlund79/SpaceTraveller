using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HumanityScattered.Audio;
using NUnit.Framework;

namespace HumanityScattered.Tests
{
    /// <summary>M008, part B: the catalogue is complete, and the director keeps its manners.</summary>
    public class DialogueTests
    {
        static DialogueCatalogue All => DialogueCatalogue.Parse(Work.G.dialogue.text);
        const string Small = "@ chat | personal | remark | 10\n1 | One. | calm\n2 | Two. | calm\n3 | Three. | calm\n@ note | work | info | 0\n1 | Note. | calm\n@ news | work | important | 0\n1 | News. | calm\n@ alarm | hazard | warning | 5\n1 | Alarm! | sharp\n2 | Alarm again! | sharp\n@ fire | hazard | warning | 0\n1 | Fire! | sharp";
        static DialogueDirector Director(List<string> heard = null) => new DialogueDirector(DialogueCatalogue.Parse(Small), heard ?? new List<string>(), l => 3);

        static string Code() => string.Join("\n", Directory.GetFiles("Assets/HumanityScattered/Game", "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains("AutoPlaytest")).Select(File.ReadAllText));

        [Test] public void EveryLineAskedForInCodeExistsAndNoneIsUnused()
        {
            var c = All; string code = Code(); foreach (Match m in Regex.Matches(code, "(?:Companion|Speak|Hazard)\\(\"(\\w+)\"")) Assert.IsNotNull(c.Find(m.Groups[1].Value), "not in the catalogue: " + m.Groups[1].Value); foreach (var e in c.events) StringAssert.Contains("\"" + e.id + "\"", code, "nobody ever says " + e.id);
        }

        [Test] public void EveryLineHasAStableIdAndDirections()
        {
            var ids = All.Lines.Select(l => l.id).ToArray(); CollectionAssert.AllItemsAreUnique(ids); foreach (var l in All.Lines) { StringAssert.IsMatch("^[a-z_]+\\.[0-9]+$", l.id); Assert.Greater(l.performance.Length, 3, l.id); Assert.Less(l.text.Length, 160, "too long for a subtitle: " + l.id); Assert.IsFalse(l.text.Contains("{"), "a recorded line cannot contain a number that changes: " + l.id); }
            Assert.AreEqual("We are through. All of us, as far as I can count.", All.Lines.First(l => l.id == "fold_arrived.1").text, "an id never gets other words");
        }

        [Test] public void EveryStarIsGreetedOnceInItsOwnWords()
        {
            var lines = new HashSet<string>(); foreach (var y in Work.G.systems) { var heard = new List<string>(); string e = Game.Welcome(y.id, heard); Assert.AreNotEqual("fold_arrived", e, y.id); Assert.IsNotNull(All.Find(e), e); Assert.IsTrue(lines.Add(e), e); heard.Add(e + ".1"); Assert.AreEqual("fold_arrived", Game.Welcome(y.id, heard)); }
        }

        [Test] public void EveryPartOfTheGameHasSomethingToSay()
        {
            var c = All; foreach (var k in new[] { "navigation", "docking", "contracts", "combat", "hazard", "discovery", "personal" }) Assert.GreaterOrEqual(c.events.Where(e => e.category == k).Sum(e => e.lines.Count), 10, k);
            foreach (var e in c.events.Where(e => e.id.StartsWith("idle_") && e.cooldown < 600)) Assert.GreaterOrEqual(e.lines.Count, 3, e.id + " would repeat itself"); foreach (var e in c.events.Where(e => e.category == "hazard")) Assert.GreaterOrEqual((int)e.urgency, (int)Urgency.Info, e.id);
        }

        [Test] public void ABadCatalogueIsRefused() { foreach (var bad in new[] { "1 | No event. | x", "@ a | b | loud | 0\n1 | x | y", "@ a | b | info | 0", "@ a | b | info | 0\n1 | x | y\n1 | z | y", "@ a | b | info | 0\n1 | x", "@ a | b | info | 0\n1 | x | y\n@ a | b | info | 0\n1 | x | y" }) Assert.Throws<FormatException>(() => DialogueCatalogue.Parse(bad), bad); }

        [Test] public void AWarningEndsARemarkAndARemarkNeverEndsAnything()
        {
            var d = Director(); Assert.AreEqual("chat", d.Happened("chat", 0, 2, true).of.id); Assert.AreEqual("alarm", d.Happened("alarm", 1, 2, true).of.id, "ends the remark"); Assert.IsNull(d.Happened("chat", 2, 3, true)); Assert.IsNull(d.Tick(5), "a remark does not wait its turn"); Assert.AreEqual("alarm", d.Current.of.id);
        }

        [Test] public void OneWarningWaitsForAnother() { var d = Director(); d.Happened("alarm", 0, 2, true); Assert.IsNull(d.Happened("fire", 1, 2, true)); Assert.IsNull(d.Tick(2)); Assert.AreEqual("fire", d.Tick(3.1f).of.id); Assert.IsNull(d.Tick(7)); }
        [Test] public void WhatIsOverIsNotSaidAnyMore() { var d = Director(); d.Happened("alarm", 0, 2, true); Assert.IsNull(d.Happened("note", 0.1f, 2, true)); Assert.IsNull(d.Tick(3.1f), "the note is out of date"); Assert.IsNull(d.Tick(4)); }
        [Test] public void AWaitingNoteDoesNotPushOutAWaitingWarning() { var d = Director(); d.Happened("alarm", 0, 2, true); d.Happened("fire", 1, 2, true); d.Happened("note", 2, 2, true); Assert.AreEqual("fire", d.Tick(3.1f).of.id); }

        [Test] public void NoRemarkSoonAfterSomethingSeriousOrInTheMiddleOfThings()
        {
            var d = Director(); Assert.IsNull(d.Happened("chat", 0, 3, false), "not calm"); d.Happened("alarm", 100, 3, true); Assert.IsNull(d.Happened("chat", 103 + DialogueDirector.Sober - 1, 3, true)); Assert.IsNotNull(d.Happened("chat", 103 + 60, 3, true));
        }

        [Test] public void TheSettingDecidesHowOftenItTalksAndNeverSilencesAWarning()
        {
            int Remarks(int chatter) { var d = Director(); int n = 0; for (float t = 0; t < 3600; t++) if (d.Happened("chat", t, chatter, true) != null) n++; return n; }
            int off = Remarks(0), rare = Remarks(1), normal = Remarks(2), often = Remarks(3); Assert.AreEqual(0, off); Assert.Greater(rare, 0); Assert.Greater(normal, rare); Assert.Greater(often, normal); Assert.LessOrEqual(normal, 30, "an hour is long"); var q = Director(); Assert.IsNull(q.Happened("note", 0, 0, true)); Assert.IsNotNull(q.Happened("news", 1, 0, true)); Assert.IsNotNull(q.Happened("alarm", 2, 0, false));
        }

        [Test] public void NothingIsRepeatedWhileThereIsSomethingNewAlsoAfterLoading()
        {
            var heard = new List<string>(); var d = Director(heard); var first = new HashSet<string>(); for (int i = 0; i < 2; i++) Assert.IsTrue(first.Add(d.Happened("chat", i * 1000, 2, true).id)); d = Director(heard); // a new session
            string third = d.Happened("chat", 0, 2, true).id; Assert.IsTrue(first.Add(third)); string fourth = d.Happened("chat", 1000, 2, true).id; Assert.AreEqual(heard.Count, heard.Distinct().Count()); Assert.AreNotEqual(third, fourth, "then the one heard longest ago");
        }

        [Test] public void AnEventRestsBeforeItSpeaksAgain() { var d = Director(); Assert.IsNotNull(d.Happened("alarm", 0, 2, true)); Assert.IsNull(d.Happened("alarm", 4, 2, true)); Assert.IsNotNull(d.Happened("alarm", 5.1f, 2, true)); }
        [Test] public void AnUnknownEventIsSilent() => Assert.IsNull(Director().Happened("nonsense", 0, 3, true));
    }
}
