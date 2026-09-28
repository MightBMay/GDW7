using Unity.VisualScripting;
using UnityEngine;

public class RotateToPlayer : MonoBehaviour
{
    Transform target;

    void Start()
    {
        target = GameObject.FindGameObjectWithTag("MainCamera").gameObject.transform;
    }

    void Update()
    {
        if (target != null)
        {
            Vector3 relativePos = new Vector3(target.position.x, transform.position.y, target.position.z);

            transform.LookAt(relativePos);
            transform.rotation *= Quaternion.Euler(0, 180, 0);
        }
    }
}
