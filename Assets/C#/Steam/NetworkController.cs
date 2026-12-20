using Mirror;
using UnityEngine;
using Steamworks;
using System;
using UnityEngine.Rendering;

public class NetworkController : MonoBehaviour
{
    public NetworkManager networkManager;
   // public CSteamID serverSteamId;
    public string serverAddress = "localhost"; // IP-адрес сервера
    public bool isHeadless = false;

    void Start()
    {
        isHeadless = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;

        if (isHeadless)
        {
            // Запускаем сервер автоматически в режиме Headless
            Debug.Log("Running in headless mode, starting server...");
            networkManager.StartServer();
        }
        /*
        // Проверяем, инициализирован ли SteamAPI
        if (SteamAPI.IsSteamRunning())
        {
            Debug.Log("Steam is running!");
            Debug.Log("Steam App ID: " + SteamUtils.GetAppID());

            // Получаем SteamID текущего пользователя (сервера)
            serverSteamId = SteamUser.GetSteamID();
            Debug.Log("Server Steam ID: " + serverSteamId.ToString()); // Выводим Steam ID сервера
        }
        else
        {
            Debug.LogError("Steam is not running!");
        }*/
    }

    public void StartServer()
    {
        Debug.Log("Starting Server...");
        networkManager.StartServer();
    }

    public void StartClient()
    {
        Debug.Log("Starting Client, connecting to: " + serverAddress);
        networkManager.networkAddress = serverAddress;
        networkManager.StartClient();
    }

    public void SetServerAddress(string address)
    {
        serverAddress = address;
    }

    /*
    public void StartServer()
    {
        networkManager.StartServer();
    }

    //Клиент подключается по стим айди
    public void StartClient(string steamId)
    {
        networkManager.networkAddress = steamId; // Используем SteamID сервера в качестве адреса
        networkManager.StartClient();
    }*/


}