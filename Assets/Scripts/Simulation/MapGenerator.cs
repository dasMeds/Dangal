using System;
using System.Collections.Generic;
using Dangal.Core;

namespace Dangal.Simulation
{
    public sealed class GeneratedHexData
    {
        public HexOffsetCoord Coord;
        public TerrainType BaseTerrain;
        public bool IsKampamentoA;
        public bool IsKampamentoB;
    }

    public sealed class GeneratedMap
    {
        public int Seed;
        public bool Mirrored;
        public GeneratedHexData[] Hexes = new GeneratedHexData[GameConstants.TotalHexes];

        public GeneratedHexData Get(HexOffsetCoord c) => Hexes[c.ToIndex()];
    }

    /// <summary>
    /// Deterministic V1.1 14x13 (182 hex) Map Generator.
    /// Guarantees exact distribution: 70 Kapatagan, 30 Burol, 24 Ilog (2-4 hex segments),
    /// 30 Kasukalan, 28 Baryo (14 top half, 14 bottom half, non-adjacent, >=3 from Kampamentos).
    /// </summary>
    public static class MapGenerator
    {
        public static readonly HexOffsetCoord KampamentoACoord =
            new HexOffsetCoord(GameConstants.KampamentoACol, GameConstants.KampamentoARow);

        public static readonly HexOffsetCoord KampamentoBCoord =
            new HexOffsetCoord(GameConstants.KampamentoBCol, GameConstants.KampamentoBRow);

        public static GeneratedMap Generate(int seed, bool mirrored = false)
        {
            for (int attempt = 0; attempt < 250; attempt++)
            {
                var rng = new Random(unchecked(seed + attempt * 7919));
                var map = mirrored ? TryGenerateMirrored(seed, rng) : TryGenerateAsymmetric(seed, rng);
                if (map != null)
                    return map;
            }

            throw new InvalidOperationException($"MapGenerator failed to produce a valid map for seed {seed} (mirrored={mirrored}).");
        }

        private static bool IsTopHalf(HexOffsetCoord c)
        {
            // Exact 91-hex split: rows 0..5 (84) + row 6 cols 0..6 (7) = 91 hexes
            return c.Row < 6 || (c.Row == 6 && c.Col < 7);
        }

        private static GeneratedMap CreateBlankMap(int seed, bool mirrored)
        {
            var map = new GeneratedMap { Seed = seed, Mirrored = mirrored };
            for (int i = 0; i < GameConstants.TotalHexes; i++)
            {
                var coord = HexOffsetCoord.FromIndex(i);
                map.Hexes[i] = new GeneratedHexData
                {
                    Coord = coord,
                    BaseTerrain = TerrainType.Kapatagan,
                    IsKampamentoA = coord == KampamentoACoord,
                    IsKampamentoB = coord == KampamentoBCoord
                };
            }
            return map;
        }

