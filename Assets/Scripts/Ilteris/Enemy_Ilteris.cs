using UnityEngine;
using UnityEngine.AI;

// Week 11 - Level_Ilteris bekcisi (C tipi: "Guard").
// Kural: rotasinda devriye gezer, sadece yakindan fark eder (sightRange),
// uzaklasinca birakir (loseRange) ve devriyeye doner.
public class Enemy_Ilteris : MonoBehaviour
{
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float sightRange = 3f;   // seni gorur
    [SerializeField] private float loseRange = 6f;    // vazgecer

    private NavMeshAgent agent;   // bacaklari
    private Transform player;     // kovaladigi
    private bool chasing;         // false = devriye, true = kovala

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();   // Setup'tan once lazim
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        GoToRandomPoint();
    }

    // WaveSpawner_Ilteris her yeni kopyaya noktalarini ve hizini verir
    public void Setup(Transform[] points, float speed)
    {
        patrolPoints = points;
        agent.speed = speed;
    }

    void Update()
    {
        if (player == null) return;

        float distance = Vector3.Distance(transform.position, player.position);

        // Devriye -> Kovala: yeterince yakinsin
        if (!chasing && distance < sightRange) chasing = true;

        // Kovala -> Devriye: kactin
        if (chasing && distance > loseRange)
        {
            chasing = false;
            GoToRandomPoint();
        }

        if (chasing) agent.SetDestination(player.position);
        else if (Arrived()) GoToRandomPoint();
    }

    void GoToRandomPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;
        int i = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[i].position);
    }

    bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance < 0.5f;
    }

    // Scene'de secince menzilleri gosterir: sari = gorme, kirmizi = vazgecme
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, loseRange);
    }
}
