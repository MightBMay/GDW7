using TMPro;
using UnityEngine;
using UnityEngine.AI;

public class PurchasableDoor : IPurchasable
{

    




    protected override void OnPurchase() {
        PointsMangager.instance.RemovePoints(PointCost);
        gameObject.SetActive(false);
    }


    

}
