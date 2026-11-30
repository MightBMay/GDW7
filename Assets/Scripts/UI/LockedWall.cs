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
        if (CanAfford())
        {
            // Add function to subtract points from player total

            PointsMangager.instance.RemovePoints(unlockCost);


            hSTool.ToggleRoomByName(roomOne, true);
            hSTool.ToggleRoomByName(roomTwo, true);

            Destroy(gameObject);
        }
    }

    bool CanAfford() // Will be used to see if player can afford it
    {
        return PointsMangager.instance.CurrentPoints > unlockCost;
    }
}
