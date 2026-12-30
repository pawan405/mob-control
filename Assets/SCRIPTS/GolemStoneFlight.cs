using UnityEngine;

public sealed class GolemStoneFlight : MonoBehaviour
{
    private CrowdManager crowd;
    private GameObject target;
    private Vector3 origin;
    private float duration;
    private float elapsed;
    private float arc;

    public void Launch(CrowdManager owner, GameObject runner, float speed)
    {
        crowd = owner;
        target = runner;
        origin = transform.position;
        Vector3 aim = runner.transform.position + Vector3.up * 0.8f;
        float distance = Vector3.Distance(origin, aim);
        duration = Mathf.Max(0.12f, distance / Mathf.Max(1f, speed));
        arc = Mathf.Clamp(distance * 0.12f, 0.25f, 2f);
    }

    private void Update()
    {
        if (!crowd || !crowd.IsActiveRunner(target))
        {
            Destroy(gameObject);
            return;
        }
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        Vector3 aim = target.transform.position + Vector3.up * 0.8f;
        transform.position = Vector3.Lerp(origin, aim, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arc);
        transform.Rotate(240f * Time.deltaTime, 150f * Time.deltaTime, 95f * Time.deltaTime, Space.World);
        if (t < 1f) return;
        GameplayAudio.Play(GameplayAudio.Cue.Hit);
#if UNITY_EDITOR
        Debug.Log("Golem stone hit a runner.");
#endif
        crowd.TripRunner(target);
        Destroy(gameObject);
    }
}