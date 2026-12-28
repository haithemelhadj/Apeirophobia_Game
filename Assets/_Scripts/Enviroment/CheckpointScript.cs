using UnityEngine;

public class CheckpointScript : MonoBehaviour
{
    public bool isInLvlOne;
    public PauseMenuManager pauseMenuManager;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        var player = other.GetComponentInParent<PlayerMovementTest1>();
        if (!player) return;
        if (!pauseMenuManager && player.PauseMenu)
            pauseMenuManager = player.PauseMenu.GetComponentInChildren<PauseMenuManager>(true);
        if (!pauseMenuManager) pauseMenuManager = FindAnyObjectByType<PauseMenuManager>(FindObjectsInactive.Include);
        if (!pauseMenuManager) return;
        pauseMenuManager.playerRef = player.gameObject;
        pauseMenuManager.checkpoint = transform;
    }
}
