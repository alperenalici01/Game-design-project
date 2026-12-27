
using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour
{
    [SerializeField] private Transform[] patrolPoints;
    [SerializeField] private float sightRange = 8f;  // sees you
    [SerializeField] private float loseRange = 12f;  // gives up

    private NavMeshAgent agent;  // its legs
    private Transform player;    // the one it chases
    private PlayerCarry carry;   // null in a game without cargo
    private bool chasing;        // false = patrol, true = chase

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>(); // before Setup
    }

    void Start()
    {
        // the rest of the world: find the player
        player = GameObject.FindWithTag("Player").transform;
        carry = player.GetComponent<PlayerCarry>();
        GoToRandomPoint();
    }

    // the wave spawner calls this right after making a copy
    public void Setup(Transform[] points, float speed)
    {
        patrolPoints = points;
        agent.speed = speed;
    }

    void Update()
    {
        // how far away are you - and does it want you?
        float distance = Vector3.Distance(transform.position, player.position);
        // Yeni hali (her zaman kovalar):
        bool wants = true;

        // Patrol -> Chase: it wants you, and you are close
        if (!chasing && wants && distance < sightRange) chasing = true;

        // Chase -> Patrol: it does not want you, or you got away
        if (chasing && (!wants || distance > loseRange))
        {
            chasing = false;
            GoToRandomPoint();
        }

        // chase: follow you - patrol: on to the next point
        if (chasing) agent.SetDestination(player.position);
        else if (Arrived()) GoToRandomPoint();
    }

    // walk to one of the patrol points, picked at random
    void GoToRandomPoint()
    {
        int i = Random.Range(0, patrolPoints.Length);
        agent.SetDestination(patrolPoints[i].position);
    }

    // has it reached the point it was walking to?
    bool Arrived()
    {
        return !agent.pathPending && agent.remainingDistance < 0.5f;
    }
}