using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// A generated encounter stops the crowd until the boss has taken its hits.
public sealed class ProceduralBossEncounter : MonoBehaviour
{
    private CrowdManager crowd;
    private PlayerControl movement;
    private Vector3 forward;
    private GameObject model;
    private Transform visual;
    private Transform arm, torso;
    private Quaternion armRest, torsoRest, visualRest;
    private Vector3 visualRestPosition;
    private Animator animator;
    private ProceduralContentCatalog.Boss definition;
    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable[] clips;
    private int state, hits, required;
    private float clock, duration;
    private bool hitApplied, fighting, defeated, deathBurst;
    private readonly List<Material> runtimeMaterials = new List<Material>();
    internal bool Defeated => defeated;
    internal float Progress => Vector3.Dot(transform.position, forward);

    internal static ProceduralBossEncounter Install(CrowdManager crowd, Vector3 forward,
        GateController[] gates, TrapDamage[] traps, int level)
    {
        var catalog = Resources.Load<ProceduralContentCatalog>("ProceduralContent");
        if (!catalog || catalog.bosses == null || catalog.bosses.Length == 0) return null;
        forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.01f) return null;
        var scene = crowd.gameObject.scene;
        var roots = scene.GetRootGameObjects();
        var bunches = roots.SelectMany(r => r.GetComponentsInChildren<EnemyBunchCollision>())
            .Where(b => b.isActiveAndEnabled && b.gameObject.name != "Procedural Arrow Enemy Bunch").ToArray();
        float ProgressOf(Component c) => Vector3.Dot(c.TryGetComponent(out Collider col)
            ? col.bounds.center : c.transform.position, forward);

