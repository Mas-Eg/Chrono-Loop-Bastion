using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;
using ChronoLoop.Domain;
using ChronoLoop.Gameplay;

namespace ChronoLoop
{
    /// <summary>
    /// Heirlooms: the strongest towers of a finished loop are remembered and stand again on the new board.
    /// Pure board logic; the session decides when to capture and restore.
    /// </summary>
    public static class LoopInheritance
    {
        private const int MaxSearchRadius = 3;

        /// <summary>The <paramref name="count"/> highest-level towers on the board (ties: more expensive first, then by position).</summary>
        public static List<InheritedTowerSave> Capture(GridSystem grid, int count, int loopNumber)
        {
            var found = new List<(TowerController tower, Vector2Int cell)>();
            if (grid != null && count > 0)
            {
                foreach (GridCell cell in grid.AllCells)
                {
                    if (cell.Kind != TileKind.Tower || cell.Content == null) continue;
                    TowerController tower = cell.Content.GetComponent<TowerController>();
                    if (tower != null && tower.Data != null && !string.IsNullOrEmpty(tower.Data.id))
                        found.Add((tower, cell.Coordinates));
                }
            }

            found.Sort((a, b) =>
            {
                int byLevel = b.tower.Level.CompareTo(a.tower.Level);
                if (byLevel != 0) return byLevel;
                int byCost = b.tower.Data.buildCost.CompareTo(a.tower.Data.buildCost);
                if (byCost != 0) return byCost;
                int byX = a.cell.x.CompareTo(b.cell.x);
                return byX != 0 ? byX : a.cell.y.CompareTo(b.cell.y);
            });

            var saved = new List<InheritedTowerSave>();
            for (int i = 0; i < found.Count && saved.Count < count; i++)
            {
                saved.Add(new InheritedTowerSave
                {
                    towerId = found[i].tower.Data.id,
                    x = found[i].cell.x,
                    y = found[i].cell.y,
                    level = found[i].tower.Level,
                    fromLoop = loopNumber
                });
            }
            return saved;
        }

        /// <summary>Stands the saved towers on the new board. Returns how many found a place.</summary>
        public static int Restore(GridSystem grid, IReadOnlyList<InheritedTowerSave> saved, IEnumerable<TowerDataSO> catalog)
        {
            if (grid == null || saved == null || saved.Count == 0) return 0;

            int restored = 0;
            foreach (InheritedTowerSave entry in saved)
            {
                TowerDataSO data = Resolve(entry != null ? entry.towerId : null, catalog);
                if (data == null) continue;

                if (!TryFindSpot(grid, new Vector2Int(entry.x, entry.y), out Vector2Int spot)) continue;
                if (!grid.TryPlaceTower(spot, data)) continue;

                TowerController tower = grid.GetCell(spot).Content.GetComponent<TowerController>();
                if (tower != null)
                {
                    tower.RestoreLevel(entry.level);
                    tower.MarkHeirloom(entry.fromLoop);
                }
                restored++;
            }
            return restored;
        }

        /// <summary>Finds a tower definition by id anywhere in the upgrade chains of the catalog.</summary>
        public static TowerDataSO Resolve(string id, IEnumerable<TowerDataSO> catalog)
        {
            if (string.IsNullOrEmpty(id) || catalog == null) return null;
            foreach (TowerDataSO root in catalog)
            {
                int guard = 0;
                for (TowerDataSO tier = root; tier != null && guard < 16; tier = tier.nextTier, guard++)
                    if (tier.id == id) return tier;
            }
            return null;
        }

        private static bool TryFindSpot(GridSystem grid, Vector2Int wanted, out Vector2Int spot)
        {
            spot = wanted;
            if (IsFree(grid, wanted)) return true;

            for (int radius = 1; radius <= MaxSearchRadius; radius++)
            for (int dx = -radius; dx <= radius; dx++)
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (Mathf.Abs(dx) + Mathf.Abs(dy) != radius) continue;
                var candidate = new Vector2Int(wanted.x + dx, wanted.y + dy);
                if (!IsFree(grid, candidate)) continue;
                spot = candidate;
                return true;
            }
            return false;
        }

        private static bool IsFree(GridSystem grid, Vector2Int position)
        {
            if (!grid.InBounds(position) || !grid.CanPlaceTerrain(position)) return false;
            // Keep the generated route clear; it is laid after the heirlooms are restored.
            return grid.Layout == null || !grid.Layout.reserved.Contains(position);
        }
    }
}
