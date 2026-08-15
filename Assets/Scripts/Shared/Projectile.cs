using UnityEngine;
using Unity.Netcode;

public class Projectile : NetworkBehaviour
{
    public float speed = 10f;
    public float maxRange = 15f;
    
    private Vector3 startPosition;

    void Start()
    {
        startPosition = transform.position;
    }

    void Update()
    {
        if (!IsServer) return; // Only server moves the projectile

        // Move forward
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        // Check range
        if (Vector3.Distance(startPosition, transform.position) >= maxRange)
        {
            var netObj = GetComponent<NetworkObject>();
            if (netObj != null && netObj.IsSpawned) netObj.Despawn(true);
            else Destroy(gameObject);
        }
    }
}
