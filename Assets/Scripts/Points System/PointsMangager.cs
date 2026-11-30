using Sirenix.OdinInspector.Editor.Validation;
using TMPro;
using UnityEngine;

public class PointsMangager : MonoBehaviour {


    public static PointsMangager instance;


    [SerializeField] int currentPoints = 0;
    public int CurrentPoints { get => currentPoints; }


    [SerializeField] TMP_Text PointsText;


    const int basePointValue = 10;

    private void Awake() {
        instance = this;
        if (PointsText) PointsText.text = currentPoints.ToString();
    }


    public void GivePoints(WeaponStats weapon) {
        currentPoints += weapon.PointMultiplier * basePointValue;
        PointsText.text = currentPoints.ToString();
    }
    public bool CanAfford(int price) => currentPoints >= price;
    public void RemovePoints(int quantity) {
        currentPoints -= quantity;
        PointsText.text = currentPoints.ToString();
    }



}
