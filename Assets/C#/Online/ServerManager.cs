using Mirror;
using UnityEngine;
using kcp2k;
using System.Net;

public class ServerManager : NetworkBehaviour
{
    public NetworkManager networkManager;
    public string serverIP = "127.0.0.1";
    public ushort serverPort = 7777;

    void Start()
    {
        if (Application.isBatchMode)
        {
            Debug.Log("Starting server...");
            KcpTransport transport = networkManager.GetComponent<KcpTransport>();

            // **Устанавливаем bindAddress и Port ДО запуска сервера**
            transport.bindAddress = serverIP;
            transport.Port = serverPort;

            networkManager.StartServer();
        }
    }

    public void StartClient(string ipAddress)
    {
        Debug.Log("Starting client...");
        KcpTransport transport = networkManager.GetComponent<KcpTransport>();

        // **Устанавливаем bindAddress и Port ДО запуска клиента**
        transport.bindAddress = ipAddress;
        transport.Port = serverPort;

        networkManager.networkAddress = ipAddress;
        networkManager.StartClient();
    }
}