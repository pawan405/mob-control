using UnityEngine;

public sealed class RightHookContact : MonoBehaviour
{
    private CrowdManager crowd;
    private BossCollision boss;
    private Animator animator;
    private Transform fist;
    private MeshFilter blade;
    private Vector3 previousFist;
    private Vector3 previousBladeTip;
    private bool sampled, spent;
    private int cycle = -1;
    private readonly Collider[] contacts = new Collider[64];

    internal static void Install(CrowdManager crowd)
    {
        string scene = crowd.gameObject.scene.name;
        bool knight = scene == "Level4";
        if (!knight && scene != "LEVEL 3") return;
        string modelName = knight ? "Sword And Shield Slash" : "Right Hook";
        var controller = Resources.Load<RuntimeAnimatorController>(knight ? "KnightSlash" : "RightHook");
        if (!controller || controller.animationClips.Length == 0)
        {
            Debug.LogWarning($"{modelName} animation clip is missing.");
            return;
        }
        foreach (var root in crowd.gameObject.scene.GetRootGameObjects())
        foreach (var item in root.GetComponentsInChildren<Transform>())
        {
            if (item.name != modelName || item.GetComponent<RightHookContact>()) continue;
            var attack = item.gameObject.AddComponent<RightHookContact>();
            attack.crowd = crowd;
            if (!item.TryGetComponent(out Animator animator))
                animator = item.gameObject.AddComponent<Animator>();
            attack.animator = animator;
            attack.animator.runtimeAnimatorController = controller;
            attack.animator.applyRootMotion = false;
            attack.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (!item.TryGetComponent(out BossCollision boss))
                boss = item.gameObject.AddComponent<BossCollision>();
            boss.EnsureContactVolume();
            attack.boss = boss;
            if (knight)
            {
                foreach (var mesh in item.GetComponentsInChildren<MeshFilter>())
                {
                    if (!mesh.sharedMesh ||
                        (mesh.name != "Sword" && mesh.sharedMesh.name != "Sword")) continue;
                    attack.blade = mesh;
                    break;
                }
                if (!attack.blade) Debug.LogWarning("Knight sword mesh is missing.", item);
                continue;
            }
            foreach (var bone in item.GetComponentsInChildren<Transform>())
            {
                string name = bone.name.ToLowerInvariant().Replace("_", "").Replace(".", "");
                if (!name.EndsWith("righthand") && name != "handr") continue;
                attack.fist = bone;
                break;
            }
            if (!attack.fist) Debug.LogWarning("Right Hook fist bone is missing.", item);
        }
    }

    private void LateUpdate()
    {
        if (!animator || animator.layerCount == 0 || Time.timeScale == 0f ||
            (boss && boss.BossDefeated)) return;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (!state.loop && state.normalizedTime >= 1f)
        {
            animator.Play(state.fullPathHash, 0, 0f);
            sampled = spent = false;
            cycle = -1;
            return;
        }
        if ((!fist && !blade) || !crowd) return;
        int currentCycle = Mathf.FloorToInt(state.normalizedTime);
        if (currentCycle != cycle)
        {
            cycle = currentCycle;
            sampled = spent = false;
        }
        float phase = state.normalizedTime - currentCycle;
        Vector3 position;
        Vector3 tip;
        if (blade)
        {
            Bounds bounds = blade.sharedMesh.bounds;
            Vector3 size = bounds.size;
            int axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            Vector3 length = Vector3.zero;
            length[axis] = bounds.extents[axis];
            position = blade.transform.TransformPoint(bounds.center - length);
            tip = blade.transform.TransformPoint(bounds.center + length);
        }
        else
        {
            position = fist.position;
            tip = position;
        }
        if (sampled && !spent && phase >= 0.15f && phase <= 0.75f)
        {
            if (blade)
            {
                float travel = Mathf.Max(Vector3.Distance(previousFist, position),
                    Vector3.Distance(previousBladeTip, tip));
                int steps = Mathf.Clamp(Mathf.CeilToInt(travel / 0.25f), 1, 8);
                for (int i = 1; i <= steps && !spent; i++)
                {
                    float fraction = (float)i / steps;
                    TryHit(Vector3.Lerp(previousFist, position, fraction),
                        Vector3.Lerp(previousBladeTip, tip, fraction), 0.2f);
                }
            }
            else TryHit(previousFist, position, 0.55f);
        }
        previousFist = position;
        previousBladeTip = tip;
        sampled = true;
    }

    private void TryHit(Vector3 start, Vector3 end, float radius)
    {
        int count = Physics.OverlapCapsuleNonAlloc(start, end, radius, contacts,
            ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Transform runner = contacts[i].transform;
            while (runner && runner.parent != crowd.transform) runner = runner.parent;
            if (!runner || !crowd.KickRunner(runner.gameObject, transform.position)) continue;
            spent = true;
            GameplayAudio.Play(blade ? GameplayAudio.Cue.Blade : GameplayAudio.Cue.Hit);
            return;
        }
    }
}
