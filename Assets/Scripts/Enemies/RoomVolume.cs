using UnityEngine;

public class RoomVolume : MonoBehaviour
{
    HordeShooterTool hSTool;
    bool canSpawn = true;

    private void Start()
    {
        hSTool = FindAnyObjectByType<HordeShooterTool>();
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            canSpawn = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            canSpawn = false;
        }
    }

    public void SentDestroy()
    {
        Destroy(gameObject);
    }
}
