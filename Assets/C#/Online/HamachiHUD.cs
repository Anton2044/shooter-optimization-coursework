using Mirror;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System;
using kcp2k;
using TMPro;

public class HamachiHUD : NetworkManagerHUD
{
    // Добавляем переменную для хранения IP-адреса Hamachi
    string hamachiIPAddress = "";
    public string name = "";
    public TMP_InputField username;

    protected override void StartButtons()
    {
        if (!NetworkClient.active)
        {
#if UNITY_WEBGL
            // cant be a server in webgl build
            if (GUILayout.Button("Single Player"))
            {
                NetworkServer.dontListen = true;
                manager.StartHost();
            }
#else
            // Server + Client
            if (GUILayout.Button("Host (Server + Client)"))
            {
                manager.StartHost();
                hamachiIPAddress = GetHamachiIPAddress();
                Debug.Log("Hamachi IP address: " + hamachiIPAddress);
                // Сохраняем IP адрес в буфер обмена
                GUIUtility.systemCopyBuffer = hamachiIPAddress + ":" + ((KcpTransport)NetworkManager.singleton.transport).Port;
                // Добавим лейбл
                Debug.Log("Hamachi IP-адрес скопирован в буфер обмена!");
            }
#endif

            // Client + IP (+ PORT)
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Client"))
                manager.StartClient();

            manager.networkAddress = GUILayout.TextField(manager.networkAddress);
            // only show a port field if we have a port transport
            // we can't have "IP:PORT" in the address field since this only
            // works for IPV4:PORT.
            // for IPV6:PORT it would be misleading since IPV6 contains ":":
            // 2001:0db8:0000:0000:0000:ff00:0042:8329
            if (Transport.active is PortTransport portTransport)
            {
                // use TryParse in case someone tries to enter non-numeric characters
                if (ushort.TryParse(GUILayout.TextField(portTransport.Port.ToString()), out ushort port))
                    portTransport.Port = port;
            }

            GUILayout.EndHorizontal();

            // Server Only
#if UNITY_WEBGL
            // cant be a server in webgl build
            GUILayout.Box("( WebGL cannot be server )");
#else
            if (GUILayout.Button("Server Only"))
                manager.StartServer();
#endif
        }
        else
        {
            // Connecting
            GUILayout.Label($"Connecting to {manager.networkAddress}..");
            if (GUILayout.Button("Cancel Connection Attempt"))
                manager.StopClient();
        }
    }

    protected override void StatusLabels()
    {
        // host mode
        // display separately because this always confused people:
        //   Server: ...
        //   Client: ...
        if (NetworkServer.active && NetworkClient.active)
        {
            // host mode
            string address = hamachiIPAddress != "" ? hamachiIPAddress : manager.networkAddress;
            GUILayout.Label($"<b>Host</b>: running at {address} via {Transport.active}");
        }
        else if (NetworkServer.active)
        {
            // server only
            GUILayout.Label($"<b>Server</b>: running via {Transport.active}");
        }
        else if (NetworkClient.isConnected)
        {
            // client only
            GUILayout.Label($"<b>Client</b>: connected to {manager.networkAddress} via {Transport.active}");
        }
    }
    // Метод для получения IP-адреса Hamachi
    string GetHamachiIPAddress()
    {
        foreach (NetworkInterface netInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (netInterface.Name.Contains("Hamachi"))
            {
                foreach (UnicastIPAddressInformation ip in netInterface.GetIPProperties().UnicastAddresses)
                {
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        return ip.Address.ToString();
                    }
                }
            }
        }
        return "Не удалось получить IP-адрес Hamachi";
    }
}