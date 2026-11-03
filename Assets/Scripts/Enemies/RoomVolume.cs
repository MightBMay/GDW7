using UnityEngine;

public class RoomVolume : MonoBehaviour
{
    HordeShooterTool hSTool;
    bool isDefault = false;
    string roomName;
    int roomIndex;


    private void Start()
    {
        hSTool = FindAnyObjectByType<HordeShooterTool>();

        roomName = gameObject.name;
    }

    public void SetRoomIndex(int index)
    {
        roomIndex = index;
    }

    public void IsRoomDefault(bool a)
    {
        isDefault = a;
    }

    public void ToggleThisRoomString()
    {
        hSTool.ToggleRoomByName(roomName);
    }

    public void ToggleThisRoomIndex()
    {
        hSTool.ToggleRoomByIndex(roomIndex);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") & !isDefault)
        {
            hSTool.ToggleRoomByIndex(roomIndex);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            hSTool.ToggleRoomByIndex(roomIndex);
        }
    }
}