        private static GeneratedMap TryGenerateAsymmetric(int seed, Random rng)
        {
            var map = CreateBlankMap(seed, false);
            var assigned = new bool[GameConstants.TotalHexes];

            // 1. Kampamentos on Kapatagan
            assigned[KampamentoACoord.ToIndex()] = true;
            assigned[KampamentoBCoord.ToIndex()] = true;
            int kapataganRemaining = GameConstants.KapataganCount - 2;
            int burolRemaining = GameConstants.BurolCount;
            int kasukalanRemaining = GameConstants.KasukalanCount;

            // 2. 6 hexes adjacent to each Kampamento must be Kapatagan or Burol
            var kampNeighbors = new List<HexOffsetCoord>();
            kampNeighbors.AddRange(KampamentoACoord.GetNeighbors());
            kampNeighbors.AddRange(KampamentoBCoord.GetNeighbors());
            foreach (var n in kampNeighbors)
            {
                int idx = n.ToIndex();
                if (assigned[idx]) continue;
                assigned[idx] = true;
                // ~25% Burol, 75% Kapatagan around Kampamentos
                if (burolRemaining > 0 && rng.NextDouble() < 0.25)
                {
                    map.Hexes[idx].BaseTerrain = TerrainType.Burol;
                    burolRemaining--;
                }
                else
                {
                    map.Hexes[idx].BaseTerrain = TerrainType.Kapatagan;
                    kapataganRemaining--;
                }
            }

            // 3. Place 28 Baryos: 14 top half, 14 bottom half, non-adjacent, >=3 from both Kampamentos
            var topCandidates = new List<HexOffsetCoord>();
            var bottomCandidates = new List<HexOffsetCoord>();
            for (int i = 0; i < GameConstants.TotalHexes; i++)
            {
                if (assigned[i]) continue;
                var c = HexOffsetCoord.FromIndex(i);
                if (c.DistanceTo(KampamentoACoord) < GameConstants.MinBaryoDistanceFromKampamento ||
                    c.DistanceTo(KampamentoBCoord) < GameConstants.MinBaryoDistanceFromKampamento)
                    continue;
                if (IsTopHalf(c)) topCandidates.Add(c);
                else bottomCandidates.Add(c);
            }

            var baryos = new HashSet<HexOffsetCoord>();
            if (!PlaceNonAdjacentBaryos(topCandidates, GameConstants.BaryoPerHalfCount, baryos, assigned, map, rng))
                return null;
            if (!PlaceNonAdjacentBaryos(bottomCandidates, GameConstants.BaryoPerHalfCount, baryos, assigned, map, rng))
                return null;

            // 4. Place 24 Ilog hexes in connected segments of 2-4 hexes (no 1-hex puddles)
            if (!PlaceRiverSegments(GameConstants.IlogCount, assigned, map, rng, allowMirror: false))
                return null;

            // 5. Fill remaining unassigned hexes with exact remaining Kapatagan, Burol, Kasukalan
            var pool = new List<TerrainType>(kapataganRemaining + burolRemaining + kasukalanRemaining);
            for (int i = 0; i < kapataganRemaining; i++) pool.Add(TerrainType.Kapatagan);
            for (int i = 0; i < burolRemaining; i++) pool.Add(TerrainType.Burol);
            for (int i = 0; i < kasukalanRemaining; i++) pool.Add(TerrainType.Kasukalan);
            Shuffle(pool, rng);

            int p = 0;
            for (int i = 0; i < GameConstants.TotalHexes; i++)
            {
                if (assigned[i]) continue;
                map.Hexes[i].BaseTerrain = pool[p++];
                assigned[i] = true;
            }

            return p == pool.Count && ValidateMap(map) ? map : null;
        }

        private static GeneratedMap TryGenerateMirrored(int seed, Random rng)
        {
            var map = CreateBlankMap(seed, true);
            var assigned = new bool[GameConstants.TotalHexes];

            // 1. Kampamentos
            assigned[KampamentoACoord.ToIndex()] = true;
            assigned[KampamentoBCoord.ToIndex()] = true;
            int halfKapatagan = (GameConstants.KapataganCount / 2) - 1; // 34
            int halfBurol = GameConstants.BurolCount / 2;            // 15
            int halfKasukalan = GameConstants.KasukalanCount / 2;    // 15

            // 2. Kampamento A neighbors mirrored to B
            foreach (var n in KampamentoACoord.GetNeighbors())
            {
                var m = n.Mirrored180();
                if (assigned[n.ToIndex()]) continue;
                TerrainType t = (halfBurol > 0 && rng.NextDouble() < 0.25) ? TerrainType.Burol : TerrainType.Kapatagan;
                if (t == TerrainType.Burol) halfBurol--; else halfKapatagan--;
                map.Hexes[n.ToIndex()].BaseTerrain = t;
                map.Hexes[m.ToIndex()].BaseTerrain = t;
                assigned[n.ToIndex()] = true;
                assigned[m.ToIndex()] = true;
            }

            // 3. 14 Baryos in top half, mirrored to bottom half (must not be adjacent to any existing Baryo including mirrors)
            var topCandidates = new List<HexOffsetCoord>();
            for (int i = 0; i < GameConstants.TotalHexes; i++)
            {
                if (assigned[i]) continue;
                var c = HexOffsetCoord.FromIndex(i);
                if (!IsTopHalf(c)) continue;
                if (c.DistanceTo(KampamentoACoord) < GameConstants.MinBaryoDistanceFromKampamento ||
                    c.DistanceTo(KampamentoBCoord) < GameConstants.MinBaryoDistanceFromKampamento)
                    continue;
                topCandidates.Add(c);
            }

            var baryos = new HashSet<HexOffsetCoord>();
            if (!PlaceMirroredBaryos(topCandidates, GameConstants.BaryoPerHalfCount, baryos, assigned, map, rng))
                return null;

            // 4. 12 Ilog hexes in top half in 2-4 hex segments, mirrored to bottom half
            if (!PlaceRiverSegments(GameConstants.IlogCount / 2, assigned, map, rng, allowMirror: true))
                return null;

            // 5. Fill remaining top half hexes and mirror
            var pool = new List<TerrainType>(halfKapatagan + halfBurol + halfKasukalan);
            for (int i = 0; i < halfKapatagan; i++) pool.Add(TerrainType.Kapatagan);
            for (int i = 0; i < halfBurol; i++) pool.Add(TerrainType.Burol);
            for (int i = 0; i < halfKasukalan; i++) pool.Add(TerrainType.Kasukalan);
            Shuffle(pool, rng);

            int p = 0;
            for (int i = 0; i < GameConstants.TotalHexes; i++)
            {
                if (assigned[i]) continue;
                var c = HexOffsetCoord.FromIndex(i);
                if (!IsTopHalf(c)) continue;
                var m = c.Mirrored180();
                TerrainType t = pool[p++];
                map.Hexes[c.ToIndex()].BaseTerrain = t;
                map.Hexes[m.ToIndex()].BaseTerrain = t;
                assigned[c.ToIndex()] = true;
                assigned[m.ToIndex()] = true;
            }

            return p == pool.Count && ValidateMap(map) ? map : null;
        }

