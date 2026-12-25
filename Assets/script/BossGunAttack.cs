using UnityEngine;

[RequireComponent(typeof(Animator))]
public class BossGunAttack : MonoBehaviour
{
    public CrowdManager crowd;
    public Transform finalGate, muzzle, hand;
    [Min(0.1f)] public float fireInterval = 1.125f, bulletSpeed = 24f;
    [Range(0,1)] public float releasePhase = 0.5185f;
    [Header("Boss Contact (local space)")]
    public Vector3 contactCenter = new Vector3(0f, 0.9f, 0f);
    public Vector3 contactSize = new Vector3(1f, 1.8f, 1f);
    private Animator animator;
    private BossCollision boss;
    private Transform drum;
    private GameObject target, bullet;
    private Vector3 gatePoint, direction;
    private bool armed, shooting;
    private int lastCycle = -1;
    private static readonly int Idle = Animator.StringToHash("Base Layer.InSombreroIdle");
    private static readonly int Shoot = Animator.StringToHash("Base Layer.Shoots");

    void Start()
    {
        animator = GetComponent<Animator>();
        boss = GetComponent<BossCollision>();
        // The shooter prefab has no root trigger by default.
        if (boss)
        {
            bool hasTrigger = false;
            foreach (var collider in GetComponents<Collider>())
                if (collider.enabled && collider.isTrigger) hasTrigger = true;
            if (!hasTrigger)
            {
                var trigger = gameObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = contactCenter;
                trigger.size = contactSize;
            }
        }
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.Play(Idle, 0, 0f);
        foreach (var part in GetComponentsInChildren<Transform>(true))
        {
            if (part.name == "45Animated") part.gameObject.SetActive(true);
            if (part.name == "Drum") drum = part;
            if (!muzzle && part.name == "Muzzle") muzzle = part;
        }
        if (!muzzle && !drum) Debug.LogError("Boss gun needs a Muzzle transform.", this);
    }

    public void Arm(CrowdManager runners, Vector3 crossing)
    {
        if (armed) return;
        crowd = runners;
        gatePoint = crossing;
        direction = Vector3.ProjectOnPlane(transform.position - crossing, Vector3.up).normalized;
        armed = true;
    }

    void LateUpdate()
    {
        if (!armed || Time.timeScale == 0f) return;
        if (!crowd || crowd.CurrentCount == 0 || (boss && (boss.BossDefeated || boss.Fighting)))
        {
            ClearBullet();
            if (shooting) animator.Play(Idle, 0, 0f);
            shooting = false;
            armed = false;
            return;
        }
        if (!shooting)
        {
            if (Vector3.Dot(crowd.transform.position - gatePoint, direction) < 0f) return;
            shooting = true;
            animator.speed = 1.125f / Mathf.Max(0.1f, fireInterval);
            animator.Play(Shoot, 0, 0f);
            return;
        }

        if (bullet) MoveBullet();
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash != Shoot) return;
        int cycle = Mathf.FloorToInt(state.normalizedTime);
        if (cycle == lastCycle || state.normalizedTime - cycle < releasePhase) return;
        lastCycle = cycle;
        if (!bullet && (muzzle || drum)) Fire();
    }

    void Fire()
    {
        // Approximate the barrel tip from the revolver cylinder on the 45Animated rig.
        Vector3 origin = muzzle ? muzzle.position :
            drum.position - drum.parent.TransformVector(Vector3.up * 0.28f);
        target = crowd.ClosestActiveRunner(origin);
        if (!target) return;
        GameplayAudio.Play(GameplayAudio.Cue.Shot);
        bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bullet.name = "Boss bullet";
        var collider = bullet.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        bullet.transform.position = origin;
        bullet.transform.localScale = Vector3.one * 0.28f;
        var tint = new MaterialPropertyBlock();
        Color gold = new Color(3f, 1.6f, 0.08f);
        tint.SetColor("_Color", gold);
        tint.SetColor("_BaseColor", gold);
        var mesh = bullet.GetComponent<Renderer>();
        mesh.SetPropertyBlock(tint);
        mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var trail = bullet.AddComponent<TrailRenderer>();
        trail.sharedMaterial = mesh.sharedMaterial;
        trail.SetPropertyBlock(tint);
        trail.time = 0.055f;
        trail.startWidth = 0.15f;
        trail.endWidth = 0f;
    }

    void MoveBullet()
    {
        if (!crowd.IsActiveRunner(target)) { ClearBullet(); return; }
        Vector3 aim = target.transform.position + Vector3.up * 0.8f;
        var shot = bullet.transform;
        shot.position = Vector3.MoveTowards(shot.position, aim, bulletSpeed * Time.deltaTime);
        if ((shot.position - aim).sqrMagnitude > 0.01f) return;
        GameplayAudio.Play(GameplayAudio.Cue.Hit);
        crowd.TripRunner(target);
        ClearBullet();
    }

    void ClearBullet()
    {
        if (bullet) Destroy(bullet);
        bullet = null;
        target = null;
    }

    void OnDisable() => ClearBullet();
}
