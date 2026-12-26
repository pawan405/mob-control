using UnityEngine;

// The final formation in road. The existing EnemyBunchCollision handles damage.
[RequireComponent(typeof(EnemyBunchCollision))]
public sealed class FinalBunchChase : MonoBehaviour
{
    [Min(1f)] public float activationDistance = 22f;
    [Min(0.1f)] public float runSpeed = 4.5f;

    private EnemyBunchCollision encounter;
    private Rigidbody body;
    private Collider volume;
    private CrowdManager crowd;
    private Animator[] runners;
    private RuntimeAnimatorController runController;
    private bool running;
    private Vector3 lastDirection;

    private void Start()
    {
        encounter = GetComponent<EnemyBunchCollision>();
        body = GetComponent<Rigidbody>();
        if (!body) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        volume = GetComponent<Collider>();
        runController = Resources.Load<RuntimeAnimatorController>("FinalBunchRun");
        if (!runController)
            Debug.LogWarning("FinalBunchRun controller is missing.", this);

        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var candidate in root.GetComponentsInChildren<CrowdManager>())
        {
            if (!candidate.GetComponent<PlayerControl>()) continue;
            crowd = candidate;
            return;
        }
    }

    private void StartRunning(Vector3 direction)
    {
        var list = new System.Collections.Generic.List<Animator>();
        // Each direct child is one enemy model in the existing bunch prefab.
        foreach (Transform child in transform)
        {
            if (!child.gameObject.activeInHierarchy || !child.GetComponentInChildren<Renderer>()) continue;
            var animator = child.GetComponentInChildren<Animator>(true);
            if (!animator) animator = child.gameObject.AddComponent<Animator>();
            if (runController) animator.runtimeAnimatorController = runController;
            animator.applyRootMotion = false;
            animator.speed = 1f;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            if (runController)
                animator.Play(Animator.StringToHash("Base Layer.Run"), 0, Random.value);
            list.Add(animator);
        }
        runners = list.ToArray();
        lastDirection = direction;
        running = true;
    }

    private void FixedUpdate()
    {
        if (!body || !encounter || !crowd || crowd.CurrentCount <= 0 || encounter.HasCollided)
        {
            if (running && runners != null)
                foreach (var runner in runners) if (runner) runner.speed = 0f;
            running = false;
            return;
        }

        // The imported prefab's pivot is offset from the formation.
        Vector3 center = volume ? volume.bounds.center : transform.position;
        Vector3 offset = Vector3.ProjectOnPlane(crowd.transform.position - center, Vector3.up);
        float distance = offset.magnitude;
        if (!running && distance > activationDistance) return;
        if (distance < 0.01f) return;
        Vector3 direction = offset / distance;
        if (!running) StartRunning(direction);

        // Turn each model around its own pivot as the player changes lanes.
        float turn = Vector3.SignedAngle(lastDirection, direction, Vector3.up);
        if (Mathf.Abs(turn) > 0.05f)
        {
            var rotation = Quaternion.AngleAxis(turn, Vector3.up);
            foreach (var runner in runners)
                if (runner && runner.transform != transform)
                    runner.transform.rotation = rotation * runner.transform.rotation;
            lastDirection = direction;
        }
        body.MovePosition(body.position + direction * Mathf.Min(distance, runSpeed * Time.fixedDeltaTime));
    }
}
