
using System;
using System.Runtime.CompilerServices;

//using System.Diagnostics;
using UnityEngine;

public class TrapDamage : MonoBehaviour
{
    public enum TrapType
    {
        Bomb,
        RotatingSaw,
        Hammer,
        PressTrap,
        SoccerBall,
        TraphomeMid,
        Blade,
        Punchtrap,
        Cutter

    }

    [Header("Trap Settings")]
    public TrapType trapType;

    [Header("Damage Settings")]
    public int bombDamage = 1;
    public int sawDamage = 1;
    public int hammerDamage = 5;
    public int pressDamage = 2;
    public int soccerBallDamage = 3;
    public int traphomeMidDamage = 4;
    public int bladeDamage = 5;
    public int punchtrapDamage = 2;
    public int cutterDamage = 3;

    [Header("One-way runner camera")]
    [SerializeField] private bool disableBehindCamera = true;
    [SerializeField, Min(0f)] private float behindMargin = 2f;
    private Camera gameplayCamera;
    private Renderer[] trapRenderers;
    private Collider[] trapColliders;
    private TrapDamage triggerOwner;
    private BoxCollider hammerBox;
    private Collider[] overlaps;

    internal static void InstallCutters(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        foreach (var anim in root.GetComponentsInChildren<Animator>(true))
        {
            if (anim.name != "Props_1a" || !anim.TryGetComponent<MeshFilter>(out var mesh)
                || !mesh.sharedMesh) continue;
            if (!anim.TryGetComponent<TrapDamage>(out var damage))
            {
                damage = anim.gameObject.AddComponent<TrapDamage>();
                damage.trapType = TrapType.Cutter;
            }
            if (damage.trapType != TrapType.Cutter) continue;
            // Keep the trigger on the animated blade, not the stationary pedestal.
            if (!anim.TryGetComponent<BoxCollider>(out var box))
            {
                box = anim.gameObject.AddComponent<BoxCollider>();
                box.center = mesh.sharedMesh.bounds.center;
                box.size = mesh.sharedMesh.bounds.size;
            }
            box.isTrigger = true;
        }
    }

    private void Start()
    {
        if (triggerOwner != null) return;
        if (gameObject.scene.name == "Desert 1" && trapType == TrapType.Hammer &&
            TryGetComponent(out hammerBox) && hammerBox.isTrigger)
            overlaps = new Collider[32];

        if ((gameObject.scene.name == "desert" || gameObject.scene.name == "Desert 1") &&
            (trapType == TrapType.Hammer || trapType == TrapType.PressTrap || trapType == TrapType.Punchtrap))
        {
            // The moving hitboxes are children of the configured trap.
            foreach (var hitbox in GetComponentsInChildren<Collider>(true))
            {
                if (!hitbox.isTrigger || hitbox.transform == transform ||
                    hitbox.GetComponentInParent<TrapDamage>(true) != this) continue;
                var relay = hitbox.gameObject.AddComponent<TrapDamage>();
                relay.triggerOwner = this;
                relay.trapType = trapType;
            }
        }
        if (!disableBehindCamera) return;
        gameplayCamera = Camera.main;
        trapRenderers = GetComponentsInChildren<Renderer>(true);
        trapColliders = GetComponentsInChildren<Collider>(true);
        InvokeRepeating(nameof(CheckBehindCamera), UnityEngine.Random.Range(0.1f, 0.3f), 0.3f);
    }

    private void CheckBehindCamera()
    {
        if (!disableBehindCamera) return;
        if (!gameplayCamera || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;
        if (!gameplayCamera) return;

        Transform view = gameplayCamera.transform;
        // Ignore camera pitch so objects above the track stay active.
        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.01f) return;
        Plane cutoff = new Plane(forward, view.position - forward * behindMargin);
        if (cutoff.GetDistanceToPoint(transform.position) >= 0f) return;

        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        foreach (Renderer part in trapRenderers)
            if (part && part.enabled && part.gameObject.activeInHierarchy)
                bounds.Encapsulate(part.bounds);
        foreach (Collider part in trapColliders)
            if (part && part.enabled && part.gameObject.activeInHierarchy)
                bounds.Encapsulate(part.bounds);

        Vector3 extent = bounds.extents;
        float reach = Mathf.Abs(forward.x) * extent.x + Mathf.Abs(forward.z) * extent.z;
        if (cutoff.GetDistanceToPoint(bounds.center) + reach < 0f)
            gameObject.SetActive(false);
    }

