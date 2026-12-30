using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class BonusObstacleMotion : MonoBehaviour
{
    private Quaternion startRotation;
    private Vector3 startPosition;
    private Vector3 scaledPivot;
    private Vector3 axis;
    private float speed;
    private float amplitude;
    private float phase;
    private float elapsed;
    private bool configured;

    internal static void Install(Scene scene)
    {
        if (!string.Equals(scene.name, "Bonus", System.StringComparison.OrdinalIgnoreCase)) return;

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name != "Trap") continue;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                Transform trap = root.transform.GetChild(i);
                string name = trap.name.Split(' ')[0];
                Transform part;
                Vector3 localAxis;
                float rate;
                float swing;
                switch (name)
                {
                    case "Props_1":
                        part = trap.Find("Props_1a");
                        localAxis = Vector3.forward;
                        rate = 240f;
                        swing = 0f;
                        break;
                    case "Props_4":
                        part = trap.Find("Props_4a");
                        localAxis = Vector3.up;
                        rate = 150f;
                        swing = 0f;
                        break;
                    case "Props_5":
                        part = trap.Find("Props_5a");
                        localAxis = Vector3.forward;
                        rate = 7f;
                        swing = 45f;
                        break;
                    case "Props_16":
                        part = trap;
                        localAxis = Vector3.up;
                        rate = 90f;
                        swing = 0f;
                        break;
                    case "Props_3":
                        part = trap;
                        localAxis = Vector3.right;
                        rate = 5f;
                        swing = 30f;
                        break;
                    default:
                        continue;
                }

                if (!part || part.GetComponent<Animator>() ||
                    !part.TryGetComponent<MeshFilter>(out var mesh) || !mesh.sharedMesh) continue;
                if (!part.TryGetComponent<BonusObstacleMotion>(out var motion))
                    motion = part.gameObject.AddComponent<BonusObstacleMotion>();

                motion.Configure(localAxis, rate, swing, mesh.sharedMesh.bounds.center, i * 0.6f);
            }
        }
    }

    private void Configure(Vector3 rotationAxis, float rotationRate, float swingDegrees,
        Vector3 meshCenter, float phaseOffset)
    {
        startRotation = transform.localRotation;
        startPosition = transform.localPosition;
        scaledPivot = Vector3.Scale(meshCenter, transform.localScale);
        axis = rotationAxis.normalized;
        speed = rotationRate;
        amplitude = swingDegrees;
        phase = phaseOffset;
        elapsed = 0f;
        configured = true;
    }

    private void Update()
    {
        if (!configured) return;
        elapsed += Time.deltaTime;
        float angle = amplitude > 0f
            ? amplitude * (Mathf.Sin(elapsed * speed + phase) - Mathf.Sin(phase))
            : elapsed * speed;
        Quaternion rotation = startRotation * Quaternion.AngleAxis(angle % 360f, axis);
        transform.localRotation = rotation;
        // Rotate around the mesh center so the blade stays on its pedestal.
        transform.localPosition = startPosition + startRotation * scaledPivot - rotation * scaledPivot;
    }
}