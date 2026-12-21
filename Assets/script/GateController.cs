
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

    private bool activated = false;

    private void OnTriggerEnter(Collider other)
    {
        if (activated)
            return;

        CrowdManager crowd =
            other.GetComponentInParent<CrowdManager>();

        if (crowd == null)
            return;

        activated = true;

        // Disable gate colliders
        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        int before = crowd.CurrentCount;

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

        Debug.Log(
            "Gate: " + gameObject.name +
            " | ID: " + GetEntityId()+
            " | Before: " + before +
            " | After: " + crowd.CurrentCount
        );
    }
}
