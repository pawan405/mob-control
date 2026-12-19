

using UnityEngine;

public class BossCollision : MonoBehaviour
{
    [Header("Boss Settings")]
    public int requiredPlayers = 7;

    private bool defeated = false;

    private void OnTriggerEnter(Collider other)
    {
        if (defeated)
            return;

        PlayerControl player =
            other.GetComponentInParent<PlayerControl>();

        if (player == null)
            return;

        CrowdManager crowd = player.GetComponent<CrowdManager>();
        if (crowd == null) return;
        int playerCount = crowd.CurrentCount;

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

            Destroy(gameObject, 1f);
        }
        else
        {
            // Player loses
            Debug.Log("PLAYER DEFEATED!");
            player.enabled = false;

            // Stop player movement
            Debug.Log("GAME OVER!");
        }
    }
}