        private static bool PlaceNonAdjacentBaryos(
            List<HexOffsetCoord> candidates,
            int targetCount,
            HashSet<HexOffsetCoord> placed,
            bool[] assigned,
            GeneratedMap map,
            Random rng)
        {
            Shuffle(candidates, rng);
            int count = 0;
            foreach (var c in candidates)
            {
                if (assigned[c.ToIndex()]) continue;
                bool adj = false;
                foreach (var n in c.GetNeighbors())
                {
                    if (placed.Contains(n)) { adj = true; break; }
                }
                if (adj) continue;

                placed.Add(c);
                assigned[c.ToIndex()] = true;
                map.Hexes[c.ToIndex()].BaseTerrain = TerrainType.Baryo;
                count++;
                if (count == targetCount) return true;
            }
            return false;
        }

        private static bool PlaceMirroredBaryos(
            List<HexOffsetCoord> topCandidates,
            int targetCount,
            HashSet<HexOffsetCoord> placed,
            bool[] assigned,
            GeneratedMap map,
            Random rng)
        {
            Shuffle(topCandidates, rng);
            int count = 0;
            foreach (var c in topCandidates)
            {
                var m = c.Mirrored180();
                if (assigned[c.ToIndex()] || assigned[m.ToIndex()]) continue;
                if (c.DistanceTo(m) <= 1) continue; // Cannot be adjacent to own mirror

                bool adj = false;
                foreach (var n in c.GetNeighbors())
                {
                    if (placed.Contains(n)) { adj = true; break; }
                }
                if (!adj)
                {
                    foreach (var n in m.GetNeighbors())
                    {
                        if (placed.Contains(n)) { adj = true; break; }
                    }
                }
                if (adj) continue;

                placed.Add(c);
                placed.Add(m);
                assigned[c.ToIndex()] = true;
                assigned[m.ToIndex()] = true;
                map.Hexes[c.ToIndex()].BaseTerrain = TerrainType.Baryo;
                map.Hexes[m.ToIndex()].BaseTerrain = TerrainType.Baryo;
                count++;
                if (count == targetCount) return true;
            }
            return false;
        }

