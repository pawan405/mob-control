using System.Linq;
using UnityEngine;

// Generate a variant on the loaded theme's existing playable track.
internal static class ProceduralDungeon
{
    internal static void Generate(GateController[] gates, TrapDamage[] traps, Vector3 forward, int level)
    {
        var random = new System.Random(unchecked(101 + level * 7919));
        var rows = gates.OrderBy(gate => Vector3.Dot(gate.transform.position, forward)).ToArray();
        for (int i = 0; i < rows.Length; i++)
        {
            var first = rows[i];
            if (i + 1 < rows.Length)
            {
                var second = rows[i + 1];
                Vector3 separation = second.transform.position - first.transform.position;
                if (Mathf.Abs(Vector3.Dot(separation, forward)) < 0.8f &&
                    Vector3.ProjectOnPlane(separation, Vector3.up).sqrMagnitude > 0.25f)
                {
                    first.PairGeneratedGate(second, forward);
                    second.PairGeneratedGate(first, forward);
                    i++;
                    if (random.Next(2) == 0) (first, second) = (second, first);
                    second.SetOffer(GateController.GateType.Add, random.Next(5, 9));
                }
            }
            first.SetOffer(GateController.GateType.Add, random.Next(9, 14));
        }

        // Keep the authored road hazards active, including on generated repeats.
        if (traps.Any(trap => trap.gameObject.scene.name == "road")) return;

        // Use only existing hazard placements, so traps stay on their own theme's road.
        var bombs = traps.Where(trap => trap.trapType == TrapDamage.TrapType.Bomb)
            .OrderBy(trap => Vector3.Dot(trap.transform.position, forward)).ToArray();
        if (bombs.Length > 1)
        {
            int mandatory = random.Next(bombs.Length);
            for (int i = 0; i < bombs.Length; i++)
                if (i != mandatory && random.Next(4) == 0)
                    bombs[i].gameObject.SetActive(false);
        }
    }
}