    [Header("One-way runner camera")]
    [SerializeField] private bool disableBehindCamera = true;
    [SerializeField, Min(0f)] private float behindMargin = 2f;
    private Camera gameplayCamera;
    private Renderer[] trapRenderers;
    private Collider[] trapColliders;
    private TrapDamage triggerOwner;

    private void Start()
    {
        if (triggerOwner != null) return;
        if (gameObject.scene.name == "desert" &&
            (trapType == TrapType.Hammer || trapType == TrapType.PressTrap))
        {
            // The moving hitboxes are children of the configured trap.
            foreach (var hitbox in GetComponentsInChildren<Collider>(true))
            {
                if (!hitbox.isTrigger || hitbox.transform == transform ||
                    hitbox.GetComponentInParent<TrapDamage>(true) != this) continue;
                var relay = hitbox.gameObject.AddComponent<TrapDamage>();
                relay.triggerOwner = this;
                relay.trapType = trapType;
            }
        }
        if (!disableBehindCamera) return;
        gameplayCamera = Camera.main;
        trapRenderers = GetComponentsInChildren<Renderer>(true);
        trapColliders = GetComponentsInChildren<Collider>(true);
        InvokeRepeating(nameof(CheckBehindCamera), UnityEngine.Random.Range(0.1f, 0.3f), 0.3f);
    }

    private void CheckBehindCamera()
    {
        if (!disableBehindCamera) return;
        if (!gameplayCamera || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;
        if (!gameplayCamera) return;

        Transform view = gameplayCamera.transform;
        // Ignore camera pitch so objects above the track stay active.
        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.01f) return;
        Plane cutoff = new Plane(forward, view.position - forward * behindMargin);
        if (cutoff.GetDistanceToPoint(transform.position) >= 0f) return;

        Bounds bounds = new Bounds(transform.position, Vector3.zero);
        foreach (Renderer part in trapRenderers)
            if (part && part.enabled && part.gameObject.activeInHierarchy)
                bounds.Encapsulate(part.bounds);
        foreach (Collider part in trapColliders)
            if (part && part.enabled && part.gameObject.activeInHierarchy)
                bounds.Encapsulate(part.bounds);

        Vector3 extent = bounds.extents;
        float reach = Mathf.Abs(forward.x) * extent.x + Mathf.Abs(forward.z) * extent.z;
        if (cutoff.GetDistanceToPoint(bounds.center) + reach < 0f)
            gameObject.SetActive(false);
    }

    private bool alreadyHit = false;

