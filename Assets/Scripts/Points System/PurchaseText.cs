using TMPro;
using UnityEngine;

public class PurchaseText : MonoBehaviour {

    protected string buyMessage(int cost) => $"Purchase for {cost}";
    [SerializeField] TMP_Text text;


    public void ShowPointCost(int cost) {

        text.gameObject.SetActive(true);
        text.text = buyMessage(cost);




    }

    public void HidePointCost() {
        text.gameObject.SetActive(false);
        text.text = "";
    }

}
