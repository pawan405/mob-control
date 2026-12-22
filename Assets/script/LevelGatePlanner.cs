using System;
using System.Collections.Generic;

using UnityEngine;

public class LevelGatePlanner : MonoBehaviour
{
    public enum GateOperation { Add, Subtract, Multiply, Divide }

    [Serializable]
    public class Section
    {
        public string doorName;

        [Tooltip("Is door se agle door ke beech wale TrapDamage objects.")]
        public TrapDamage[] trapsAfterDoor = new TrapDamage[0];

        [Header("Calculated Result")]
        public string difficulty;
        public int playersEntering;
        public int totalTrapDamage;
        public int targetSurvivors;
        public GateOperation operation;
        public int gateValue;
        public string doorText;
        public int playersAfterDoor;
        public int expectedSurvivors;
    }

    [Header("Level Settings")]
    [Min(1)] public int startingPlayers = 10;
    public Section[] sections = new Section[0];

    [Header("Allowed Door Values")]
    [Range(1, 50)] public int maxAddSubtract = 10;
    [Range(2, 10)] public int maxMultiplyDivide = 5;

    [Header("Survivor Targets Relative To Starting Crowd")]
    [Range(0.1f, 2f)] public float warmupRatio = 0.8f;
    [Range(0.1f, 1f)] public float middleRatio = 0.3f;
    [Range(0.1f, 2f)] public float recoveryRatio = 0.9f;

    [ContextMenu("Calculate Door Values")]
    public void CalculateDoorValues()
    {
        if (sections == null || sections.Length == 0)
        {
            Debug.LogWarning("Sections mein pehle doors add karo.", this);
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject(this, "Calculate Door Values");
#endif

        int players = startingPlayers;
        int middleIndex = sections.Length / 2;
        var countedTraps = new HashSet<TrapDamage>();

        for (int i = 0; i < sections.Length; i++)
        {
            Section section = sections[i];
            section.playersEntering = players;
            section.totalTrapDamage = 0;

            foreach (TrapDamage trap in section.trapsAfterDoor)
            {
                // TrapDamage.alreadyHit ki wajah se ek trap sirf ek baar hit karta hai.
                if (trap != null && countedTraps.Add(trap))
                    section.totalTrapDamage += trap.Damage;
            }

            float ratio;
            if (i == 0 || i < middleIndex)
            {
                section.difficulty = "Warm-up";
                ratio = warmupRatio;
            }
            else if (i == middleIndex)
            {
                section.difficulty = "Tough Middle";
                ratio = middleRatio;
            }
            else
            {
                section.difficulty = "Recovery";
                ratio = recoveryRatio;
            }

            section.targetSurvivors =
                Mathf.Max(1, Mathf.RoundToInt(startingPlayers * ratio));

            if (players == 0)
            {
                section.doorText = "Unreachable";
                section.operation = GateOperation.Add;
                section.gateValue = 0;
                section.playersAfterDoor = 0;
                section.expectedSurvivors = 0;
                continue;
            }

            int bestGap = int.MaxValue;

            // Equal result ho toh pehle check hua door select hota hai.
            for (int value = 2; value <= maxMultiplyDivide; value++)
            {
                TryGate(section, GateOperation.Multiply, value, players * value, ref bestGap);
                TryGate(section, GateOperation.Divide, value, players / value, ref bestGap);
            }

            for (int value = 1; value <= maxAddSubtract; value++)
            {
                TryGate(section, GateOperation.Add, value, players + value, ref bestGap);
                TryGate(section, GateOperation.Subtract, value, players - value, ref bestGap);
            }

            if (section.expectedSurvivors == 0)
            {
                Debug.LogWarning(
                    $"{section.doorName}: Saare traps hit hue toh koi allowed door " +
                    "crowd ko bacha nahi payega. Trap damage kam karo ya door limit badhao.",
                    this);
            }

            players = section.expectedSurvivors;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }

    private static void TryGate(
        Section section, GateOperation operation, int value,
        int playersAfterDoor, ref int bestGap)
    {
        playersAfterDoor = Mathf.Max(0, playersAfterDoor);
        int survivors = Mathf.Max(0, playersAfterDoor - section.totalTrapDamage);
        int gap = Mathf.Abs(survivors - section.targetSurvivors);

        // Koi bhi surviving route, wipeout wale route se better hai.
        if (bestGap != int.MaxValue)
        {
            if (survivors == 0 && section.expectedSurvivors > 0) return;
            if ((survivors > 0) == (section.expectedSurvivors > 0) && gap >= bestGap)
                return;
        }

        bestGap = gap;
        section.operation = operation;
        section.gateValue = value;
        section.playersAfterDoor = playersAfterDoor;
        section.expectedSurvivors = survivors;

        switch (operation)
        {
            case GateOperation.Add: section.doorText = "+" + value; break;
            case GateOperation.Subtract: section.doorText = "-" + value; break;
            case GateOperation.Multiply: section.doorText = "×" + value; break;
            case GateOperation.Divide: section.doorText = "÷" + value; break;
        }
    }
}