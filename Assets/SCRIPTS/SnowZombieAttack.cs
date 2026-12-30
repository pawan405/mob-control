using UnityEngine;

// Attack animation and contact for the snow scene's zombie boss.
public sealed class SnowZombieAttack : MonoBehaviour
{
    private Animator animator;
    private BossCollision boss;
    private CrowdManager crowd;
    private Transform hand;
    private Collider body;
    private float previousPhase = -1f;
    private bool hitThisSwing;
    private float contactWait;

    internal static void Install(CrowdManager crowd)
    {
        if (crowd.gameObject.scene.name != "snow") return;
        var controller = Resources.Load<RuntimeAnimatorController>("SnowZombieAttack");
        if (!controller)
        {
            Debug.LogWarning("Snow zombie attack controller is missing.");
            return;
        }
        foreach (var root in crowd.gameObject.scene.GetRootGameObjects())
        foreach (var item in root.GetComponentsInChildren<Transform>(true))
        {
            if (item.name != "Zombie Attack (2)" || item.GetComponent<SnowZombieAttack>()) continue;
            var attack = item.gameObject.AddComponent<SnowZombieAttack>();
            attack.Configure(crowd, controller);
        }
    }

    private void Configure(CrowdManager owner, RuntimeAnimatorController controller)
    {
        crowd = owner;
        boss = GetComponent<BossCollision>();
        if (!boss) boss = gameObject.AddComponent<BossCollision>();
        boss.EnsureContactVolume();
        body = GetComponent<Collider>();
        animator = GetComponent<Animator>();
        if (!animator) animator = GetComponentInChildren<Animator>(true);
        if (!animator) animator = gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (animator.isHuman && animator.avatar && animator.avatar.isValid)
            hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (!hand)
            foreach (var bone in GetComponentsInChildren<Transform>(true))
            {
                string n = bone.name.ToLowerInvariant().Replace("_", "").Replace(".", "");
                if (n.EndsWith("righthand") || n == "handr") { hand = bone; break; }
            }
        animator.Play(Animator.StringToHash("Base Layer.Attack"), 0, 0f);
    }

    private void LateUpdate()
    {
        if (!animator || !boss || Time.timeScale == 0f || boss.BossDefeated) return;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        float phase = state.normalizedTime % 1f;
        if (phase < previousPhase) hitThisSwing = false;
        previousPhase = phase;

        if (boss.Fighting && crowd && !hitThisSwing && phase >= 0.2f && phase <= 0.8f)
        {
            Vector3 point = hand ? hand.position : body ? body.bounds.center : transform.position;
            GameObject runner = crowd.ClosestActiveRunner(point);
            float radius = hand ? 0.9f : 1.5f;
            if (runner && Vector3.Distance(runner.transform.position + Vector3.up * 0.8f, point) <= radius)
            {
                hitThisSwing = true;
                contactWait = 0f;
                boss.Strike(point, 1);
            }
        }
        if (!boss.Fighting || !crowd)
        {
            contactWait = 0f;
        }
        else
        {
            contactWait += Time.deltaTime;
            // The root trigger has already established contact. Some rigs have
            // a hand path outside the stopped crowd, so resolve the swing once
            // the contact window has elapsed as well.
            float interval = Mathf.Clamp(state.length * 0.8f, 0.65f, 2f);
            if (contactWait >= interval && (phase >= 0.65f || contactWait >= interval * 1.5f))
            {
                Vector3 origin = body ? body.bounds.center : transform.position;
                GameObject runner = crowd.ClosestActiveRunner(origin);
                if (runner)
                {
                    contactWait = 0f;
                    hitThisSwing = true;
                    boss.Strike(runner.transform.position, 1);
                }
            }
        }
        if (!state.loop && state.normalizedTime >= 0.99f)
        {
            animator.Play(state.fullPathHash, 0, 0f);
            hitThisSwing = false;
            previousPhase = -1f;
        }
    }
}