        private static bool PlaceRiverSegments(
            int totalIlogNeeded,
            bool[] assigned,
            GeneratedMap map,
            Random rng,
            bool allowMirror)
        {
            int remaining = totalIlogNeeded;
            var allIlog = new HashSet<HexOffsetCoord>();

            int guard = 0;
            while (remaining > 0 && guard++ < 200)
            {
                int segLen;
                if (remaining <= 4) segLen = remaining;
                else if (remaining == 5) segLen = rng.Next(2, 4); // 2 or 3 so remainder is 3 or 2
                else segLen = rng.Next(GameConstants.MinIlogSegmentLength, GameConstants.MaxIlogSegmentLength + 1);

                var candidates = new List<HexOffsetCoord>();
                for (int i = 0; i < GameConstants.TotalHexes; i++)
                {
                    if (assigned[i]) continue;
                    var c = HexOffsetCoord.FromIndex(i);
                    if (allowMirror && !IsTopHalf(c)) continue;
                    // Keep separate river clusters non-adjacent to avoid huge blobs when possible
                    bool touchesRiver = false;
                    foreach (var n in c.GetNeighbors())
                    {
                        if (allIlog.Contains(n)) { touchesRiver = true; break; }
                    }
                    if (!touchesRiver) candidates.Add(c);
                }

                if (candidates.Count == 0) return false;
                var start = candidates[rng.Next(candidates.Count)];
                var seg = new List<HexOffsetCoord> { start };
                var segSet = new HashSet<HexOffsetCoord> { start };

                while (seg.Count < segLen)
                {
                    var tip = seg[seg.Count - 1];
                    var nextOpts = new List<HexOffsetCoord>();
                    foreach (var n in tip.GetNeighbors())
                    {
                        if (assigned[n.ToIndex()] || segSet.Contains(n)) continue;
                        if (allowMirror && (!IsTopHalf(n) || n == start.Mirrored180())) continue;
                        bool touchesOther = false;
                        foreach (var nn in n.GetNeighbors())
                        {
                            if (allIlog.Contains(nn)) { touchesOther = true; break; }
                        }
                        if (!touchesOther) nextOpts.Add(n);
                    }
                    if (nextOpts.Count == 0) break;
                    var chosen = nextOpts[rng.Next(nextOpts.Count)];
                    seg.Add(chosen);
                    segSet.Add(chosen);
                }

                if (seg.Count < GameConstants.MinIlogSegmentLength)
                    continue;

                foreach (var h in seg)
                {
                    assigned[h.ToIndex()] = true;
                    map.Hexes[h.ToIndex()].BaseTerrain = TerrainType.Ilog;
                    allIlog.Add(h);
                    if (allowMirror)
                    {
                        var m = h.Mirrored180();
                        assigned[m.ToIndex()] = true;
                        map.Hexes[m.ToIndex()].BaseTerrain = TerrainType.Ilog;
                        allIlog.Add(m);
                    }
                }
                remaining -= seg.Count;
            }

            return remaining == 0;
        }

        public static bool ValidateMap(GeneratedMap map)
        {
            if (map == null || map.Hexes == null || map.Hexes.Length != GameConstants.TotalHexes)
                return false;

            int kap = 0, bur = 0, ilog = 0, kas = 0, bar = 0;
            int topBar = 0, botBar = 0;

            for (int i = 0; i < GameConstants.TotalHexes; i++)
            {
                var h = map.Hexes[i];
                switch (h.BaseTerrain)
                {
                    case TerrainType.Kapatagan: kap++; break;
                    case TerrainType.Burol: bur++; break;
                    case TerrainType.Ilog: ilog++; break;
                    case TerrainType.Kasukalan: kas++; break;
                    case TerrainType.Baryo:
                        bar++;
                        if (IsTopHalf(h.Coord)) topBar++; else botBar++;
                        if (h.Coord.DistanceTo(KampamentoACoord) < GameConstants.MinBaryoDistanceFromKampamento ||
                            h.Coord.DistanceTo(KampamentoBCoord) < GameConstants.MinBaryoDistanceFromKampamento)
                            return false;
                        foreach (var n in h.Coord.GetNeighbors())
                        {
                            if (map.Get(n).BaseTerrain == TerrainType.Baryo)
                                return false;
                        }
                        break;
                }

                if (h.BaseTerrain == TerrainType.Ilog)
                {
                    bool hasRiverNeighbor = false;
                    foreach (var n in h.Coord.GetNeighbors())
                    {
                        if (map.Get(n).BaseTerrain == TerrainType.Ilog)
                        {
                            hasRiverNeighbor = true;
                            break;
                        }
                    }
                    if (!hasRiverNeighbor) return false;
                }
            }

            if (kap != GameConstants.KapataganCount ||
                bur != GameConstants.BurolCount ||
                ilog != GameConstants.IlogCount ||
                kas != GameConstants.KasukalanCount ||
                bar != GameConstants.BaryoCount ||
                topBar != GameConstants.BaryoPerHalfCount ||
                botBar != GameConstants.BaryoPerHalfCount)
                return false;

            if (map.Get(KampamentoACoord).BaseTerrain != TerrainType.Kapatagan ||
                map.Get(KampamentoBCoord).BaseTerrain != TerrainType.Kapatagan)
                return false;

            foreach (var n in KampamentoACoord.GetNeighbors())
            {
                var t = map.Get(n).BaseTerrain;
                if (t != TerrainType.Kapatagan && t != TerrainType.Burol) return false;
            }
            foreach (var n in KampamentoBCoord.GetNeighbors())
            {
                var t = map.Get(n).BaseTerrain;
                if (t != TerrainType.Kapatagan && t != TerrainType.Burol) return false;
            }

            return true;
        }

        private static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
