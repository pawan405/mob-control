
using UnityEngine;

public class GateController : MonoBehaviour
{
    public enum GateType
    {
        Add,
        Subtract,
        Multiply,
        Divide
    }

    [Header("Gate Settings")]
    public GateType gateType = GateType.Add;

    [Min(1)]
    public int value = 5;

    [SerializeField] private GateController pairedGate;
    private bool activated = false;
    private GateController generatedPartner;
    private Vector3 generatedLateral;

    private void Awake()
    {
        // Desert's prefab instances can retain the prefab's X3 label even
        // when their serialized operation and value have been overridden.
        if (gameObject.scene.name == "desert" || gameObject.scene.name == "road")
            SetOffer(gateType, value);
    }

    internal void PairGeneratedGate(GateController partner, Vector3 forward)
    {
        generatedPartner = partner;
        generatedLateral = Vector3.Cross(Vector3.up, forward);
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

    private bool ClaimLocalRow(Transform crowd)
    {
        // These door groups are rotated. Local X is along the road, Z across it.
        Transform group = transform.parent;
        float center = group.InverseTransformPoint(crowd.position).z;
        Vector3 here = transform.localPosition;
        float distance = Mathf.Abs(center - here.z);
        foreach (Transform sibling in group)
        {
            if (sibling == transform || Mathf.Abs(sibling.localPosition.x - here.x) > 0.1f ||
                !sibling.TryGetComponent<GateController>(out var other) || !other.isActiveAndEnabled)
                continue;

            // Only the chosen lane can claim the pair, regardless of callback order.
            float otherDistance = Mathf.Abs(center - sibling.localPosition.z);
            if (other.activated || otherDistance < distance ||
                (otherDistance == distance && sibling.GetSiblingIndex() < transform.GetSiblingIndex()))
                return false;
            other.LockGate();
            break;
        }
        return true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (activated)
            return;

        CrowdManager crowd =
            other.GetComponentInParent<CrowdManager>();

        if (crowd == null)
            return;

        if (!generatedPartner && (gameObject.scene.name == "dungeon" ||
            gameObject.scene.name == "desert") &&
            transform.parent && !ClaimLocalRow(crowd.transform))
            return;
        var partner = generatedPartner ? generatedPartner : pairedGate;
        if (partner && partner.isActiveAndEnabled)
        {
            // Use the crowd centre so a leading runner cannot claim the other lane.
            Vector3 axis = generatedPartner ? generatedLateral : Vector3.right;
            Vector3 center = crowd.transform.position;
            float lane = Vector3.Dot(GateCenter(), axis);
            float otherLane = Vector3.Dot(partner.GateCenter(), axis);
            float distance = Mathf.Abs(Vector3.Dot(center, axis) - lane);
            float otherDistance = Mathf.Abs(Vector3.Dot(center, axis) - otherLane);
            if (partner.activated || otherDistance < distance ||
                (distance == otherDistance && otherLane < lane))
                return;
            partner.LockGate();
        }
        LockGate();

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
