using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class EnemyBunchCollision : MonoBehaviour
{
    public Color playerColor = new Color(0.05f, 0.55f, 1f);
    public Color enemyColor = new Color(1f, 0.08f, 0.06f);
    [Range(4, 24)] public int pieces = 12;
    [SerializeField] private bool endsLevelOnDefeat;
    private bool hasCollided;
    internal bool IsFinalEncounter => endsLevelOnDefeat || name.Equals("final_bunch", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("boss_bunch", StringComparison.OrdinalIgnoreCase);

    internal void MarkFinalEncounter()
    {
        endsLevelOnDefeat = true;
        InstallRoadChase();
    }

    private void InstallRoadChase()
    {
        if (gameObject.scene.name == "road" && IsFinalEncounter && !GetComponent<FinalBunchChase>())
            gameObject.AddComponent<FinalBunchChase>();
    }
    private static Material burstMaterial;

    private Animator[] finalRunners;
    private bool approachingBridge;

    internal bool HasCollided => hasCollided;

    private void Awake()
    {
        // The road finale uses the same encounter logic with an approaching formation.
        InstallRoadChase();

        if (gameObject.scene.name != "level2" || name != "FINAL_bunch") return;

        finalRunners = GetComponentsInChildren<Animator>(true);
        foreach (var runner in finalRunners)
        {
            runner.applyRootMotion = false;
            runner.speed = 0f;
        }
    }

    internal void ApproachBridge(Transform player, float gateZ, Renderer bridge)
    {
        if (finalRunners == null || approachingBridge || !bridge) return;
        approachingBridge = true;
        StartCoroutine(RunToBridge(player, gateZ, bridge));
    }

    private System.Collections.IEnumerator RunToBridge(Transform player, float gateZ, Renderer bridge)
    {
        while (player && player.position.z < gateZ && !hasCollided)
            yield return null;
        if (!player || hasCollided || !bridge) yield break;

        var body = GetComponent<Rigidbody>();
        var formation = GetComponent<BoxCollider>().bounds;
        // The prefab pivot is well behind the actual runners.
        const float extraTravel = 6f;
        float distance = formation.max.z - bridge.bounds.max.z + extraTravel;
        if (distance <= 0f) yield break;
        Vector3 destination = body.position - Vector3.forward * distance;

        foreach (var runner in finalRunners)
            if (runner) runner.speed = 1f;

        const float runSpeed = 8f;
        var physicsStep = new WaitForFixedUpdate();
        while (!hasCollided && body.position.z > destination.z)
        {
            yield return physicsStep;
            if (hasCollided) break;
            body.MovePosition(Vector3.MoveTowards(body.position, destination, runSpeed * Time.fixedDeltaTime));
        }

        foreach (var runner in finalRunners)
            if (runner) runner.speed = 0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasCollided) return;
        var player = other.GetComponentInParent<PlayerControl>();
        if (!player || !player.TryGetComponent(out CrowdManager crowd)) return;

        var runners = new List<Transform>();
        foreach (Transform child in crowd.transform)
            if (child.gameObject.activeInHierarchy && child.CompareTag("Player"))
                runners.Add(child);

        var enemies = new List<Transform>();
        foreach (Transform child in transform)
            if (child.gameObject.activeInHierarchy && child.GetComponentInChildren<Renderer>())
                enemies.Add(child);

        int losses = Mathf.Min(crowd.CurrentCount, Mathf.Min(runners.Count, enemies.Count));
        if (losses == 0) return;
        GameplayAudio.Play(GameplayAudio.Cue.Hit);
        hasCollided = true;
        runners.Sort((a, b) => (a.position - transform.position).sqrMagnitude
            .CompareTo((b.position - transform.position).sqrMagnitude));
        enemies.Sort((a, b) => (a.position - player.transform.position).sqrMagnitude
            .CompareTo((b.position - player.transform.position).sqrMagnitude));

        bool bossDefeated = IsFinalEncounter && losses == enemies.Count;
        var fx = CreateBurstSystem(losses * pieces * 2);
        for (int i = 0; i < losses; i++)
        {
            Burst(fx, runners[i], playerColor);
            Burst(fx, enemies[i], enemyColor);
            crowd.RemoveHitRunner(runners[i].gameObject);
            if (!bossDefeated)
            {
                enemies[i].gameObject.SetActive(false);
                Destroy(enemies[i].gameObject);
            }
        }
        if (bossDefeated)
        {
            if (endsLevelOnDefeat) player.enabled = false;
            StartCoroutine(AnimateFinalBunch(enemies.ToArray(), crowd));
            return;
        }
        if (crowd.CurrentCount == 0)
            player.enabled = false;
    }

    private System.Collections.IEnumerator AnimateFinalBunch(Transform[] enemies, CrowdManager crowd)
    {
        yield return BossDefeatEffect.Play(enemies, 0.9f, false);
        foreach (var enemy in enemies)
            if (enemy) Destroy(enemy.gameObject);
        if (endsLevelOnDefeat && crowd && crowd.CurrentCount > 0)
        {
            if (!LevelCampaign.TryComplete(crowd)) crowd.EndGame();
        }
    }

    public static ParticleSystem CreateBurstSystem(int capacity)
    {
        var fx = new GameObject("Crowd Burst").AddComponent<ParticleSystem>();
        fx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = fx.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.1f;
        main.useUnscaledTime = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = capacity;
        main.gravityModifier = 1.8f;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = fx.emission;
        emission.enabled = false;
        var shape = fx.shape;
        shape.enabled = false;
        var size = fx.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.45f, 0.85f), new Keyframe(1, 0)));
        var spin = fx.rotationOverLifetime;
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-12f, 12f);
        var renderer = fx.GetComponent<ParticleSystemRenderer>();
        if (!burstMaterial)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader) burstMaterial = new Material(shader);
        }
        if (burstMaterial) renderer.sharedMaterial = burstMaterial;
        fx.Play();
        return fx;
    }

    private void Burst(ParticleSystem fx, Transform character, Color color)
    {
        var body = character.GetComponentInChildren<SkinnedMeshRenderer>();
        Vector3 center = body ? body.bounds.center : character.position + Vector3.up * 0.8f;
        for (int i = 0; i < pieces; i++)
        {
            Vector3 direction = Random.onUnitSphere;
            direction.y = Mathf.Abs(direction.y) + 0.25f;
            fx.Emit(new ParticleSystem.EmitParams
            {
                position = center + Random.insideUnitSphere * 0.18f,
                velocity = direction * Random.Range(1.8f, 4.5f),
                startLifetime = Random.Range(0.3f, 0.55f),
                startSize = Random.Range(0.1f, 0.24f),
                rotation = Random.Range(0f, 360f),
                startColor = Color.Lerp(color, Color.white, Random.Range(0f, 0.28f))
            }, 1);
        }
    }
}
