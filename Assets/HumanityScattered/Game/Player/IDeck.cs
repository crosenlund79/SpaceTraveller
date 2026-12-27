using HumanityScattered.Data;
using HumanityScattered.Voxels;
using Unity.Mathematics;
using UnityEngine;

namespace HumanityScattered.Player
{
    /// <summary>A place behind the ship's own hatch: the concourse of a settlement, or the inside of a boarded ship.</summary>
    public interface IDeck
    {
        /// <summary>Position in the place, whose floor begins at z = 0, from a position in the ship.</summary>
        Vector3 From(Vector3 ship, ShipDefinition d); bool Blocked(float3 lo, float3 hi); Mat MatAt(float3 p); /* the first door, for sound */ float EntryZ { get; } float EntryOpen { get; }
    }
}
