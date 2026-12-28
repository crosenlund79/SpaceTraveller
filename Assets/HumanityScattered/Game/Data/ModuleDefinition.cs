using System;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Data
{
    /// <summary>What equipment of the anomaly class does that no other does. None: nothing, it works like its data sheet.</summary>
    public enum Quirk { None, Echo, Listener, Lantern }

    [CreateAssetMenu(menuName = "Humanity Scattered/Module")]
    public sealed class ModuleDefinition : ScriptableObject
    {
        public string id, displayName; public MountType type; public MountSize size; public ModuleRole role;
        [TextArea] public string description;
        [Header("Engineering")] public float mass; public float power; public float heat; public float signature;
        [Header("Trade")] public EquipmentTier tier; [Tooltip("Credits, with its standard components")] public int price; [Tooltip("Sold at engineers. Otherwise it can only be found")] public bool forSale = true;
        [Header("Function")] public float thrust; [Tooltip("Boosters: push compared with the standard unit. Engines: cruise speed compared with the standard unit")] public float performance = 1;
        [Tooltip("Scanner reach in metres, seconds per scan, reach for wreck signals in kilometres, seams shown per rock")] public float scanRange; public float scanSeconds, signalKm; public int seams;
        [Tooltip("Recovery reach in metres, speed, and share of the goods that survives")] public float salvageRange; public float salvageRate, efficiency = 1;
        [Tooltip("Shield generators: capacity, points regained per second, and seconds without a hit before that starts")] public float shield; public float shieldRegen, shieldDelay;
        [Tooltip("Sensors of other ships: metres at which a ship with an ordinary signature is noticed, and half of the sector watched in degrees, 0: all round")] public float watch; public float watchArc; [Tooltip("Dampers: share of the signature of drives, of heat, and of power and hull that they take away")] [Range(0, 0.9f)] public float dampEngine; [Range(0, 0.9f)] public float dampHeat, dampField;
        [Tooltip("Armour: points of hull integrity it adds")] public float armour;
        [Tooltip("What it takes, as a part of a large ship, before it fails. 0: by size")] public float structure;
        [Tooltip("Cargo modules: extra units")] public int cargoUnits; [Tooltip("Behaviour that cannot be expressed in numbers. Only for the anomaly class")] public Quirk quirk;
        public ModulePart[] parts;
        public ComponentDefinition[] defaultComponents;
    }
}
