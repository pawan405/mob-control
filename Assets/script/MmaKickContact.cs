using UnityEngine;

public class MmaKickContact : MonoBehaviour
{
    [Min(0.01f)] public float contactRadius = 0.35f;
    [Min(0f)] public float minimumFootLift = 0.25f;
    private Transform left, right;
    private Vector3 previousLeft, previousRight;

    private void Start()
    {
        foreach (Transform bone in GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == "foot_L" || (left == null && bone.name == "foot_L_Skel")) left = bone;
            if (bone.name == "foot_R" || (right == null && bone.name == "foot_R_Skel")) right = bone;
        }
        if (!left || !right) { Debug.LogWarning("MMA foot bones missing.", this); enabled = false; return; }
        previousLeft = left.position;
        previousRight = right.position;
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;
        Vector3 l = left.position, r = right.position;
        if (l.y > r.y + minimumFootLift) Hit(previousLeft, l);
        if (r.y > l.y + minimumFootLift) Hit(previousRight, r);
        previousLeft = l;
        previousRight = r;
    }

    private void Hit(Vector3 from, Vector3 to)
    {
        foreach (var hit in Physics.OverlapCapsule(from, to, contactRadius, ~0, QueryTriggerInteraction.Collide))
        {
            var crowd = hit.GetComponentInParent<CrowdManager>();
            if (!crowd || hit.transform == crowd.transform) continue;
            Transform runner = hit.transform;
            while (runner.parent != crowd.transform) runner = runner.parent;
            crowd.KickRunner(runner.gameObject, transform.position);
        }
    }
}
