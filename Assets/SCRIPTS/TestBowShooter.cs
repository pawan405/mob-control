using UnityEngine;

public sealed class TestBowShooter : MonoBehaviour
{
    public Transform leftUpper, leftForearm, leftHand;
    public Transform rightUpper, rightForearm, rightHand;
    public Transform bow, nockedArrow;
    public Vector3 aimEuler;
    public Vector3 bowEuler;
    public Vector3 arrowEuler;
    [Min(0.5f)] public float interval = 2.2f;
    [Min(1f)] public float arrowSpeed = 18f;
    [Range(0.05f, 1f)] public float drawDistance = 0.35f;

    private float clock;
    private float height;
    private bool fired;
    private Vector3 arrowScale;

    private void Start()
    {
        var skin = GetComponentInChildren<SkinnedMeshRenderer>();
        height = skin ? Mathf.Max(0.5f, skin.bounds.size.y) : 2f;
        if (nockedArrow) arrowScale = nockedArrow.localScale;
    }

    private void LateUpdate()
    {
        if (!leftUpper || !leftForearm || !leftHand || !rightUpper ||
            !rightForearm || !rightHand || !bow || !nockedArrow) return;

        clock += Time.deltaTime;
        float phase = Mathf.Repeat(clock / Mathf.Max(0.5f, interval), 1f);
        if (phase < 0.05f) fired = false;
        float draw = phase < 0.6f ? Mathf.SmoothStep(0f, 1f, phase / 0.6f)
            : 1f - Mathf.SmoothStep(0f, 1f, (phase - 0.6f) / 0.4f);
        Quaternion aim = transform.rotation * Quaternion.Euler(aimEuler);
        Vector3 forward = aim * Vector3.forward;
        Vector3 right = aim * Vector3.right;
        Vector3 up = Vector3.up;
        Vector3 bowGrip = transform.position + up * height * 0.68f
            + forward * height * Mathf.Lerp(0.2f, 0.43f, draw) - right * height * 0.12f;
        SolveArm(leftUpper, leftForearm, leftHand, bowGrip, -right - up * 0.3f);
        bow.position = leftHand.position;
        bow.rotation = aim * Quaternion.Euler(bowEuler);

        Vector3 stringPoint = bow.position - forward * drawDistance * draw;
        Vector3 drawHand = Vector3.Lerp(
            transform.position + up * height * 0.54f + right * height * 0.12f,
            stringPoint, Mathf.Clamp01(draw * 2f));
        SolveArm(rightUpper, rightForearm, rightHand, drawHand, right + up * 0.2f);

        if (phase >= 0.6f && !fired)
        {
            fired = true;
            var shot = Instantiate(nockedArrow.gameObject, nockedArrow.position, nockedArrow.rotation);
            shot.SetActive(true);
            shot.transform.localScale = nockedArrow.lossyScale;
            foreach (var col in shot.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            var flight = shot.AddComponent<BowArrowFlight>();
            flight.velocity = forward * arrowSpeed;
        }
        nockedArrow.gameObject.SetActive(phase < 0.6f);
        nockedArrow.position = stringPoint;
        nockedArrow.rotation = aim * Quaternion.Euler(arrowEuler);
        nockedArrow.localScale = arrowScale;
    }

    private static void SolveArm(Transform upper, Transform fore, Transform hand,
        Vector3 target, Vector3 pole)
    {
        Vector3 start = upper.position;
        float a = Vector3.Distance(start, fore.position);
        float b = Vector3.Distance(fore.position, hand.position);
        if (a < 0.001f || b < 0.001f) return;
        Vector3 dir = target - start;
        float distance = Mathf.Clamp(dir.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
        if (dir.sqrMagnitude < 0.000001f) return;
        dir.Normalize();
        Vector3 bend = Vector3.ProjectOnPlane(pole, dir).normalized;
        if (bend.sqrMagnitude < 0.001f) bend = Vector3.Cross(dir, Vector3.up).normalized;
        float along = (a * a - b * b + distance * distance) / (2f * distance);
        float sideways = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Vector3 elbow = start + dir * along + bend * sideways;
        upper.rotation = Quaternion.FromToRotation(fore.position - start, elbow - start) * upper.rotation;
        fore.rotation = Quaternion.FromToRotation(hand.position - fore.position,
            start + dir * distance - fore.position) * fore.rotation;
    }
}

public sealed class BowArrowFlight : MonoBehaviour
{
    public Vector3 velocity;
    private void Start() => Destroy(gameObject, 3f);
    private void Update() => transform.position += velocity * Time.deltaTime;
}
