using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HumanityScattered.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace HumanityScattered.EditorTools
{
    /// <summary>Turns Tools/audio/sounds.txt and the clips on disk into the sound bank, and gives ships and settlements their voices.</summary>
    public static partial class ProjectSetup
    {
        const string SoundList = "Tools/audio/sounds.txt", Generated = Root + "Audio/Generated";

        static void BuildSound(GameAssets g)
        {
            var lines = SoundBank.Parse(File.ReadAllText(SoundList)); var synth = Clips(Root + "Audio", false); g.dialogue = Load<TextAsset>("Data/Dialogue/companion.txt"); Audio.DialogueCatalogue.Parse(g.dialogue.text); g.voiceLines = Directory.Exists(Root + "Audio/Voice") ? Clips(Root + "Audio/Voice", false).OrderBy(c => c.Key).Select(c => c.Value).ToArray() : new AudioClip[0]; var made = Directory.Exists(Generated) ? Clips(Generated, true) : new Dictionary<string, AudioClip>();
            var bank = LoadOrCreate<SoundBank>(Root + "Data/Sound/SoundBank.asset"); int stand = 0; var needed = new HashSet<string>(); var changed = new List<string>();
            foreach (var l in lines)
            {
                var s = l.sound; s.clips = made.Where(c => c.Key.StartsWith(s.id + "_") && int.TryParse(c.Key.Substring(s.id.Length + 1), out _)).OrderBy(c => int.Parse(c.Key.Substring(s.id.Length + 1))).Select(c => c.Value).ToArray();
                s.standIns = l.fallback.Select(n => synth.TryGetValue(n, out var c) ? c : throw new FileNotFoundException($"Sound list: {s.id} names the unknown clip {n}")).ToArray(); if (s.clips.Length == 0 && l.takes > 0) stand++;
                foreach (var c in s.clips) Import(c, s, false); foreach (var c in s.standIns) if (needed.Add(c.name)) Import(c, s, true);
            }
            bank.sounds = lines.Select(l => l.sound).ToArray(); bank.mixer = Mixer(out bank.groups);
            bank.music = new[] { new MusicCue { context = MusicContext.Title, sound = "music.drift", volume = 1, fade = 4 }, new MusicCue { context = MusicContext.Space, sound = "music.drift", volume = 0.6f, fade = 10 }, new MusicCue { context = MusicContext.Cruise, sound = "music.drift", volume = 0.75f, fade = 8 }, new MusicCue { context = MusicContext.Port, sound = "", fade = 7 }, new MusicCue { context = MusicContext.Fold, sound = "", fade = 2 } };
            EditorUtility.SetDirty(bank); g.sounds = bank; Debug.Log($"[HS] Sound bank: {bank.sounds.Length} sounds, {bank.sounds.Sum(s => s.clips.Length)} generated clips, {stand} sounds on synthesised stand-ins"); ShipSounds(g); Soundscapes(g);
        }

        static Dictionary<string, AudioClip> Clips(string folder, bool generated) => AssetDatabase.FindAssets("t:AudioClip", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).Where(p => generated == p.StartsWith(Generated)).Distinct().ToDictionary(Path.GetFileNameWithoutExtension, AssetDatabase.LoadAssetAtPath<AudioClip>);

        static void Import(AudioClip c, SoundDefinition s, bool standIn)
        {
            var ai = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(c)); var d = ai.defaultSampleSettings; var so = new SerializedObject(ai); var norm = so.FindProperty("m_Normalize"); bool mono = s.spatial;
            var load = s.loop || c.length > 1.6f ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; bool preload = !standIn; if (d.loadType == load && d.preloadAudioData == preload && ai.forceToMono == mono && ai.loadInBackground && !norm.boolValue && Mathf.Approximately(d.quality, 0.75f)) return;
            norm.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); ai.forceToMono = mono; ai.loadInBackground = true; d.loadType = load; d.preloadAudioData = preload; d.compressionFormat = AudioCompressionFormat.Vorbis; d.quality = 0.75f; ai.defaultSampleSettings = d; ai.SaveAndReimport();
        }

        // ------------------------------------------------------------------ ships
        static void ShipSounds(GameAssets g)
        {
            var light = Data<ShipSoundDefinition>("Sound/Wayfarer Sound", s =>
            {
                s.idle = "ship.wayfarer.idle"; s.thrust = "ship.wayfarer.thrust"; s.strain = "ship.wayfarer.strain"; s.boost = "ship.wayfarer.boost"; s.ignite = "ship.wayfarer.ignite"; s.pitch = new Vector2(0.86f, 1.2f); s.spoolUp = 1.9f; s.spoolDown = 1.3f; s.jet = "ship.wayfarer.rcs"; s.puff = "ship.wayfarer.puff"; s.reactor = "room.reactor.small"; s.creak = "ship.creak.light"; s.clamp = "dock.clamp.light"; s.body = 1; s.vibration = 0.55f; s.creakEvery = new Vector2(50, 130);
                s.cockpit = new AcousticSpace(0.25f, -24, 0.4f); s.cabin = new AcousticSpace(0.3f, -22, 0.3f); s.hold = new AcousticSpace(0.6f, -16, 0.7f); s.engineering = new AcousticSpace(0.5f, -16, 0.8f);
            });
            var heavy = Data<ShipSoundDefinition>("Sound/Drayhorse Sound", s =>
            {
                s.idle = "ship.drayhorse.idle"; s.thrust = "ship.drayhorse.thrust"; s.strain = "ship.drayhorse.strain"; s.boost = "ship.drayhorse.boost"; s.ignite = "ship.drayhorse.ignite"; s.pitch = new Vector2(0.84f, 1.08f); s.spoolUp = 0.55f; s.spoolDown = 0.4f; s.jet = "ship.drayhorse.rcs"; s.puff = "ship.drayhorse.puff"; s.reactor = "room.reactor.large"; s.creak = "ship.creak.heavy"; s.clamp = "dock.clamp.heavy"; s.body = 0.84f; s.vibration = 0.85f; s.creakEvery = new Vector2(30, 80);
                s.cockpit = new AcousticSpace(0.35f, -21, 0.4f); s.cabin = new AcousticSpace(0.4f, -20, 0.35f); s.hold = new AcousticSpace(1.5f, -11, 0.7f); s.engineering = new AcousticSpace(0.9f, -13, 0.8f);
            });
            var miner = Data<ShipSoundDefinition>("Sound/Delver Sound", s =>
            {
                // No clips of its own: the freighter's low idle under the starter's thrust, both moved in pitch, in a hard, short room.
                s.idle = "ship.drayhorse.idle"; s.thrust = "ship.wayfarer.thrust"; s.strain = "ship.drayhorse.strain"; s.boost = "ship.wayfarer.boost"; s.ignite = "ship.drayhorse.ignite"; s.pitch = new Vector2(0.68f, 0.92f); s.spoolUp = 1.2f; s.spoolDown = 1.6f; s.jet = "ship.drayhorse.rcs"; s.puff = "ship.wayfarer.puff"; s.reactor = "room.reactor.large"; s.creak = "ship.creak.heavy"; s.clamp = "dock.clamp.heavy"; s.body = 1.12f; s.vibration = 0.75f; s.creakEvery = new Vector2(24, 60);
                s.cockpit = new AcousticSpace(0.3f, -22, 0.55f); s.cabin = new AcousticSpace(0.3f, -21, 0.5f); s.hold = new AcousticSpace(0.9f, -12, 0.9f); s.engineering = new AcousticSpace(0.7f, -14, 0.9f);
            });
            var fighter = Data<ShipSoundDefinition>("Sound/Shrike Sound", s =>
            {
                s.idle = "ship.shrike.idle"; s.thrust = "ship.shrike.thrust"; s.strain = "ship.wayfarer.strain"; s.boost = "ship.shrike.boost"; s.ignite = "ship.shrike.ignite"; s.pitch = new Vector2(0.88f, 1.3f); s.spoolUp = 3.2f; s.spoolDown = 2.4f; s.jet = "ship.wayfarer.rcs"; s.puff = "ship.wayfarer.puff"; s.reactor = "room.reactor.small"; s.creak = "ship.creak.light"; s.clamp = "dock.clamp.light"; s.body = 0.94f; s.vibration = 0.8f; s.creakEvery = new Vector2(35, 90);
                s.cockpit = new AcousticSpace(0.2f, -23, 0.55f); s.cabin = new AcousticSpace(0.25f, -22, 0.5f); s.hold = new AcousticSpace(0.3f, -20, 0.5f); s.engineering = new AcousticSpace(0.45f, -15, 0.95f);
            });
            var quiet = Data<ShipSoundDefinition>("Sound/Nightjar Sound", s =>
            {
                // No clips of its own either: the fighter's idle slowed to a breath under the starter's thrust, everything damped by soft rooms.
                s.idle = "ship.shrike.idle"; s.thrust = "ship.wayfarer.thrust"; s.strain = "ship.wayfarer.strain"; s.boost = "ship.wayfarer.boost"; s.ignite = "ship.wayfarer.ignite"; s.pitch = new Vector2(0.6f, 0.86f); s.spoolUp = 2.4f; s.spoolDown = 2.0f; s.jet = "ship.wayfarer.rcs"; s.puff = "ship.wayfarer.puff"; s.reactor = "room.reactor.small"; s.creak = "ship.creak.light"; s.clamp = "dock.clamp.light"; s.body = 1.05f; s.vibration = 0.35f; s.creakEvery = new Vector2(70, 160);
                s.cockpit = new AcousticSpace(0.15f, -28, 0.25f); s.cabin = new AcousticSpace(0.18f, -27, 0.25f); s.hold = new AcousticSpace(0.25f, -24, 0.3f); s.engineering = new AcousticSpace(0.35f, -19, 0.6f);
            });
            foreach (var s in g.ships) { s.sound = s.id == "nightjar" ? quiet : s.id == "shrike" ? fighter : s.id == "drayhorse" ? heavy : s.id == "delver" ? miner : light; EditorUtility.SetDirty(s); }
        }

        // ------------------------------------------------------------------ settlements
        static void Soundscapes(GameAssets g)
        {
            SoundEvent E(string sound, float min, float max, bool distant, float volume = 1) => new SoundEvent { sound = sound, every = new Vector2(min, max), distant = distant, volume = volume };
            var all = new Dictionary<string, SoundscapeDefinition>
            {
                ["kessler7"] = Data<SoundscapeDefinition>("Sound/Kessler 7 Soundscape", s => { s.bed = "port.kessler7.bed"; s.machine = "port.kessler7.machine"; s.events = new[] { E("port.kessler7.drill", 30, 70, true), E("port.kessler7.event", 9, 26, true) }; s.hall = new AcousticSpace(1.5f, -11, 0.65f); s.exteriorPitch = 0.92f; }),
                ["anvil"] = Data<SoundscapeDefinition>("Sound/Anvil Landing Soundscape", s => { s.bed = "port.anvil.bed"; s.machine = "port.anvil.machine"; s.events = new[] { E("port.anvil.press", 16, 38, true), E("port.anvil.event", 12, 30, false) }; s.hall = new AcousticSpace(0.7f, -17, 0.15f); s.exteriorPitch = 0.8f; s.exteriorVolume = 0.6f; }),
                ["emberline"] = Data<SoundscapeDefinition>("Sound/Emberline Soundscape", s => { s.bed = "port.emberline.bed"; s.machine = "port.emberline.machine"; s.events = new[] { E("port.emberline.surge", 22, 50, true), E("port.emberline.event", 12, 32, false) }; s.hall = new AcousticSpace(1.1f, -14, 1); s.exteriorPitch = 1.12f; }),
                ["farlight"] = Data<SoundscapeDefinition>("Sound/Farlight Soundscape", s => { s.bed = "port.farlight.bed"; s.machine = "port.farlight.machine"; s.events = new[] { E("port.farlight.hull", 28, 75, true), E("port.farlight.event", 18, 55, false) }; s.hall = new AcousticSpace(2.2f, -13, 0.55f); s.exteriorPitch = 1.02f; s.exteriorVolume = 0.5f; }),
            };
            // The ports of M009. No new recordings: each one is a room of its own, with its own speed and its own neighbours, made of clips that exist.
            void New(string id, string name, string bed, float bedPitch, string machine, float machinePitch, AcousticSpace hall, float outside, float outsideVolume, params SoundEvent[] events) => all[id] = Data<SoundscapeDefinition>("Sound/" + name + " Soundscape", s => { s.bed = "port." + bed + ".bed"; s.bedPitch = bedPitch; s.machine = "port." + machine + ".machine"; s.machinePitch = machinePitch; s.hall = hall; s.exteriorPitch = outside; s.exteriorVolume = outsideVolume; s.events = events; });
            const string drill = "port.kessler7.drill", clank = "port.kessler7.event", press = "port.anvil.press", vent = "port.anvil.event", surge = "port.emberline.surge", relay = "port.emberline.event", hull = "port.farlight.hull", tick = "port.farlight.event";
            New("breakers", "Ceres Breakers", "kessler7", 0.86f, "anvil", 1.12f, new AcousticSpace(1.8f, -10, 0.6f), 0.84f, 1, E(press, 20, 50, true, 0.8f), E(hull, 18, 45, true), E(clank, 10, 28, true));
            New("meridian", "Meridian Cordon", "emberline", 0.84f, "farlight", 0.90f, new AcousticSpace(2.0f, -12, 0.9f), 0.95f, 0.8f, E(relay, 16, 40, false, 0.8f), E(tick, 20, 60, false));
            New("hellas", "Hellas Depot", "farlight", 1.14f, "kessler7", 0.88f, new AcousticSpace(0.8f, -16, 0.35f), 0.88f, 0.55f, E(vent, 25, 60, false, 0.6f), E(tick, 14, 40, false), E(clank, 30, 80, true, 0.7f));
            New("exchange", "Proxima Exchange", "emberline", 1.10f, "kessler7", 1.16f, new AcousticSpace(2.4f, -11, 0.8f), 1.06f, 1, E(clank, 14, 36, true, 0.7f), E(relay, 12, 30, false), E(surge, 60, 140, true, 0.6f));
            New("keelhaven", "Keelhaven", "kessler7", 1.10f, "emberline", 0.86f, new AcousticSpace(2.1f, -9, 0.8f), 1.0f, 1, E(press, 24, 60, true, 0.7f), E(clank, 9, 24, true), E(surge, 40, 90, true, 0.7f));
            New("deeptally", "Deep Tally", "farlight", 0.88f, "kessler7", 1.06f, new AcousticSpace(1.6f, -13, 0.5f), 0.9f, 0.9f, E(drill, 24, 60, true, 0.9f), E(hull, 20, 55, true));
            New("crucible", "Crucible Row", "anvil", 0.86f, "anvil", 0.84f, new AcousticSpace(1.3f, -11, 0.3f), 0.78f, 1, E(press, 8, 22, true), E(vent, 10, 26, false), E(surge, 40, 100, true, 0.7f));
            New("ninefold", "Ninefold Works", "anvil", 1.18f, "emberline", 1.14f, new AcousticSpace(1.5f, -12, 0.75f), 1.08f, 1, E(press, 12, 30, true, 0.6f), E(clank, 10, 26, true), E(relay, 20, 50, false));
            New("greenshore", "Greenhouse Shore", "farlight", 1.22f, "emberline", 1.24f, new AcousticSpace(0.7f, -18, 0.6f), 1.15f, 0.5f, E(relay, 24, 60, false, 0.6f), E(tick, 24, 70, false, 0.7f));
            New("flarewall", "Flarewall", "emberline", 0.94f, "anvil", 0.94f, new AcousticSpace(0.6f, -15, 0.2f), 0.86f, 0.6f, E(surge, 16, 40, true), E(relay, 16, 40, false), E(hull, 40, 100, true, 0.7f));
            New("rimewatch", "Rimewatch", "farlight", 0.96f, "farlight", 1.16f, new AcousticSpace(0.5f, -20, 0.4f), 0.92f, 0.45f, E(hull, 22, 60, true, 0.8f), E(tick, 20, 60, false));
            New("lowerclaims", "Lower Claims", "kessler7", 0.94f, "kessler7", 0.86f, new AcousticSpace(1.3f, -10, 0.45f), 0.88f, 1, E(drill, 14, 34, true), E(clank, 8, 22, true), E(press, 60, 140, true, 0.5f));
            New("halden", "Halden Deep", "farlight", 0.80f, "anvil", 0.76f, new AcousticSpace(2.6f, -12, 0.5f), 0.82f, 0.8f, E(hull, 16, 44, true), E(clank, 26, 70, true, 0.8f));
            New("cloudmill", "Cloudmill", "emberline", 0.90f, "emberline", 0.94f, new AcousticSpace(1.7f, -13, 0.7f), 0.94f, 1, E(vent, 14, 36, false), E(surge, 30, 80, true, 0.8f), E(hull, 40, 90, true, 0.7f));
            foreach (var y in g.systems) foreach (var s in y.sites) { if (!all.TryGetValue(s.id, out var sound)) throw new Exception("No soundscape for " + s.id); s.sound = sound; EditorUtility.SetDirty(s); }
            foreach (var e in g.environments) { e.ambience = e.ambience == "amb_hot" ? "world.hot" : e.ambience; EditorUtility.SetDirty(e); }
        }

        // ------------------------------------------------------------------ mixer
        /// <summary>Unity has no public way to create a mixer, so its own editor classes are called by name. Done once; the asset may be edited by hand afterwards.</summary>
        static AudioMixer Mixer(out AudioMixerGroup[] groups)
        {
            string path = Root + "Data/Sound/Mixer.mixer"; var names = Enum.GetNames(typeof(Bus)); if (!File.Exists(path)) CreateMixer(path);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(path); groups = names.Select(n => mixer.FindMatchingGroups("Master").First(x => x.name == n)).ToArray(); return mixer;
        }

        static void CreateMixer(string path)
        {
            const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static; var asm = typeof(Editor).Assembly; Type T(string n) => asm.GetType("UnityEditor.Audio." + n, true);
            Type tc = T("AudioMixerController"), tg = T("AudioMixerGroupController"), te = T("AudioMixerEffectController"), gp = T("AudioGroupParameterPath"), ep = T("AudioEffectParameterPath"), xp = T("ExposedAudioParameter"), pp = T("AudioParameterPath");
            object Call(object o, string n, params object[] a) => (o is Type t ? t : o.GetType()).GetMethods(F).First(m => m.Name == n && m.GetParameters().Length == a.Length).Invoke(o is Type ? null : o, a); object Get(object o, string n) => o.GetType().GetProperty(n, F).GetValue(o);
            var c = Call(tc, "CreateMixerControllerAtPath", path); var master = Get(c, "masterGroup"); var snap = Get(c, "TargetSnapshot"); var exposed = new List<(object guid, string name)>(); var add = tc.GetMethod("AddExposedParameter", F);
            void Expose(object guid, object where, string name) { add.Invoke(c, new[] { where }); exposed.Add((guid, name)); }
            object Group(string name, object parent) { var x = Call(c, "CreateNewGroup", name, false); Call(c, "AddChildToParent", x, parent); return x; }
            void Volume(object x, string name) { var id = Call(x, "GetGUIDForVolume"); Expose(id, Activator.CreateInstance(gp, F, null, new[] { x, id }, null), name); }
            object Effect(object x, string kind, params (string name, float value)[] p)
            {
                var e = Activator.CreateInstance(te, F, null, new object[] { kind }, null); AssetDatabase.AddObjectToAsset((UnityEngine.Object)e, (UnityEngine.Object)c); Call(e, "PreallocateGUIDs"); int at = ((Array)Get(x, "effects")).Length; Call(x, "InsertEffect", e, at);
                var have = ((Array)Call(T("MixerEffectDefinitions"), "GetEffectParameters", kind)).Cast<object>().Select(o => (string)o.GetType().GetField("name", F).GetValue(o)).ToList(); foreach (var (n, v) in p) { if (!have.Contains(n)) throw new Exception($"{kind} has no {n}, only {string.Join(", ", have)}"); Call(e, "SetValueForParameter", c, snap, n, v); } return e;
            }
            void ExposeEffect(object x, object e, string param, string name) { var id = Call(e, "GetGUIDForParameter", param); Expose(id, Activator.CreateInstance(ep, F, null, new[] { x, e, id }, null), name); }
            void Low(object x, string name, float hz) { var e = Effect(x, "Lowpass Simple", ("Cutoff freq", hz)); ExposeEffect(x, e, "Cutoff freq", name); }
            void Room(object x, string name) { var e = Effect(x, "SFX Reverb", ("Dry Level", 0), ("Room", -2000), ("Room HF", 0), ("Decay Time", 0.5f), ("Decay HF Ratio", 0.6f), ("Reflections", -1200), ("Reflect Delay", 0.012f), ("Reverb", 0), ("Reverb Delay", 0.018f)); ExposeEffect(x, e, "Room", name + "Wet"); ExposeEffect(x, e, "Decay Time", name + "Decay"); ExposeEffect(x, e, "Decay HF Ratio", name + "Treble"); }

            Volume(master, "MasterVol"); Effect(master, "Compressor", ("Threshold", -9), ("Attack", 6), ("Release", 160), ("Make up gain", 0)); // catches sums of loud events; quiet scenes pass untouched
            var effects = Group("Effects", master); Volume(effects, "EffectsVol"); var hull = Group("Hull", effects); Low(hull, "HullCut", 9500); Call(hull, "SetValueForVolume", c, snap, 8f); /* clips are level; a source cannot amplify, and engines must carry the mix */ Room(Group("Inside", effects), "Inside"); Low(Group("Outside", effects), "OutsideCut", 5000);
            var face = Group("Interface", master); Volume(face, "InterfaceVol"); var ambience = Group("Ambience", master); Volume(ambience, "AmbienceVol"); Room(Group("Rooms", ambience), "Rooms"); Low(Group("World", ambience), "WorldCut", 5000);
            Volume(Group("Voice", master), "VoiceVol"); Volume(Group("Music", master), "MusicVol");
            // Unity names new parameters itself; give them the names the game uses
            var list = Array.CreateInstance(xp, exposed.Count); for (int i = 0; i < exposed.Count; i++) { var x = Activator.CreateInstance(xp); xp.GetField("guid", F).SetValue(x, exposed[i].guid); xp.GetField("name", F).SetValue(x, exposed[i].name); list.SetValue(x, i); }
            tc.GetProperty("exposedParameters", F).SetValue(c, list); EditorUtility.SetDirty((UnityEngine.Object)c); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); Debug.Log($"[HS] Created the mixer with {exposed.Count} parameters");
        }
    }
}
