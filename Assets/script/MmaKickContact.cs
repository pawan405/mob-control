
using UnityEngine;

public class MmaKickContact : MonoBehaviour
{
    [Min(0.01f)] public float contactRadius = 0.35f;
    [Min(0f)] public float minimumFootLift = 0.25f;
    [Range(1, 2)] public int maxHitsPerKick = 2;
    private int hits;
    private BossCollision boss;
    private bool struck;
    private Transform kickingFoot;
    private Transform left, right;
    private Vector3 previousLeft, previousRight;

    private void Start()
    {
        boss = GetComponent<BossCollision>();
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
        float lift = l.y - r.y;
        if (Mathf.Abs(lift) <= minimumFootLift * 0.5f)
            kickingFoot = null;
        if (Mathf.Abs(lift) > minimumFootLift)
        {
            Transform foot = lift > 0 ? left : right;
            if (foot != kickingFoot)
            {
                kickingFoot = foot;
                hits = 0;
                struck = false;
            }
            if (boss && boss.isActiveAndEnabled && boss.Fighting)
            {
                if (!struck)
                {
                    struck = true;
                    boss.Strike(foot.position, Mathf.Clamp(maxHitsPerKick, 1, 2));
                }
            }
            else if (!struck && hits < maxHitsPerKick)
                Hit(foot == left ? previousLeft : previousRight, foot.position);
        }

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
            if (boss && boss.isActiveAndEnabled)
            {
                if (boss.BossDefeated) return;
                boss.BeginFight(crowd);
                struck = true;
                boss.Strike(to, Mathf.Clamp(maxHitsPerKick, 1, 2));
                return;
            }
            if (!crowd.KickRunner(runner.gameObject, transform.position)) continue;
            hits++;
            if (hits >= maxHitsPerKick) return;
        }
    }
}


