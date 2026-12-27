using UnityEngine;
using UnityEngine.AI;

// Ortak Enemy ile aynı devriye/takip akışı; hedef koşulu mevcut coin sayacıdır.
public class MertcanCoinEnemy : MonoBehaviour
{
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float sightRange = 8f;
    [SerializeField] private float loseRange = 12f;

    private NavMeshAgent agent;
    private Transform player;
    private MertcanCoinCounter coins;
    private bool chasing;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        coins = player.GetComponent<MertcanCoinCounter>();
        GoToRandomPoint();
    }

    public void Setup(Transform[] points, float speed)
    {
        patrolPoints = points;
        agent.speed = speed;
    }

    private void Update()
    {
        float distance = Vector3.Distance(transform.position, player.position);
        // Normal ve Heavy coinler aynı sayacı artırır; toplama akışına müdahale edilmez.
        bool wants = coins != null && coins.CollectedCoins > 0;

        if (!chasing && wants && distance < sightRange)
            chasing = true;

        if (chasing && (!wants || distance > loseRange))
        {
            chasing = false;
            GoToRandomPoint();
        }

        if (chasing)
            agent.SetDestination(player.position);
        else if (Arrived())
            GoToRandomPoint();
    }

    private void GoToRandomPoint()
    {
        int i = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[i].position);
    }

    private bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance < 0.5f;
    }
}
