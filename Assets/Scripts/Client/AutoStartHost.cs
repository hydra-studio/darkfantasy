using UnityEngine;
using Unity.Netcode;

public class AutoStartHost : MonoBehaviour
{
    void Start()
    {
        if (NetworkManager.Singleton != null)
        {
            var transport = NetworkManager.Singleton.GetComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
            if (transport != null)
            {
                // Mudar para uma porta aleatória para evitar conflito se a porta 7777 estiver travada no Windows
                ushort randomPort = (ushort)Random.Range(7000, 8000);
                transport.SetConnectionData("127.0.0.1", randomPort);
            }
            NetworkManager.Singleton.StartHost();
        }
    }
}
