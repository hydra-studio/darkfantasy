using UnityEngine;
using Unity.Netcode;

public class SkillEffect : NetworkBehaviour
{
    public float lifetime = 2f;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            Invoke(nameof(DestroyEffect), lifetime);
        }
    }

    void DestroyEffect()
    {
        if (NetworkObject != null && NetworkObject.IsSpawned)
        {
            NetworkObject.Despawn(true);
        }
    }
}
