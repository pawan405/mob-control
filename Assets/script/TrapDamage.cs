
using System;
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

    private bool sawBase;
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
        if (trapType == TrapType.TraphomeMid)
        {
            foreach (var saw in GetComponentsInChildren<SawBlade>(true))
            {
                if (saw.transform == transform || !saw.TryGetComponent<MeshCollider>(out var mesh) ||
                    !mesh.sharedMesh) continue;
                sawBase = true;
                if (saw.GetComponent<TrapDamage>()) continue;
                // Use the moving disc as the hitbox, not the fixed track.
                var hitbox = saw.gameObject.AddComponent<BoxCollider>();
                hitbox.center = mesh.sharedMesh.bounds.center;
                hitbox.size = mesh.sharedMesh.bounds.size;
                hitbox.isTrigger = true;
                var relay = saw.gameObject.AddComponent<TrapDamage>();
                relay.triggerOwner = this;
                relay.trapType = trapType;
            }
        }
        if (trapType == TrapType.Hammer &&
            TryGetComponent(out hammerBox) && hammerBox.isTrigger)
            overlaps = new Collider[32];

        if (trapType == TrapType.Hammer || trapType == TrapType.PressTrap || trapType == TrapType.Punchtrap)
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
        // Keep authored traps available in these scenes throughout the encounter.
        if (NewSceneRoad.Applies(this) || gameObject.scene.name == "road" || !disableBehindCamera) return;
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
    // capsules count, and KickRunner ignores runners already removed.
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
            if (triggerOwner.isActiveAndEnabled) triggerOwner.ApplyHit(other);
            return;
        }
        if (!sawBase) ApplyHit(other);
    }

    private void OnCollisionEnter(Collision collision) => OnTriggerEnter(collision.collider);

    private void ApplyHit(Collider other)
    {
        if (alreadyHit) return;
        var crowd = other.GetComponentInParent<CrowdManager>();
        if (!crowd) return;

        if (trapType == TrapType.Bomb)
        {
            alreadyHit = true;
            GameplayAudio.Play(GameplayAudio.Cue.Bomb);
            Bomb(crowd);
            return;
        }

        // A hammer can hit each runner. Other traps spend their damage once.
        var runner = other.transform;
        if (runner == crowd.transform) return;
        while (runner.parent != crowd.transform) runner = runner.parent;
        if (!crowd.IsActiveRunner(runner.gameObject)) return;

        if (trapType == TrapType.Hammer)
        {
            if (crowd.KickRunner(runner.gameObject, transform.position))
                GameplayAudio.Play(GameplayAudio.Cue.HeavyImpact);
            return;
        }

        int amount = Damage;
        if (amount <= 0) return;
        switch (trapType)
        {
            case TrapType.Cutter:
            case TrapType.Blade:
            case TrapType.TraphomeMid:
            case TrapType.RotatingSaw:
                alreadyHit = crowd.CutRunners(runner.gameObject, amount);
                if (alreadyHit) GameplayAudio.Play(GameplayAudio.Cue.Blade);
                break;
            default:
                Vector3 impact = runner.position;
                alreadyHit = crowd.KickRunner(runner.gameObject, transform.position);
                if (alreadyHit)
                {
                    GameplayAudio.Play(trapType == TrapType.PressTrap || trapType == TrapType.Punchtrap
                        ? GameplayAudio.Cue.HeavyImpact : GameplayAudio.Cue.Hit);
                    crowd.BlastRunners(impact, amount - 1);
                }
                break;
        }
    }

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

    private void Bomb(CrowdManager crowd)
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

        Debug.Log("Bomb Damage: " + bombDamage);

        Destroy(gameObject);
    }
}
