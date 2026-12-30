using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Build a deterministic variation using the loaded theme's authored track.
internal static class ProceduralDungeon
{
    private sealed class Row
    {
        internal readonly List<GateController> Gates = new List<GateController>();
        internal float Progress;
        internal bool Protected;
    }

    internal static void Generate(GateController[] gates, TrapDamage[] traps, Vector3 forward, int level)
    {
        forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.01f || gates.Length == 0) return;
        var random = new System.Random(unchecked(101 + level * 7919));
        var rows = new List<Row>();
        foreach (var gate in gates.Where(g => g && g.gameObject.activeInHierarchy)
                     .OrderBy(g => Vector3.Dot(g.transform.position, forward)))
        {
            float progress = Vector3.Dot(gate.transform.position, forward);
            if (rows.Count == 0 || Mathf.Abs(rows[rows.Count - 1].Progress - progress) > 0.8f)
                rows.Add(new Row { Progress = progress });
            Row row = rows[rows.Count - 1];
            row.Gates.Add(gate);
            row.Protected |= IsSpecial(gate.transform);
        }

        // Keep encounter and finish gates in their authored positions.
        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            if (row.Gates.Count != 2 || row.Protected) continue;
            row.Gates[0].PairGeneratedGate(row.Gates[1], forward);
            row.Gates[1].PairGeneratedGate(row.Gates[0], forward);
            var left = row.Gates[0];
            var right = row.Gates[1];
            if (random.Next(2) == 0) (left, right) = (right, left);
            if (random.Next(3) == 0) left.SetOffer(GateController.GateType.Multiply, 2);
            else left.SetOffer(GateController.GateType.Add, random.Next(7, 13));
            if (random.Next(2) == 0) right.SetOffer(GateController.GateType.Subtract, random.Next(1, 4));
            else right.SetOffer(GateController.GateType.Add, random.Next(2, 7));
        }

        // Remove complete optional pairs so a surviving lane cannot grant a second reward.
        var optional = Enumerable.Range(1, Mathf.Max(0, rows.Count - 2))
            .Where(i => !rows[i].Protected && rows[i].Gates.Count == 2 &&
                rows[i].Gates.All(g => g.GetComponentsInChildren<GateController>(true).Length == 1 &&
                    g.GetComponentsInChildren<TrapDamage>(true).Length == 0))
            .OrderBy(_ => random.Next()).ToList();
        int remove = Mathf.Min(optional.Count, Mathf.Min(2, Mathf.Max(0, (rows.Count - 3) / 2)));
        var removed = new HashSet<int>();
        foreach (int index in optional.Take(remove))
        {
            foreach (var gate in rows[index].Gates) gate.gameObject.SetActive(false);
            removed.Add(index);
        }

        // Shift whole rows along flat bridge tracks while keeping lane alignment.
        // Other themes retain their authored positions until a surface can be verified.
        string scene = gates[0].gameObject.scene.name;
        bool flatBridge = scene == "level1" || scene == "level2" || scene == "LEVEL 3" || scene == "Level4";
        int moved = 0;
        if (flatBridge)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                if (removed.Contains(i) || row.Protected || row.Gates.Count != 2) continue;
                float before = i > 0 ? row.Progress - rows[i - 1].Progress : 12f;
                float after = i + 1 < rows.Count ? rows[i + 1].Progress - row.Progress : 12f;
                float limit = Mathf.Min(7f, Mathf.Min(before, after) * 0.23f);
                if (limit < 1f) continue;
                float shift = limit * (random.Next(2) == 0 ? -1f : 1f) * (0.55f + 0.45f * (float)random.NextDouble());
                foreach (var gate in row.Gates) gate.transform.position += forward * shift;
                moved++;
            }
        }

        // Keep the theme's hazards, and vary optional bombs without removing the last one.
        if (scene != "road")
        {
            var bombs = traps.Where(t => t && t.trapType == TrapDamage.TrapType.Bomb && !IsSpecial(t.transform))
                .OrderBy(t => Vector3.Dot(t.transform.position, forward)).ToArray();
            if (bombs.Length > 1)
            {
                int mandatory = random.Next(bombs.Length);
                for (int i = 0; i < bombs.Length; i++)
                    if (i != mandatory && random.Next(4) == 0) bombs[i].gameObject.SetActive(false);
            }
        }
        Physics.SyncTransforms();
        Debug.Log($"Generated level {level} using {scene}: {removed.Count} optional rows removed, {moved} rows moved.");
    }

    private static bool IsSpecial(Transform item)
    {
        for (Transform t = item; t; t = t.parent)
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("enemy") || n.Contains("boss") || n.Contains("final") ||
                t.GetComponent<BossCollision>() || t.GetComponent<EnemyBunchCollision>()) return true;
        }
        return false;
    }
}
