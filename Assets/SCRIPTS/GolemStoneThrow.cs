using UnityEngine;

// Stone throwing encounter for the golem in New Scene.
public sealed class GolemStoneThrow : MonoBehaviour
{
    [Header("Throw settings")]
    [Min(1f)] public float attackRange = 24f;
    [Range(0.05f, 0.95f)] public float releasePhase = 0.55f;
    [Min(1f)] public float stoneSpeed = 18f;
    [Range(0.05f, 0.4f)] public float stoneSizeRatio = 0.13f;

    private CrowdManager crowd;
    private Animator animator;
    private Transform hand;
    private Vector3 forward;
    private GameObject heldStone;
    private Mesh rockMesh;
    private Material rockMaterial;
    private float rockSize;
    private int lastCycle = -1;
    private bool wasAttacking;
    private bool loggedLaunch;

    public static void Install(CrowdManager owner)
    {
        if (owner.gameObject.scene.name != "New Scene") return;
        foreach (var root in owner.gameObject.scene.GetRootGameObjects())
        foreach (var item in root.GetComponentsInChildren<Transform>(true))
        {
            if (item.name != "Throw") continue;
            if (item.GetComponent<GolemStoneThrow>()) return;
            item.gameObject.AddComponent<GolemStoneThrow>().Initialize(owner);
            return;
        }
        Debug.LogWarning("Golem stone throw: Throw object not found in New Scene.");
    }

    private void Initialize(CrowdManager owner)
    {
        crowd = owner;
        var contact = GetComponent<BossCollision>();
        if (!contact) contact = gameObject.AddComponent<BossCollision>();
        contact.EnsureContactVolume();
        var movement = owner.GetComponent<PlayerControl>();
        forward = movement && movement.followSpawnHeading
            ? Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up).normalized
            : Vector3.forward;

        var controller = Resources.Load<RuntimeAnimatorController>("GolemThrow");
        if (!controller)
        {
            Debug.LogError("GolemThrow controller is missing. Run Tools/Golem Throw/Build Controller.", this);
            enabled = false;
            return;
        }
        animator = GetComponent<Animator>();
        if (!animator) animator = GetComponentInChildren<Animator>(true);
        if (!animator) animator = gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (animator.isHuman && animator.avatar && animator.avatar.isValid)
            hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (!hand)
        {
            foreach (var bone in GetComponentsInChildren<Transform>(true))
            {
                string n = bone.name.ToLowerInvariant().Replace("_", "").Replace(".", "").Replace(" ", "");
                if (n.EndsWith("righthand") || n.EndsWith("handr") || n == "rhand")
                {
                    hand = bone;
                    break;
                }
            }
        }
        if (!hand)
        {
            Debug.LogError("Golem stone throw: right hand bone was not found.", this);
            enabled = false;
            return;
        }

        float height = 0f;
        foreach (var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            height = Mathf.Max(height, skin.bounds.size.y);
        rockSize = Mathf.Max(0.15f, (height > 0f ? height : 3f) * stoneSizeRatio);
        rockMesh = BuildRockMesh();
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        if (!shader) shader = Shader.Find("Diffuse");
        rockMaterial = new Material(shader);
        Color color = new Color(0.34f, 0.27f, 0.20f);
        if (rockMaterial.HasProperty("_BaseColor")) rockMaterial.SetColor("_BaseColor", color);
        if (rockMaterial.HasProperty("_Color")) rockMaterial.SetColor("_Color", color);
        animator.speed = 0f;
        animator.Play(Animator.StringToHash("Base Layer.Throw"), 0, 0f);
        animator.Update(0f);
    }

    private void LateUpdate()
    {
        if (!animator || !hand || !crowd || Time.timeScale == 0f) return;
        Vector3 offset = Vector3.ProjectOnPlane(crowd.transform.position - transform.position, Vector3.up);
        bool attacking = crowd.CurrentCount > 0 && offset.magnitude <= attackRange &&
            Vector3.Dot(offset, forward) < 5f;
        if (!attacking)
        {
            if (wasAttacking)
            {
                animator.speed = 0f;
                animator.Play(0, 0, 0f);
                lastCycle = -1;
                ClearHeld();
            }
            wasAttacking = false;
            return;
        }
        if (!wasAttacking)
        {
            animator.speed = 1f;
            animator.Play(0, 0, 0f);
            animator.Update(0f);
            lastCycle = -1;
            wasAttacking = true;
        }
        var state = animator.GetCurrentAnimatorStateInfo(0);
        float normalized = state.normalizedTime;
        int cycle = Mathf.FloorToInt(normalized);
        float phase = normalized - cycle;

        if (cycle != lastCycle)
        {
            lastCycle = cycle;
            ClearHeld();
        }
        if (phase < releasePhase)
        {
            if (!heldStone) heldStone = CreateStone();
            heldStone.transform.position = hand.position;
            heldStone.transform.Rotate(35f * Time.deltaTime, 60f * Time.deltaTime, 20f * Time.deltaTime, Space.World);
        }
        else if (heldStone)
        {
            GameObject target = crowd.ClosestActiveRunner(hand.position);
            if (target)
            {
                var flight = heldStone.AddComponent<GolemStoneFlight>();
                flight.Launch(crowd, target, stoneSpeed);
#if UNITY_EDITOR
                if (!loggedLaunch) { Debug.Log("Golem stone launched from " + hand.name, this); loggedLaunch = true; }
#endif
                heldStone = null;
                GameplayAudio.Play(GameplayAudio.Cue.Hit);
            }
            else ClearHeld();
        }

        // Imported throw clips may have Loop Time disabled.
        if (!state.loop && normalized >= 0.995f)
            animator.Play(state.fullPathHash, 0, 0f);
    }

    private GameObject CreateStone()
    {
        var stone = new GameObject("Golem stone");
        stone.AddComponent<MeshFilter>().sharedMesh = rockMesh;
        stone.AddComponent<MeshRenderer>().sharedMaterial = rockMaterial;
        stone.transform.localScale = Vector3.one * rockSize;
        stone.transform.rotation = Random.rotation;
        return stone;
    }

    private void ClearHeld()
    {
        if (heldStone) Destroy(heldStone);
        heldStone = null;
    }

    private void OnDisable() => ClearHeld();

    private void OnDestroy()
    {
        ClearHeld();
        if (rockMesh) Destroy(rockMesh);
        if (rockMaterial) Destroy(rockMaterial);
    }

    private static Mesh BuildRockMesh()
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        Vector3[] points = {
            new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0),
            new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t),
            new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1)
        };
        int[] faces = {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
            1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };
        for (int i = 0; i < points.Length; i++)
        {
            float irregular = 0.44f + 0.06f * Mathf.Sin(i * 2.37f);
            points[i] = Vector3.Scale(points[i].normalized * irregular, new Vector3(1.1f, 0.85f, 1f));
        }
        var vertices = new Vector3[faces.Length];
        var triangles = new int[faces.Length];
        for (int i = 0; i < faces.Length; i++)
        {
            vertices[i] = points[faces[i]];
            triangles[i] = i;
        }
        var mesh = new Mesh { name = "Low-poly golem stone" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}