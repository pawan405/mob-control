

//using System.Diagnostics;
using UnityEngine;

public class BossCollision : MonoBehaviour
{
    [Header("Boss Settings")]
    public int requiredPlayers = 7;

    private bool defeated = false;
    private CrowdManager opponent;
    private int hitsTaken;
    private bool continueAfterContact;
    public bool BossDefeated => defeated;
    internal void ConfigureAsRoadEncounter() => continueAfterContact = true;
    internal void EnsureContactVolume()
    {
        foreach (var collider in GetComponents<Collider>())
            if (collider.enabled && collider.isTrigger) return;
        Renderer body = null;
        float height = 0f;
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is SkinnedMeshRenderer) && !(renderer is MeshRenderer)) continue;
            if (renderer.bounds.size.y <= height) continue;
            body = renderer;
            height = renderer.bounds.size.y;
        }
        if (!body || height <= 0f) return;
        Bounds world = body.bounds;
        Bounds local = new Bounds(transform.InverseTransformPoint(world.center), Vector3.zero);
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            Vector3 corner = world.center + Vector3.Scale(world.extents, new Vector3(x, y, z));
            local.Encapsulate(transform.InverseTransformPoint(corner));
        }
        var trigger = gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = local.center;
        trigger.size = local.size;
    }
    private void Awake()
    {
        // The dungeon2 sword boss has no collider on its prefab.
        if (gameObject.scene.name == "dungeon2" && name == "Player with sword")
            EnsureContactVolume();
        if (gameObject.scene.name == "Desert 1" && name.StartsWith("SkullsInSombreros") &&
            !GetComponent<BossGunAttack>())
            gameObject.AddComponent<BossGunAttack>();
    }
    public bool Fighting => opponent && !defeated && opponent.CurrentCount > 0;

    public void BeginFight(CrowdManager crowd)
    {
        if (defeated || opponent || !crowd || crowd.CurrentCount == 0) return;
        if (!crowd.TryGetComponent(out PlayerControl movement)) return;
        opponent = crowd;
        movement.enabled = false;
        if (crowd.TryGetComponent(out Rigidbody body) && !body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    public void Strike(Vector3 footPosition, int limit)
    {
        if (!Fighting) return;
        int losses = Mathf.Min(limit, Mathf.Max(1, requiredPlayers) - hitsTaken);
        for (int i = 0; i < losses && opponent.CurrentCount > 0; i++)
        {
            Transform nearest = null;
            float best = float.PositiveInfinity;
            foreach (Transform child in opponent.transform)
            {
                if (!child.gameObject.activeInHierarchy || !child.CompareTag("Player")) continue;
                float distance = (child.position - footPosition).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = child;
            }
            if (!nearest || !opponent.KickRunner(nearest.gameObject, transform.position)) break;
            hitsTaken++;
            GameplayAudio.Play(GameplayAudio.Cue.Hit);
        }
        if (opponent.CurrentCount == 0 || hitsTaken < Mathf.Max(1, requiredPlayers)) return;
        defeated = true;
        Debug.Log("Boss defeated. Crowd stopped.");
        StartCoroutine(FinishLevel(0.85f));
    }

    [SerializeField] private GameObject levelCompletePanel;

    private System.Collections.IEnumerator FinishLevel(float delay)
    {
        yield return BossDefeatEffect.Play(new[] { transform }, delay, true);
        if (continueAfterContact)
        {
            if (opponent && opponent.CurrentCount > 0 &&
                opponent.TryGetComponent(out PlayerControl movement))
                movement.enabled = true;
            Destroy(gameObject);
            yield break;
        }
        if (opponent && opponent.CurrentCount > 0)
        {
            if (!LevelCampaign.TryComplete(opponent) && levelCompletePanel)
                levelCompletePanel.SetActive(true);
        }
        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (defeated || opponent)
            return;

        PlayerControl player =
            other.GetComponentInParent<PlayerControl>();

        if (player == null)
            return;

        CrowdManager crowd = player.GetComponent<CrowdManager>();
        if (crowd == null) return;
        BeginFight(crowd);
        int playerCount = crowd.CurrentCount;
        // The zombie resolves the encounter through its animated strikes.
        if (TryGetComponent(out SnowZombieAttack zombie) && zombie.isActiveAndEnabled)
            return;
        if (TryGetComponent(out MmaKickContact kick) && kick.isActiveAndEnabled)
        {
            BeginFight(crowd);
            return;
        }

        Debug.Log("Player Count: " + playerCount);
        Debug.Log("Required Players: " + requiredPlayers);

        if (playerCount >= requiredPlayers)
        {
            // Player wins
            defeated = true;

            int remainingPlayers =
                playerCount - requiredPlayers;

            crowd.RemovePlayers(requiredPlayers);

            Debug.Log("BOSS DEFEATED!");
            Debug.Log("Remaining Players: " + remainingPlayers);

            opponent = crowd;
            player.enabled = false;
            StartCoroutine(FinishLevel(1f));
        }
        else
        {
            // Player loses
            Debug.Log("PLAYER DEFEATED!");
            player.enabled = false;
            if (LevelCampaign.Includes(gameObject.scene.name))
            {
                crowd.BlastRunners(transform.position, crowd.CurrentCount);
                crowd.EndGame(true);
            }

            // Stop player movement
            Debug.Log("GAME OVER!");
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!defeated && !opponent) OnTriggerEnter(other);
    }
}
