using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GateController : MonoBehaviour
{
    public enum GateType { Add, Subtract, Multiply, Divide }

    [Header("Gate Settings")]
    public GateType gateType = GateType.Add;
    [Min(1)] public int value = 5;
    [SerializeField] private GateController pairedGate;

    private bool activated;
    private bool rowsConfigured;
    private GateController generatedPartner;
    private GateRow row;
    private float lane;

    private sealed class GateRow
    {
        internal readonly List<GateController> Gates = new List<GateController>();
        internal GateController Leader;
        internal CrowdManager Crowd;
        internal PlayerControl Player;
        internal Rigidbody Body;
        internal Vector3 Forward;
        internal Vector3 Lateral;
        internal float Progress;
        internal bool Spent;
    }

    private void Awake()
    {
        // Keep prefab labels in sync with their serialized gate values.
        if (gameObject.scene.name == "desert" || gameObject.scene.name == "road")
            SetOffer(gateType, value);
    }

    private void Start()
    {
        if (rowsConfigured) return;
        Scene scene = gameObject.scene;
        var roots = scene.GetRootGameObjects();
        var crowd = roots.SelectMany(root => root.GetComponentsInChildren<CrowdManager>())
            .FirstOrDefault(item => item.GetComponent<PlayerControl>());
        if (!crowd || !crowd.TryGetComponent(out PlayerControl player)) return;

        Vector3 forward = player.followSpawnHeading
            ? Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized
            : Vector3.forward;
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;

        var gates = roots.SelectMany(root => root.GetComponentsInChildren<GateController>())
            .Where(gate => gate.isActiveAndEnabled).ToArray();
        ConfigureRows(gates, crowd, player, forward);
    }

    private static void ConfigureRows(GateController[] gates, CrowdManager crowd,
        PlayerControl player, Vector3 forward)
    {
        Vector3 lateral = Vector3.Cross(Vector3.up, forward).normalized;
        var indices = new Dictionary<GateController, int>();
        var parent = new int[gates.Length];
        var centers = new Vector3[gates.Length];
        for (int i = 0; i < gates.Length; i++)
        {
            indices[gates[i]] = i;
            parent[i] = i;
            centers[i] = gates[i].GateCenter();
        }

        int Find(int index)
        {
            while (parent[index] != index)
            {
                parent[index] = parent[parent[index]];
                index = parent[index];
            }
            return index;
        }

        void Join(int a, int b)
        {
            int rootA = Find(a);
            int rootB = Find(b);
            if (rootA != rootB) parent[rootB] = rootA;
        }

        // Respect authored and generated pairs, then find unlinked lanes at the same row.
        for (int i = 0; i < gates.Length; i++)
        {
            var linked = gates[i].generatedPartner ? gates[i].generatedPartner : gates[i].pairedGate;
            if (linked && indices.TryGetValue(linked, out int other)) Join(i, other);
            for (int j = 0; j < i; j++)
            {
                Vector3 separation = centers[i] - centers[j];
                float along = Mathf.Abs(Vector3.Dot(separation, forward));
                float across = Mathf.Abs(Vector3.Dot(separation, lateral));
                bool adjacentLanes = across >= 0.75f;
                bool duplicateGate = across < 0.25f && along < 0.25f;
                if (along <= 1.25f && (adjacentLanes || duplicateGate)) Join(i, j);
            }
        }

        var groups = new Dictionary<int, GateRow>();
        crowd.TryGetComponent(out Rigidbody body);
        float start = Vector3.Dot(body ? body.position : crowd.transform.position, forward);
        for (int i = 0; i < gates.Length; i++)
        {
            int key = Find(i);
            if (!groups.TryGetValue(key, out var group))
            {
                group = new GateRow
                {
                    Crowd = crowd, Player = player, Body = body,
                    Forward = forward, Lateral = lateral
                };
                groups.Add(key, group);
            }
            var gate = gates[i];
            gate.rowsConfigured = true;
            gate.row = group;
            gate.lane = Vector3.Dot(centers[i], lateral);
            group.Gates.Add(gate);
            group.Progress += Vector3.Dot(centers[i], forward);
            group.Spent |= gate.activated;
        }

        foreach (var group in groups.Values)
        {
            group.Progress /= group.Gates.Count;
            group.Leader = group.Gates[0];
            // Gates already behind the spawn should never grant a reward.
            if (group.Gates.Count > 1 && group.Progress < start - 0.5f)
                group.Spent = true;
            if (group.Spent)
                foreach (var gate in group.Gates) gate.LockGate();
        }
    }

    private void FixedUpdate()
    {
        if (row != null && !row.Leader) row.Leader = this;
        if (row == null || row.Gates.Count < 2 || row.Leader != this || row.Spent ||
            !row.Crowd || !row.Player || !row.Player.enabled || row.Crowd.CurrentCount <= 0) return;

        Vector3 position = row.Body ? row.Body.position : row.Crowd.transform.position;
        if (Vector3.Dot(position, row.Forward) < row.Progress) return;

        // The crowd root chooses the nearest lane, regardless of which runner touched first.
        float center = Vector3.Dot(position, row.Lateral);
        GateController chosen = null;
        float best = float.PositiveInfinity;
        foreach (var gate in row.Gates)
        {
            if (!gate || !gate.isActiveAndEnabled) continue;
            float distance = Mathf.Abs(center - gate.lane);
            if (distance < best || (distance == best && (!chosen || gate.lane < chosen.lane)))
            {
                chosen = gate;
                best = distance;
            }
        }

        row.Spent = true;
        foreach (var gate in row.Gates)
            if (gate) gate.LockGate();
        if (chosen) chosen.ApplyToCrowd(row.Crowd);
    }

    internal void PairGeneratedGate(GateController partner, Vector3 forward)
    {
        generatedPartner = partner;
    }

    internal void SetOffer(GateType operation, int amount)
    {
        gateType = operation;
        value = amount;
        string prefix;
        switch (operation)
        {
            case GateType.Multiply: prefix = "X"; break;
            case GateType.Divide: prefix = "/"; break;
            case GateType.Subtract: prefix = "-"; break;
            default: prefix = "+"; break;
        }
        foreach (var label in GetComponentsInChildren<TMPro.TMP_Text>(true))
            label.text = prefix + amount;
        foreach (var label in GetComponentsInChildren<UnityEngine.UI.Text>(true))
            label.text = prefix + amount;
    }

    private void LockGate()
    {
        activated = true;
        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (activated || (row != null && row.Gates.Count > 1)) return;
        var crowd = other.GetComponentInParent<CrowdManager>();
        if (!crowd) return;
        LockGate();
        ApplyToCrowd(crowd);
    }

    private void OnTriggerStay(Collider other)
    {
        if (!activated && (row == null || row.Gates.Count == 1))
            OnTriggerEnter(other);
    }

    private void ApplyToCrowd(CrowdManager crowd)
    {
        int before = crowd.CurrentCount;
        GameplayAudio.Play(gateType == GateType.Add || gateType == GateType.Multiply
            ? GameplayAudio.Cue.GateReward : GameplayAudio.Cue.GateLoss);

        if (gameObject.scene.name == "Desert 1")
        {
            for (var door = transform; door.parent; door = door.parent)
            {
                if (door.parent.name != "final_gate") continue;
                foreach (var shooter in FindObjectsByType<BossGunAttack>(FindObjectsSortMode.None))
                    if (shooter.gameObject.scene == gameObject.scene)
                        shooter.Arm(crowd, door.position);
                break;
            }
        }

        switch (gateType)
        {
            case GateType.Add:
                crowd.AddPlayers(value);
                break;

            case GateType.Subtract:
                crowd.RemovePlayers(value);
                break;

            case GateType.Multiply:
                crowd.MultiplyPlayers(value);
                break;

            case GateType.Divide:
                crowd.DividePlayers(value);
                break;
        }

        if (gameObject.scene.name == "level2" && transform.parent &&
            transform.parent.name == "Final_gate" && crowd.CurrentCount > 0)
        {
            var bridge = transform.parent.parent.Find("bridge_small (18)");
            if (bridge && bridge.TryGetComponent(out Renderer deck))
            {
                foreach (var bunch in FindObjectsByType<EnemyBunchCollision>(FindObjectsSortMode.None))
                    if (bunch.gameObject.scene == gameObject.scene)
                        bunch.ApproachBridge(crowd.transform, transform.position.z, deck);
            }
        }

        Debug.Log(
            "Gate: " + gameObject.name +
            " | ID: " + GetEntityId()+
            " | Before: " + before +
            " | After: " + crowd.CurrentCount
        );
    }

    private void OnTriggerStay(Collider other)
    {
        // The crowd may shift into the selected lane while already in the row.
        if (!activated && ((pairedGate && (gameObject.scene.name == "level2" || gameObject.scene.name == "road")) ||
            gameObject.scene.name == "desert"))
            OnTriggerEnter(other);
    }

    private Vector3 GateCenter() => TryGetComponent(out BoxCollider box) && box.enabled
        ? box.bounds.center : transform.position;
}
