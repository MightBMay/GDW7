using UnityEngine;

public class LockedTrigger : MonoBehaviour
{
    [SerializeField] LockedWall parent;

    private void OnTriggerEnter(Collider other) //NOTE: THIS IS TEMPORARY
    {
        if (other.CompareTag("Player"))
        {
            parent.UnlockWall();
        }
    }
}
