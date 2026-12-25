using UnityEngine;

public class RunnerTrip : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision) => OnTriggerEnter(collision.collider);

    private void OnTriggerEnter(Collider other)
    {
        var crowd = other.GetComponentInParent<CrowdManager>();
        if (!crowd || other.transform == crowd.transform) return;
        Transform runner = other.transform;
        while (runner.parent != crowd.transform) runner = runner.parent;
        crowd.TripRunner(runner.gameObject);
    }
}
