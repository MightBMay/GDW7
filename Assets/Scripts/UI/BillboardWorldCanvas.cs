using UnityEngine;

public class BillboardWorldCanvas : MonoBehaviour
{
    [SerializeField] Camera camera;
    private void Awake() {
        camera = Camera.main;
    }

    private void LateUpdate() {
        transform.rotation = camera.transform.rotation;
    }
}
