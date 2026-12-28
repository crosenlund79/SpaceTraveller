using System.IO;
using System.Linq;
using HumanityScattered.Dev;
using HumanityScattered.Economy;
using NUnit.Framework;
using UnityEngine;

namespace HumanityScattered.Tests
{
    public sealed class SaveTests
    {
        static string[] Files() => Directory.GetFiles(Path.Combine(Application.dataPath, "../Tools/saves"), "*.json", SearchOption.AllDirectories);

        [Test] public void SavedGamesOfEarlierReleasesLoseNothing()
        {
            var files = Files(); Assert.That(files.Length, Is.GreaterThanOrEqualTo(5)); string copy = Path.Combine(Path.GetTempPath(), "hs-old-save.json");
            foreach (var f in files) { File.Copy(f, copy, true); var s = SaveData.Read(copy); Assert.NotNull(s, f); Assert.Null(AutoPlaytest.Lost(File.ReadAllText(f), JsonUtility.ToJson(s, true)), f); }
            File.Delete(copy);
        }

        [Test] public void AMissingValueIsNoticed() { Assert.AreEqual("\"b\": 2", AutoPlaytest.Lost("{\n \"a\": 1,\n \"b\": 2\n}", "{\n \"a\": 1,\n \"new\": 5,\n \"b\": 3\n}")); }
    }
}
