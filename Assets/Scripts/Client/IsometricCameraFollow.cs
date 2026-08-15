using UnityEngine;
using Unity.Netcode;

public class IsometricCameraFollow : MonoBehaviour
{
    private Transform target;
    public Vector3 offset = new Vector3(-10f, 15f, -10f);
    public float smoothSpeed = 5f;

    void Start()
    {
        // Set isometric rotation once
        transform.rotation = Quaternion.Euler(45f, 45f, 0f);
    }

    void LateUpdate()
    {
        if (target == null)
        {
            FindLocalPlayer();
            return;
        }

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }

    void FindLocalPlayer()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClient != null)
        {
            var localPlayerObject = NetworkManager.Singleton.LocalClient.PlayerObject;
            if (localPlayerObject != null)
            {
                target = localPlayerObject.transform;
            }
        }
    }
}
