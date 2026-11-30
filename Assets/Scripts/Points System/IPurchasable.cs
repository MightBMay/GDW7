using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public abstract class IPurchasable  : MonoBehaviour{


    [SerializeField] int pointCost = 0;
    public int PointCost { get; }



    PurchaseText pText = null;

    protected virtual void OnPurchase() {
        PointsMangager.instance.RemovePoints(PointCost);
    }

    protected virtual void OnTriggerEnter(Collider other) { EnteredBuyRange(); }

    protected virtual void OnTriggerExit(Collider other) { ExitedBuyRange();  }



    protected void EnteredBuyRange() {
        if (pText == null) pText = Object.FindFirstObjectByType<PurchaseText>();
        pText.ShowPointCost(PointCost);
    }


    protected void ExitedBuyRange() {
        if (pText == null) Object.FindFirstObjectByType<PurchaseText>();
        pText.HidePointCost();
    }


}