    // Sample the animated hammer between physics ticks as well. Only runner
    // capsules count, and RemoveHitRunner ignores runners already removed.
    private void LateUpdate()
    {
        if (overlaps == null || !hammerBox || !hammerBox.enabled || Time.timeScale == 0f) return;
        Vector3 center = transform.TransformPoint(hammerBox.center);
        Vector3 half = Vector3.Scale(hammerBox.size, transform.lossyScale) * 0.5f;
        half = new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z));
        int count;
        while (true)
        {
            count = Physics.OverlapBoxNonAlloc(center, half, overlaps, transform.rotation,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            if (count < overlaps.Length) break;
            Array.Resize(ref overlaps, overlaps.Length * 2);
        }
        for (int i = 0; i < count; i++)
            if (overlaps[i] is CapsuleCollider capsule && capsule.gameObject.activeInHierarchy)
                OnTriggerEnter(capsule);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggerOwner != null)
        {
            if (triggerOwner.isActiveAndEnabled) triggerOwner.OnTriggerEnter(other);
            return;
        }
        if (trapType == TrapType.Hammer)
        {
            CrowdManager owner = other.GetComponentInParent<CrowdManager>();
            if (owner == null) return;

            Transform runner = other.transform;
            while (runner != owner.transform && runner.parent != owner.transform)
                runner = runner.parent;

            if (runner != owner.transform)
                owner.RemoveHitRunner(runner.gameObject);
            return;
        }

        if (alreadyHit)
            return;

        CrowdManager crowd =
            other.GetComponentInParent<CrowdManager>();

        if (crowd == null)
            return;

        if (trapType == TrapType.Cutter)
        {
            // Ignore the crowd root collider. The first actual runner takes the hit.
            var runner = other.transform;
            if (runner == crowd.transform || cutterDamage <= 0) return;
            while (runner.parent != crowd.transform) runner = runner.parent;
            if (!crowd.IsActiveRunner(runner.gameObject)) return;
            alreadyHit = crowd.CutRunners(runner.gameObject, cutterDamage);
            return;
        }
        alreadyHit = true;

        switch (trapType)
        {
            case TrapType.Bomb:
                Bomb(crowd);
                break;

            case TrapType.RotatingSaw:
                RotatingSaw(crowd);
                break;


            case TrapType.PressTrap:
                PressTrap(crowd);
                break;
            case TrapType.SoccerBall:
                ApplySoccerBallDamage(crowd);
                break;
            case TrapType.TraphomeMid:
                ApplyTraphomeMidDamage(crowd);
                break;
            case TrapType.Blade:
                ApplyBladeDamage(crowd);
                break;
            case TrapType.Punchtrap:
                ApplyPunch(crowd);
                break;
            

        }
    }

    

    
    //trying
    public int Damage
    {
        get
        {
            switch (trapType)
            {
                case TrapType.Bomb: return bombDamage;
                case TrapType.RotatingSaw: return sawDamage;
                case TrapType.Hammer: return hammerDamage;
                case TrapType.PressTrap: return pressDamage;
                case TrapType.SoccerBall: return soccerBallDamage;
                case TrapType.TraphomeMid: return traphomeMidDamage;
                case TrapType.Blade: return bladeDamage;
                case TrapType.Punchtrap: return punchtrapDamage;
                case TrapType.Cutter: return cutterDamage;
                default: return 0;
            }
        }
    }
    // Bomb
    private void Bomb(CrowdManager crowd)
    {
        if (gameObject.scene.name == "desert")
        {
            Vector3 center = transform.position + Vector3.up * 0.35f;
            var fx = EnemyBunchCollision.CreateBurstSystem(36);
            for (int i = 0; i < 36; i++)
            {
                Vector3 direction = UnityEngine.Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y) + 0.2f;
                fx.Emit(new ParticleSystem.EmitParams
                {
                    position = center,
                    velocity = direction * UnityEngine.Random.Range(2f, 6f),
                    startLifetime = UnityEngine.Random.Range(0.25f, 0.6f),
                    startSize = UnityEngine.Random.Range(0.12f, 0.38f),
                    startColor = Color.Lerp(new Color(1f, 0.18f, 0f), Color.yellow, UnityEngine.Random.value)
                }, 1);
            }
            crowd.BlastRunners(center, bombDamage);
        }
        else crowd.RemovePlayers(bombDamage);

        Debug.Log("Bomb Damage: " + bombDamage);

        Destroy(gameObject);
    }

    // Rotating Saw
    private void RotatingSaw(CrowdManager crowd)
    {
        crowd.RemovePlayers(sawDamage);

        Debug.Log("Saw Damage: " + sawDamage);
    }


    // Press Trap
    private void PressTrap(CrowdManager crowd)
    {
        crowd.RemovePlayers(pressDamage);

        Debug.Log("Press Trap Damage: " + pressDamage);
    }
    private void ApplySoccerBallDamage(CrowdManager crowd)
    {
        crowd.RemovePlayers(soccerBallDamage);
        Debug.Log("Soccer Ball Damage: " + soccerBallDamage);
    }
    private void ApplyTraphomeMidDamage(CrowdManager crowd)
    {
        crowd.RemovePlayers(traphomeMidDamage);
        Debug.Log("Trap Home Mid Damage: " + traphomeMidDamage);
    }
    private void ApplyBladeDamage(CrowdManager crowd)
    {
        crowd.RemovePlayers(bladeDamage);
        Debug.Log("Blade Damage: " + bladeDamage);
    }
    private void ApplyPunch(CrowdManager crowd)
    {
        crowd.RemovePlayers(punchtrapDamage);
        Debug.Log("Punch Trap Damage: " + punchtrapDamage);
    }
}

