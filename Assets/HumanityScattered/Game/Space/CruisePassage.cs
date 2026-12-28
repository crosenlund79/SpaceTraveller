using System.Collections.Generic;
using Unity.Mathematics;

namespace HumanityScattered.Space
{
    /// <summary>
    /// The cruise field carries a ship through loose rock, and only through that. The one dangerous moment is the end of it:
    /// nobody may come out inside an asteroid, or so close in front of one that there is no time left to brake.
    /// </summary>
    public static class CruisePassage
    {
        /// <summary>Metres of free space a ship gets around it when the field collapses, and how far ahead is looked for something to brake for.</summary>
        public const double Room = 60, Ahead = 700;
        /// <summary>Rocks are lumpy: this many radii contain all of one.</summary>
        public const double Lumps = 1.4;

        /// <summary>The nearest free place to where cruise ended. Usually the place itself.</summary>
        public static double3 Clear(double3 at, IReadOnlyList<double4> rocks, double room = Room)
        {
            if (Free(at, rocks, room)) return at; double3 best = at; double nearest = double.MaxValue, most = double.MinValue; double3 roomiest = at;
            // Outwards in shells, in directions spread evenly over a sphere: finds a gap between crowded rocks as well.
            for (double r = 40; r < 2400 && nearest == double.MaxValue; r += 40) for (int i = 0; i < 64; i++)
            {
                double y = 1 - 2 * (i + 0.5) / 64, w = math.sqrt(1 - y * y), a = i * 2.399963229728653; var p = at + new double3(math.cos(a) * w, y, math.sin(a) * w) * r; double gap = Gap(p, rocks); if (gap > most) { most = gap; roomiest = p; } if (gap >= room && r < nearest) { nearest = r; best = p; }
            }
            return nearest < double.MaxValue ? best : roomiest;
        }
        public static bool Free(double3 at, IReadOnlyList<double4> rocks, double room = Room) => Gap(at, rocks) >= room;
        /// <summary>Metres from a place to the nearest rock surface.</summary>
        public static double Gap(double3 at, IReadOnlyList<double4> rocks) { double g = double.MaxValue; for (int i = 0; i < rocks.Count; i++) g = math.min(g, math.distance(at, rocks[i].xyz) - rocks[i].w * Lumps); return g; }

        /// <summary>Speed to come out with: full, or what can still be braked away before the next rock in the way.</summary>
        public static double ExitSpeed(double3 at, double3 dir, double full, double braking, IReadOnlyList<double4> rocks)
        {
            double free = Ahead; for (int i = 0; i < rocks.Count; i++) { double3 to = rocks[i].xyz - at; double along = math.dot(to, dir), r = rocks[i].w * Lumps + 20; if (along <= 0) continue; double off = math.lengthsq(to) - along * along; if (off < r * r) free = math.min(free, along - math.sqrt(r * r - off)); }
            return free >= Ahead ? full : math.min(full, math.sqrt(2 * braking * 0.6 * math.max(0, free - 25)));
        }
    }
}
