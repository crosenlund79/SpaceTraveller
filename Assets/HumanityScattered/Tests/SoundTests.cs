using System.Collections.Generic;
using System.IO;
using System.Linq;
using HumanityScattered.Audio;
using HumanityScattered.Data;
using HumanityScattered.Voxels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HumanityScattered.Tests
{
    public class SoundTests
    {
        static SoundBank Bank => Load.Assets.sounds; static SoundDefinition S(string id) => System.Array.Find(Bank.sounds, s => s.id == id);
        static readonly List<(float, float)> NoDoors = new List<(float, float)>();

        [Test] public void BankMatchesTheSoundListAndNothingIsSilent()
        {
            var lines = SoundBank.Parse(File.ReadAllText("Tools/audio/sounds.txt")); CollectionAssert.AreEqual(lines.Select(l => l.sound.id), Bank.sounds.Select(s => s.id), "run the project setup after changing the list");
            foreach (var l in lines) { var s = S(l.sound.id); Assert.AreEqual(l.sound.gain, s.gain, 1e-4f, s.id); Assert.AreEqual(l.sound.bus, s.bus, s.id); if (l.fallback.Length > 0) Assert.IsTrue(s.standIns.Length > 0 && s.standIns.All(c => c), s.id + " has no stand-in"); Assert.LessOrEqual(s.gain, 1, s.id); }
        }

        [Test] public void ABadSoundListIsRefused() { Assert.Throws<System.FormatException>(() => SoundBank.Parse("a | 1 | 2")); Assert.Throws<System.FormatException>(() => SoundBank.Parse("a | 1 | 2 | once | nowhere | 3d | 0 | 1 | 9 | 0 | 0 | none | x")); Assert.Throws<System.FormatException>(() => SoundBank.Parse("a | 1 | 2 | once | hull | 3d | 0 | 9 | 1 | 0 | 0 | none | x")); }

        [Test] public void MixerHasEveryBusAndVolume()
        {
            Assert.IsNotNull(Bank.mixer); Assert.AreEqual(System.Enum.GetNames(typeof(Bus)), Bank.groups.Select(x => x.name).ToArray());
            foreach (var n in new[] { "MasterVol", "EffectsVol", "InterfaceVol", "AmbienceVol", "VoiceVol", "MusicVol", "HullCut", "OutsideCut", "WorldCut", "InsideWet", "InsideDecay", "InsideTreble", "RoomsWet", "RoomsDecay", "RoomsTreble" }) Assert.IsTrue(Bank.mixer.GetFloat(n, out _), n + " is not exposed");
        }

        [Test] public void EveryShipAndPortHasItsOwnSound()
        {
            var g = Load.Assets; string[] Engine(ShipSoundDefinition s) => new[] { s.idle, s.thrust, s.strain, s.boost, s.ignite, s.jet, s.puff, s.reactor, s.creak, s.clamp }; foreach (var s in g.ships) foreach (var id in Engine(s.sound)) Assert.IsNotNull(S(id), id);
            var a = g.starterShip.sound; var b = g.Ship("drayhorse").sound; CollectionAssert.IsEmpty(Engine(a).Intersect(Engine(b)), "the ships share no engine sound"); Assert.Greater(a.spoolUp, b.spoolUp * 2, "the freighter answers more slowly");
            var sites = g.systems.SelectMany(s => s.sites).ToArray(); Assert.GreaterOrEqual(sites.Length, 18); foreach (var s in sites) { Assert.IsNotNull(S(s.sound.bed), s.id); Assert.IsNotNull(S(s.sound.machine), s.id); Assert.IsNotNull(S(s.sound.exterior), s.id); Assert.GreaterOrEqual(s.sound.events.Length, 2, s.id); foreach (var e in s.sound.events) { Assert.IsNotNull(S(e.sound), e.sound); Assert.GreaterOrEqual(e.every.x, 8, e.sound + " would be a nuisance"); Assert.Greater(e.every.y, e.every.x * 1.4f, e.sound + " would be regular"); } }
            // The four recorded ports have clips of their own. The others share those clips, but no two ports use them at the same speed and in the same room.
            var first = sites.Take(4).ToArray(); CollectionAssert.AreEqual(new[] { "kessler7", "anvil", "emberline", "farlight" }, first.Select(s => s.id)); Assert.AreEqual(4, first.Select(s => s.sound.bed).Distinct().Count()); Assert.AreEqual(4, first.Select(s => s.sound.machine).Distinct().Count()); Assert.IsTrue(first.All(s => s.sound.bedPitch == 1 && s.sound.machinePitch == 1), "they sound as they were recorded");
            CollectionAssert.AllItemsAreUnique(sites.Select(s => s.sound)); CollectionAssert.AllItemsAreUnique(sites.Select(s => $"{s.sound.bed} {s.sound.bedPitch}")); CollectionAssert.AllItemsAreUnique(sites.Select(s => $"{s.sound.machine} {s.sound.machinePitch}")); foreach (var s in sites) { Assert.That(s.sound.bedPitch, Is.InRange(0.75f, 1.3f), s.id); Assert.That(s.sound.machinePitch, Is.InRange(0.75f, 1.3f), s.id); }
            var quiet = S(g.systems.SelectMany(s => s.sites).First(s => s.id == "farlight").sound.bed).gain; foreach (var s in first) if (s.id != "farlight") Assert.Less(quiet, S(s.sound.bed).gain * 0.75f, "Farlight is the quiet one");
        }

        /// <summary>Where there is air there is weather to hear, where there is none there is nothing. Mars was silent before this test.</summary>
        [Test] public void EveryWorldWithAirCanBeHeard()
        {
            var worlds = Load.Assets.environments; Assert.GreaterOrEqual(worlds.Length, 9); foreach (var e in worlds) if (e.sky.density > 0.02f) { Assert.IsNotNull(S(e.ambience), $"{e.id} asks for the unknown sound '{e.ambience}'"); Assert.AreEqual(Bus.World, S(e.ambience).bus, e.id); Assert.IsTrue(S(e.ambience).loop, e.id); } else Assert.IsTrue(string.IsNullOrEmpty(e.ambience), $"{e.id} has no air, but asks for '{e.ambience}'");
        }

        /// <summary>Names in code are checked by reading the code, so a typing error cannot hide until somebody listens.</summary>
        [Test] public void EverySoundNamedInCodeExists()
        {
            var ids = new HashSet<string>(Bank.sounds.Select(s => s.id)); var heads = new HashSet<string>(ids.Select(i => i.Split('.')[0])); int n = 0;
            foreach (var f in Directory.GetFiles("Assets/HumanityScattered/Game", "*.cs", SearchOption.AllDirectories)) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), "\"([a-z]+(?:\\.[a-z0-9]+)+)\"")) { string id = m.Groups[1].Value; if (!heads.Contains(id.Split('.')[0])) continue; n++; Assert.IsTrue(ids.Contains(id), $"{id} in {Path.GetFileName(f)}"); }
            Assert.Greater(n, 40);
        }

        [Test] public void SoundFallsOffWithoutJumps()
        {
            Assert.AreEqual(1, Acoustics.Falloff(2, 4, 50)); Assert.AreEqual(0, Acoustics.Falloff(50, 4, 50)); float last = 1; for (float d = 4; d < 50; d += 0.1f) { float v = Acoustics.Falloff(d, 4, 50); Assert.LessOrEqual(v, last); Assert.Less(last - v, 0.03f); last = v; }
            Assert.Less(last, 0.001f); var c = Acoustics.FalloffCurve(4, 50); for (float d = 0; d < 50; d += 0.7f) Assert.AreEqual(Acoustics.Falloff(d, 4, 50), c.Evaluate(d / 50), 0.05f, $"at {d} m");
        }

        [Test] public void DoorsMuffleAndOpenDoorsDoNot()
        {
            var doors = new List<(float, float)> { (3.7f, 0), (-0.3f, 0), (-4.1f, 1) }; Assert.AreEqual(0, Acoustics.Doors(1, 2, doors)); Assert.AreEqual(1, Acoustics.Doors(5, 1, doors)); Assert.AreEqual(2, Acoustics.Doors(5, -6, doors)); Assert.AreEqual(2, Acoustics.Doors(-6, 5, doors));
            Assert.AreEqual(3, Acoustics.Closed(Place.Ship, 5, Place.Hall, 0, doors, 0.55f, 0, 0), "cockpit door, hatch, hall door"); Assert.AreEqual(0, Acoustics.Closed(Place.Ship, 1, Place.Hall, 0, doors, 0.55f, 1, 1)); Assert.AreEqual(1, Acoustics.Closed(Place.Hall, 0, Place.Tunnel, 0, doors, 0.55f, 0, 0)); Assert.AreEqual(Acoustics.Closed(Place.Hall, 0, Place.Ship, -6, doors, 0.55f, 0.5f, 1), Acoustics.Closed(Place.Ship, -6, Place.Hall, 0, doors, 0.55f, 0.5f, 1)); Assert.AreEqual(0, Acoustics.Closed(Place.Outside, 0, Place.Outside, 0, NoDoors, 0, 0, 0));
            Assert.AreEqual(1, Acoustics.Through(0)); Assert.Greater(Acoustics.Through(0.5f), Acoustics.Through(1)); Assert.AreEqual(Acoustics.Open, Acoustics.Cutoff(0)); float was = Acoustics.Open; for (float n = 0.1f; n < 4; n += 0.1f) { float hz = Acoustics.Cutoff(n); Assert.LessOrEqual(hz, was); was = hz; } Assert.Less(Acoustics.Cutoff(1), 1500);
        }

        [Test] public void EngineFollowsTheShipAndTheHeavyOneLags()
        {
            var a = Load.Assets.starterShip.sound; var b = Load.Assets.Ship("drayhorse").sound; float Reach(ShipSoundDefinition s) { var t = new EngineTone(); float time = 0; while (t.power < 0.5f && time < 10) { t.Tick(1, false, s.spoolUp, s.spoolDown, 0.02f); time += 0.02f; } return time; }
            Assert.Less(Reach(a), 0.4f); Assert.Greater(Reach(b), Reach(a) * 2.5f); Assert.AreEqual(0, EngineTone.Demand(0, 0)); Assert.AreEqual(1, EngineTone.Demand(1, 1), 1e-4f); Assert.That(EngineTone.Demand(1, 0), Is.InRange(0.4f, 0.7f), "holding speed is calmer than accelerating"); Assert.AreEqual(0, EngineTone.Demand(0, 1), 1e-4f, "a passive drift is not thrust");
            var x = new EngineTone(); float loud = 0; for (int i = 0; i <= 100; i++) { x.power = i / 100f; float e = x.Idle * x.Idle + x.Thrust * x.Thrust; Assert.That(e, Is.InRange(0.85f, 1.35f), "no hole between idle and thrust"); Assert.GreaterOrEqual(x.Pitch(a.pitch), loud); loud = x.Pitch(a.pitch); }
            x.Tick(0, true, 1, 1, 0.1f); Assert.Greater(x.burn, 0.3f);
        }

        [Test] public void CollisionWarningNeedsRealDanger() { Assert.IsTrue(ShipAudio.Danger(100, 120)); Assert.IsFalse(ShipAudio.Danger(15, 5), "slow work beside a rock"); Assert.IsFalse(ShipAudio.Danger(390, 120), "far away"); Assert.IsFalse(ShipAudio.Danger(50, 9000), "a new rock came into view, nothing moved that fast"); }
        [Test] public void FloorsDecideTheStep() { Assert.AreEqual("step.grate", ShipAudio.StepFor(Mat.Grating)); Assert.AreEqual("step.rubber", ShipAudio.StepFor(Mat.Rubber)); Assert.AreEqual("step.plate", ShipAudio.StepFor(Mat.CabinFloor)); foreach (Mat m in System.Enum.GetValues(typeof(Mat))) Assert.IsNotNull(S(ShipAudio.StepFor(m)), m.ToString()); }
        [Test] public void SlidersReachSilenceAndUnity() { Assert.AreEqual(0, Acoustics.Decibels(1), 1e-4f); Assert.AreEqual(-80, Acoustics.Decibels(0)); Assert.That(Acoustics.Decibels(0.5f), Is.InRange(-12, -7)); }
        [Test] public void MusicKnowsTheSituation() { Assert.AreEqual(MusicContext.Title, MusicDirector.Situation(false, false, false, false)); Assert.AreEqual(MusicContext.Fold, MusicDirector.Situation(true, true, false, false)); Assert.AreEqual(MusicContext.Port, MusicDirector.Situation(true, false, true, false)); Assert.AreEqual(MusicContext.Space, MusicDirector.Situation(true, false, false, false)); foreach (MusicContext c in System.Enum.GetValues(typeof(MusicContext))) Assert.IsTrue(Bank.music.Any(m => m.context == c), c.ToString()); foreach (var m in Bank.music) if (!string.IsNullOrEmpty(m.sound)) Assert.AreEqual(Bus.Music, S(m.sound).bus); }

        [Test] public void GeneratedSoundsStayOutOfThePublicRepository()
        {
            StringAssert.Contains("Assets/HumanityScattered/Audio/Generated", File.ReadAllText(".gitignore")); foreach (var s in Bank.sounds) foreach (var c in s.standIns) StringAssert.DoesNotContain("Generated", AssetDatabase.GetAssetPath(c));
        }
    }
}
