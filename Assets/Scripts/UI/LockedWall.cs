using UnityEngine;
using TMPro;

public class LockedWall : MonoBehaviour
{
    [SerializeField] string roomOne;
    [SerializeField] string roomTwo;

    [SerializeField] TextMeshPro textOne;
    [SerializeField] TextMeshPro textTwo;

    public int unlockCost = 0;

    HordeShooterTool hSTool;

    private void Start()
    {
        hSTool = FindAnyObjectByType<HordeShooterTool>();

        textOne.text = unlockCost + " points";
        textTwo.text = unlockCost + " points";
    }

    public void UnlockWall()
    {
        if (GetPlayerPoints())
        {
            // Add function to subtract points from player total

            hSTool.ToggleRoomByName(roomOne, true);
            hSTool.ToggleRoomByName(roomTwo, true);

            Destroy(gameObject);
        }
    }

    bool GetPlayerPoints() // Will be used to see if player can afford it
    {
        return true;
    }
}
