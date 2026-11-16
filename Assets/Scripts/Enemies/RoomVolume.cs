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

    public void ToggleThisRoomString(bool isOn)
    {
        hSTool.ToggleRoomByName(roomName, isOn);
    }

    public void ToggleThisRoomIndex(bool isOn)
    {
        hSTool.ToggleRoomByIndex(roomIndex, isOn);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            hSTool.ToggleRoomByIndex(roomIndex, false);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            hSTool.ToggleRoomByIndex(roomIndex, true);
        }
    }
}
