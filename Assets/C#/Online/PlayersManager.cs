using DilmerGames.Core.Singletons;
using Mirror;

public class PlayersManager : Singleton<PlayersManager>
{
    /*NetworkVariable<int> playersInGame = new NetworkVariable<int>();

    public int PlayersInGame
    {
        get
        {
            return playersInGame.Value;
        }
    }

    void Start()
    {
        NetworkManager.Singleton.OnClientConnectedCallback += (id) =>
        {
            if (NetworkManager.Singleton.IsServer)
            {
                playersInGame.Value++;
                Logger.Instance.LogInfo($"{id} just connected...");
            }

        };

        NetworkManager.Singleton.OnClientDisconnectCallback += (id) =>
        {
            if (NetworkManager.Singleton.IsServer)
            {
                playersInGame.Value--;
                Logger.Instance.LogInfo($"{id} just disconnected...");
            }
        };
    }*/
}