using UnityEngine;

// a flag on the course: walk past it and you restart here instead of at the very beginning
public class AlperenCheckpoint : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;              // where the player comes back
    [SerializeField] private Renderer flag;                     // turns green when reached
    [SerializeField] private Color reachedColor = new Color(0.25f, 0.85f, 0.3f);

    private bool reached;

    void OnTriggerEnter(Collider other)
    {
        if (reached || other.GetComponent<PlayerMove>() == null) return;
        if (LevelManager.Instance == null || spawnPoint == null) return;

        reached = true;
        LevelManager.Instance.SetCheckpoint(spawnPoint.position, spawnPoint.rotation);
        if (flag != null) flag.material.color = reachedColor;
    }
}