        // Replace the final bunch at its authored location.
        var final = bunches.Where(b => b.IsFinalEncounter)
            .OrderByDescending(ProgressOf).FirstOrDefault();
        if (!final && bunches.Length > 0)
        {
            var lastBunch = bunches.OrderByDescending(ProgressOf).First();
            float lastGate = gates.Where(g => g).Select(g => ProgressOf(g))
                .DefaultIfEmpty(float.NegativeInfinity).Max();
            float lastBoss = roots.SelectMany(r => r.GetComponentsInChildren<BossCollision>())
                .Where(b => b.isActiveAndEnabled).Select(b => ProgressOf(b))
                .DefaultIfEmpty(float.NegativeInfinity).Max();
            if (ProgressOf(lastBunch) > lastGate && ProgressOf(lastBunch) > lastBoss)
                final = lastBunch;
        }
        if (!final)
        {
            Debug.LogWarning($"No final bunch found for a procedural boss in {scene.name}.");
            return null;
        }
        var renderers = final.GetComponentsInChildren<Renderer>()
            .Where(r => r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)).ToArray();
        if (renderers.Length == 0) return null;
        Bounds bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        if (bounds.size.magnitude >= 30f)
        {
            Debug.LogWarning($"Final bunch bounds are too large in {scene.name}.");
            return null;
        }
        string theme = ProceduralContentCatalog.Theme(scene.name);
        var candidates = catalog.bosses.Where(b => b != null && b.prefab && b.theme == theme).ToArray();
        if (candidates.Length == 0) candidates = catalog.bosses.Where(b => b != null && b.prefab).ToArray();
        if (candidates.Length == 0) return null;
        var random = new System.Random(unchecked(level * 1877 + 23));
        var definition = candidates[random.Next(candidates.Length)];
        Vector3 point = bounds.center;
        point.y = bounds.min.y;
        var replacement = Create(crowd, forward, definition, level, point);
        final.gameObject.SetActive(false);
        return replacement;
    }
    private static ProceduralBossEncounter Create(CrowdManager crowd, Vector3 forward,
        ProceduralContentCatalog.Boss definition, int level, Vector3 point)
    {
        var go = new GameObject("Procedural Boss - " + definition.prefab.name);
        go.transform.SetPositionAndRotation(point, Quaternion.LookRotation(-forward));
        var encounter = go.AddComponent<ProceduralBossEncounter>();
        encounter.Setup(crowd, forward, definition, Mathf.Clamp(5 + level / 8, 6, 12));
        Debug.Log($"Procedural boss {definition.prefab.name} installed in {crowd.gameObject.scene.name}.");
        return encounter;
    }

    private void Setup(CrowdManager owner, Vector3 direction, ProceduralContentCatalog.Boss entry, int health)
    {
        crowd = owner;
        movement = owner.GetComponent<PlayerControl>();
        forward = direction;
        definition = entry;
        required = health;
        visual = new GameObject("Boss visual").transform;
        visual.SetParent(transform, false);
        model = Instantiate(entry.prefab, visual);
        PrepareMaterials(model, entry.baseTexture);
        foreach (var col in model.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true)) script.enabled = false;
        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float scale = 4f / Mathf.Max(0.1f, bounds.size.y);
            visual.localScale = Vector3.one * scale;
            bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            visual.position += new Vector3(transform.position.x - bounds.center.x,
                transform.position.y - bounds.min.y, transform.position.z - bounds.center.z);
        }
        visualRest = visual.localRotation;
        visualRestPosition = visual.localPosition;
        animator = model.GetComponentInChildren<Animator>(true);
        if (!animator) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        arm = FindBone("rightarm", "upperarmr", "armr", "rightupperarm", "rupperarm", "rarm", "armstretchr");
        if (!arm) arm = FindBone("armstretchl", "leftupperarm", "upperarml", "leftarm");
        torso = FindBone("spine", "chest", "hips", "spine01x", "spine02x", "spine03x");
        if (arm) armRest = arm.localRotation;
        if (torso) torsoRest = torso.localRotation;
        graph = PlayableGraph.Create("Procedural boss");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer = AnimationMixerPlayable.Create(graph, 3);
        clips = new AnimationClipPlayable[3];
        AnimationClip[] source = { entry.idle, entry.attack, entry.death };
        for (int i = 0; i < 3; i++)
        {
            if (!source[i]) continue;
            clips[i] = AnimationClipPlayable.Create(graph, source[i]);
            clips[i].SetSpeed(0);
            graph.Connect(clips[i], 0, mixer, i);
        }
        var output = AnimationPlayableOutput.Create(graph, "Boss", animator);
        output.SetSourcePlayable(mixer);
        graph.Play();
        SetState(0);
    }

    // The imported monster packs use custom shaders. Render their base
    // textures through URP Lit so they also appear correctly on Android.
    private void PrepareMaterials(GameObject subject, Texture2D baseTexture)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) return;
        var converted = new Dictionary<Material, Material>();
        foreach (var renderer in subject.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var source = materials[i];
                if (!source) continue;
                if (!converted.TryGetValue(source, out var material))
                {
                    material = new Material(shader) { name = source.name + " (runtime URP)" };
                    string textureProperty = source.HasProperty("_BaseMap") && source.GetTexture("_BaseMap")
                        ? "_BaseMap" : source.HasProperty("_MainTex") && source.GetTexture("_MainTex")
                        ? "_MainTex" : null;
                    if (baseTexture && definition.theme != "nature")
                        material.SetTexture("_BaseMap", baseTexture);
                    else if (textureProperty != null)
                    {
                        material.SetTexture("_BaseMap", source.GetTexture(textureProperty));
                        material.SetTextureScale("_BaseMap", source.GetTextureScale(textureProperty));
                        material.SetTextureOffset("_BaseMap", source.GetTextureOffset(textureProperty));
                    }
                    else if (baseTexture) material.SetTexture("_BaseMap", baseTexture);
                    Color color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor")
                        : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                    material.SetColor("_BaseColor", color);
                    material.SetFloat("_Smoothness", 0.25f);
                    converted.Add(source, material);
                    runtimeMaterials.Add(material);
                }
                materials[i] = material;
            }
            renderer.sharedMaterials = materials;
        }
    }

    private Transform FindBone(params string[] names)
    {
        foreach (var bone in model.GetComponentsInChildren<Transform>(true))
        {
            string n = bone.name.ToLowerInvariant().Replace("_", "").Replace(".", "").Replace(" ", "");
            if (names.Any(s => n.EndsWith(s))) return bone;
        }
        return null;
    }

    private void SetState(int next)
    {
        state = next;
        clock = 0f;
        hitApplied = false;
        AnimationClip clip = next == 0 ? definition.idle : next == 1 ? definition.attack : definition.death;
        duration = clip ? Mathf.Max(0.35f, clip.length) : next == 0 ? 2f : next == 1 ? 1.15f : 1.3f;
        for (int i = 0; i < 3; i++) mixer.SetInputWeight(i, i == next && clips[i].IsValid() ? 1f : 0f);
    }

    private void Update()
    {
        if (!crowd || !movement || Time.timeScale == 0f || defeated) return;
        if (!fighting)
        {
            if (crowd.CurrentCount <= 0 || crowd.LeadingProgress(forward) < Progress - 1.4f)
            {
                clock = (clock + Time.deltaTime) % duration;
                return;
            }
            fighting = true;
            movement.enabled = false;
            if (crowd.TryGetComponent(out Rigidbody body) && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            SetState(1);
        }
        clock += Time.deltaTime;
        float phase = Mathf.Clamp01(clock / duration);
        if (state == 2 && phase >= 0.75f && !deathBurst)
        {
            deathBurst = true;
            var burst = EnemyBunchCollision.CreateBurstSystem(80);
            for (int i = 0; i < 80; i++)
            {
                Vector3 direction = Random.onUnitSphere;
                direction.y = Mathf.Abs(direction.y) + 0.25f;
                burst.Emit(new ParticleSystem.EmitParams
                {
                    position = transform.position + Vector3.up * 1.5f + Random.insideUnitSphere * 0.45f,
                    velocity = direction * Random.Range(2f, 5f),
                    startLifetime = Random.Range(0.35f, 0.7f),
                    startSize = Random.Range(0.08f, 0.2f),
                    startColor = Color.Lerp(new Color(1f, 0.35f, 0.04f), Color.yellow, Random.value)
                }, 1);
            }
        }
        if (state == 1 && phase >= 0.58f && !hitApplied)
        {
            hitApplied = true;
            var runner = crowd.ClosestActiveRunner(transform.position);
            if (runner && crowd.KickRunner(runner, transform.position))
            {
                hits++;
                GameplayAudio.Play(GameplayAudio.Cue.Hit);
            }
            if (hits >= required && crowd.CurrentCount > 0) { SetState(2); return; }
        }
        if (phase < 1f) return;
        if (state == 2)
        {
            defeated = true;
            if (crowd.CurrentCount > 0) LevelCampaign.TryComplete(crowd);
            Destroy(gameObject);
            return;
        }
        SetState(1);
    }

    private void LateUpdate()
    {
        if (!crowd || duration <= 0f || Time.timeScale == 0f) return;
        Pose(Mathf.Clamp01(clock / duration));
    }

    private void Pose(float phase)
    {
        if (clips[state].IsValid())
        {
            visual.localRotation = visualRest;
            visual.localPosition = visualRestPosition;
            if (arm) arm.localRotation = armRest;
            if (torso) torso.localRotation = torsoRest;
            clips[state].SetTime(phase * duration);
            graph.Evaluate(0);
            return;
        }
        float swing = state == 1 ? Mathf.Sin(phase * Mathf.PI) : 0f;
        float fall = state == 2 ? Mathf.SmoothStep(0f, 1f, phase) : 0f;
        if (arm) arm.localRotation = armRest * Quaternion.Euler(-110f * swing, 0f, 35f * swing);
        if (torso) torso.localRotation = torsoRest * Quaternion.Euler(24f * swing, 0f, 0f);
        float idle = state == 0 ? 2f * Mathf.Sin(clock * 3f) : 0f;
        visual.localRotation = visualRest * Quaternion.Euler(idle + 18f * swing - 78f * fall, 0f, 0f);
        visual.localPosition = visualRestPosition + new Vector3(0f, -0.15f * fall, 0.25f * swing);
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
        foreach (var material in runtimeMaterials) if (material) Destroy(material);
    }
}
