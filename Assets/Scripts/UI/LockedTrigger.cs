using UnityEngine;
using UnityEngine.InputSystem;

public class LockedTrigger : MonoBehaviour {
    [SerializeField] LockedWall parent;


    [SerializeField]bool playerInside;


    private void OnTriggerEnter(Collider other) {
        if (other.CompareTag("Player"))
            playerInside = true;
    }

    private void OnTriggerExit(Collider other) {
        if (other.CompareTag("Player"))
            playerInside = false;
    }


    private void Update() {
        if (!playerInside) return;

        if(Input.GetKeyDown(KeyCode.E))
            parent.UnlockWall();
    }

}