using UnityEngine;
using UnityEngine.AI;

public class EnemyMoveToTarget : MonoBehaviour
{
    public Transform goal;
    NavMeshAgent agent;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (goal == null)
        {
            goal = GameObject.FindGameObjectWithTag("Player").transform;
        }

        agent = GetComponent<NavMeshAgent>();
    }

    void Update()
    {
        agent.destination = goal.position;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.name == "MeleeRange")
        {
            agent.isStopped = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.name == "MeleeRange")
        {
            agent.isStopped = false;
        }
    }
}
