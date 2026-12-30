using UnityEngine;

// Adds the existing shooter encounter to the lowercase desert scene.
public sealed class DesertShooterSetup : MonoBehaviour
{
    private CrowdManager crowd;
    private BossGunAttack shooter;
    private Vector3 forward;
    private Vector3 lastGate;
    private bool armed;

    public static void Install(CrowdManager owner)
    {
        if (owner.gameObject.scene.name != "desert" ||
            owner.GetComponent<DesertShooterSetup>()) return;
        owner.gameObject.AddComponent<DesertShooterSetup>().Initialize(owner);
    }

    private void Initialize(CrowdManager owner)
    {
        crowd = owner;
        var movement = owner.GetComponent<PlayerControl>();
        forward = movement && movement.followSpawnHeading
            ? Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up).normalized
            : Vector3.forward;

        GateController furthest = null;
        float best = float.NegativeInfinity;
        foreach (var gate in FindObjectsByType<GateController>())
        {
            if (gate.gameObject.scene != owner.gameObject.scene) continue;
            float distance = Vector3.Dot(gate.transform.position, forward);
            if (distance <= best) continue;
            best = distance;
            furthest = gate;
        }
        if (!furthest) { Debug.LogWarning("Desert shooter: no gate found.", this); return; }
        lastGate = furthest.transform.position;

        // Reuse an authored shooter if one is already present.
        foreach (var existing in FindObjectsByType<BossGunAttack>())
            if (existing.gameObject.scene == owner.gameObject.scene) { shooter = existing; break; }
        if (shooter) return;

        var prefab = Resources.Load<GameObject>("DesertShooter");
        if (!prefab) { Debug.LogError("Desert shooter prefab missing.", this); return; }
        var right = Vector3.Cross(Vector3.up, forward);
        var instance = Instantiate(prefab, lastGate + forward * 12f + right * 4f,
            Quaternion.LookRotation(-forward, Vector3.up));
        instance.name = "Desert Shooter";
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        var boss = instance.GetComponent<BossCollision>();
        if (boss) boss.ConfigureAsRoadEncounter();
        shooter = instance.AddComponent<BossGunAttack>();
    }

    private void Update()
    {
        if (armed || !crowd || !shooter || crowd.CurrentCount == 0) return;
        if (Vector3.Dot(crowd.transform.position - lastGate, forward) < 0f) return;
        armed = true;
        shooter.Arm(crowd, lastGate - forward);
    }
}
