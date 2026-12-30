using System.Collections;
using UnityEngine;

internal static class BossDefeatEffect
{
    // Animate the visible objects before their owner removes them.
    internal static IEnumerator Play(Transform[] subjects, float duration, bool sparks)
    {
        if (subjects == null || subjects.Length == 0) yield break;
        var rotations = new Quaternion[subjects.Length];
        var scales = new Vector3[subjects.Length];
        var positions = new Vector3[subjects.Length];
        for (int i = 0; i < subjects.Length; i++)
        {
            var subject = subjects[i];
            if (!subject) continue;
            rotations[i] = subject.localRotation;
            scales[i] = subject.localScale;
            positions[i] = subject.localPosition;
            foreach (var animator in subject.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            foreach (var collider in subject.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            foreach (var gun in subject.GetComponentsInChildren<BossGunAttack>(true)) gun.enabled = false;
            foreach (var kick in subject.GetComponentsInChildren<MmaKickContact>(true)) kick.enabled = false;
            foreach (var hook in subject.GetComponentsInChildren<RightHookContact>(true)) hook.enabled = false;
        }

        float elapsed = 0f;
        duration = Mathf.Max(0.1f, duration);
        bool emitted = false;
        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            for (int i = 0; i < subjects.Length; i++)
            {
                var subject = subjects[i];
                if (!subject) continue;
                float stagger = subjects.Length > 1 ? (i % 5) * 0.025f : 0f;
                float p = Mathf.Clamp01((t - stagger) / (1f - stagger));
                float recoil = p < 0.2f ? Mathf.Sin(p / 0.2f * Mathf.PI) : 0f;
                float fall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.78f, p));
                float shrink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, p));
                subject.localRotation = rotations[i] * Quaternion.Euler(-72f * fall, 0f, 12f * fall);
                subject.localPosition = positions[i] + Vector3.up * (0.08f * recoil);
                subject.localScale = Vector3.Scale(scales[i], Vector3.one * Mathf.Max(0.015f, 1f - shrink));
            }
            if (sparks && !emitted && t >= 0.52f)
            {
                emitted = true;
                foreach (var subject in subjects)
                    if (subject) EmitSparks(subject);
            }
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
    }

    private static void EmitSparks(Transform subject)
    {
        var renderers = subject.GetComponentsInChildren<Renderer>();
        Vector3 center = subject.position + Vector3.up;
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            center = bounds.center;
        }
        var fx = EnemyBunchCollision.CreateBurstSystem(48);
        for (int i = 0; i < 48; i++)
        {
            Vector3 direction = Random.onUnitSphere;
            direction.y = Mathf.Abs(direction.y) + 0.2f;
            fx.Emit(new ParticleSystem.EmitParams
            {
                position = center + Random.insideUnitSphere * 0.2f,
                velocity = direction * Random.Range(2f, 5f),
                startLifetime = Random.Range(0.35f, 0.65f),
                startSize = Random.Range(0.08f, 0.2f),
                startColor = Color.Lerp(new Color(1f, 0.38f, 0.04f), Color.yellow, Random.value)
            }, 1);
        }
    }
}
