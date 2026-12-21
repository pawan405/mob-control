using System;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBunchCollision : MonoBehaviour
{
    public Color playerColor = new Color(0.05f, 0.55f, 1f);
    public Color enemyColor = new Color(1f, 0.08f, 0.06f);
    [Range(4, 24)] public int pieces = 12;
    private bool hasCollided;
    private static Material burstMaterial;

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
        hasCollided = true;
        runners.Sort((a, b) => (a.position - transform.position).sqrMagnitude
            .CompareTo((b.position - transform.position).sqrMagnitude));
        enemies.Sort((a, b) => (a.position - player.transform.position).sqrMagnitude
            .CompareTo((b.position - player.transform.position).sqrMagnitude));

        var fx = CreateBurstSystem(losses * pieces * 2);
        for (int i = 0; i < losses; i++)
        {
            Burst(fx, runners[i], playerColor);
            Burst(fx, enemies[i], enemyColor);
            crowd.RemoveHitRunner(runners[i].gameObject);
            enemies[i].gameObject.SetActive(false);
            Destroy(enemies[i].gameObject);
        }
        if (crowd.CurrentCount == 0) player.enabled = false;
    }

    internal static ParticleSystem CreateBurstSystem(int capacity)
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
            Vector3 direction = UnityEngine.Random.onUnitSphere;
            direction.y = Mathf.Abs(direction.y) + 0.25f;
            fx.Emit(new ParticleSystem.EmitParams
            {
                position = center + UnityEngine.Random.insideUnitSphere * 0.18f,
                velocity = direction * UnityEngine.Random.Range(1.8f, 4.5f),
                startLifetime = UnityEngine.Random.Range(0.3f, 0.55f),
                startSize = UnityEngine.Random.Range(0.1f, 0.24f),
                rotation = UnityEngine.Random.Range(0f, 360f),
                startColor = Color.Lerp(color, Color.white, UnityEngine.Random.Range(0f, 0.28f))
            }, 1);
        }
    }
}
