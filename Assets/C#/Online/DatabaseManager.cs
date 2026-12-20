using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System;
using UnityEngine.UI;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using Mirror;
using System.Text;

public class DatabaseManager : NetworkBehaviour
{
    public static DatabaseManager Instance;
    [SerializeField] public InputField userName;
    [SerializeField] public Player playerData = new Player();
    [SerializeField] public string apiUrl = "https://localhost:7261/api/Player/";
    [SerializeField] public string cloudApiUrl = "https://urkgsukcfkaesdplpdtc.supabase.co/rest/v1/Players"; // Обновлённый URL
    private int currentMatchId = -1;
    [SerializeField] public List<PlayerWeapon> availableWeapons;
    public List<ClassLoadout> classLoadouts = new List<ClassLoadout>();
    public List<PlayerClass> playerClasses = new List<PlayerClass>();
    public List<Granate> availableGranates = new List<Granate>();
    public List<PlayerGranate> playerGranates = new List<PlayerGranate>();

    [SerializeField] public string newGameLogicUrl = "https://localhost:7211/api/GameManager/";
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            apiUrl = cloudApiUrl;
            DontDestroyOnLoad(gameObject); 
            StartCoroutine(GetPlayerData("Host"));
        }
        else
        {
            //Destroy(gameObject);
        }
    }

    public IEnumerator GetPlayerData(string username)
    {
        if (string.IsNullOrEmpty(username))
        {
            //username = userName.text == "" ? "123" : userName.text;
        }
        username = "Host";
        string fullUrl = apiUrl + "GetOrCreatePlayer/" + username;
        Debug.Log("Отправка запроса по адресу: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Ошибка при получении данных игрока: {request.error}, Ответ: {request.downloadHandler.text}");
                yield break;
            }

            string jsonResponse = request.downloadHandler.text;
            try
            {
                var response = JsonConvert.DeserializeObject<PlayerResponse>(jsonResponse);
                playerData = response.Player;
                playerClasses = response.PlayerClasses ?? new List<PlayerClass>();
                playerGranates = response.PlayerGranates ?? new List<PlayerGranate>();
                Debug.Log($"Получен ответ от API: Игрок={playerData.Username}, PlayerClasses={playerClasses.Count}, PlayerGranates={playerGranates.Count}, IsNewPlayer={response.IsNewPlayer}");
                StartCoroutine(GetPlayerClasses());
            }
            catch (Exception ex)
            {
                Debug.LogError($"Ошибка десериализации ответа: {ex.Message}");
                yield break;
            }
        }
    }

    public IEnumerator GetPlayerClasses()
    {
        if (playerData == null)
        {
            Debug.LogError("Данные игрока не загружены.");
            yield break;
        }

        string fullUrl = $"{apiUrl}GetPlayerClasses/{playerData.Id}";
        Debug.Log("Отправка запроса по адресу: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                string jsonResponse = request.downloadHandler.text;
                Debug.Log("Получен ответ: " + jsonResponse);

                try
                {
                    var response = JsonConvert.DeserializeObject<List<PlayerClass>>(jsonResponse);
                    playerClasses = response?.Select(pc => new PlayerClass
                    {
                        Id = pc.Id,
                        ClassId = pc.ClassId,
                        ClassLevel = pc.ClassLevel,
                        Class = pc.Class,
                        ClassLoadout = pc.ClassLoadout != null ? new ClassLoadout
                        {
                            PlayerClassId = pc.ClassLoadout.PlayerClassId,
                            MainWeaponId = pc.ClassLoadout.MainWeaponId,
                            MainWeapon = pc.ClassLoadout.MainWeapon,
                            SecondaryWeaponId = pc.ClassLoadout.SecondaryWeaponId,
                            SecondaryWeapon = pc.ClassLoadout.SecondaryWeapon,
                            GadgetId = pc.ClassLoadout.GadgetId,
                            Gadget = pc.ClassLoadout.Gadget,
                            GranateId = pc.ClassLoadout.Granate?.Id,
                            Granate = pc.ClassLoadout.Granate
                        } : null
                    }).ToList() ?? new List<PlayerClass>();

                    Debug.Log($"Получено {playerClasses.Count} PlayerClasses с ClassLoadouts для игрока {playerData.Username} (ID: {playerData.Id}).");

                    foreach (var playerClass in playerClasses)
                    {
                        Debug.Log($"PlayerClass: Id={playerClass.Id}, ClassId={playerClass.ClassId}, Name={playerClass.Class.Name}");
                        if (playerClass.ClassLoadout?.MainWeapon != null)
                            Debug.Log($"MainWeapon: Id={playerClass.ClassLoadout.MainWeapon.Id}, WeaponName={playerClass.ClassLoadout.MainWeapon.Weapon?.Name}");
                        if (playerClass.ClassLoadout?.SecondaryWeapon != null)
                            Debug.Log($"SecondaryWeapon: Id={playerClass.ClassLoadout.SecondaryWeapon.Id}, WeaponName={playerClass.ClassLoadout.SecondaryWeapon.Weapon?.Name}");
                        if (playerClass.ClassLoadout?.Gadget != null)
                            Debug.Log($"Gadget: Id={playerClass.ClassLoadout.Gadget.Id}, WeaponName={playerClass.ClassLoadout.Gadget.Weapon?.Name}");
                        if (playerClass.ClassLoadout?.Granate != null)
                            Debug.Log($"Granate: Id={playerClass.ClassLoadout.Granate.Id}, GranateName={playerClass.ClassLoadout.Granate.Granate?.Name}");
                    }
                    StartCoroutine(GetAvailableWeapons());
                    StartCoroutine(GetAvailableGranates());
                    StartCoroutine(GetPlayerGranates());
                }
                catch (JsonException ex)
                {
                    Debug.LogError($"Ошибка десериализации: {ex.Message}");
                    Debug.Log("JSON: " + jsonResponse);
                }
            }
        }
    }
    public IEnumerator UpdatePlayer(Player player)
    {
        string fullUrl = $"{apiUrl}update/{player.Id}?username={Uri.EscapeDataString(player.Username)}&kills={player.Kills}&deaths={player.Deaths}&experience={player.Experience}";
        Debug.Log("РћС‚РїСЂР°РІРєР° GET-Р·Р°РїСЂРѕСЃР° РїРѕ Р°РґСЂРµСЃСѓ: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                Debug.Log("Р”Р°РЅРЅС‹Рµ РёРіСЂРѕРєР° РѕР±РЅРѕРІР»РµРЅС‹: " + request.downloadHandler.text);
                playerData = JsonConvert.DeserializeObject<Player>(request.downloadHandler.text);
            }
        }
    }


    public IEnumerator GetWeapon(int playerId, string weaponName, Action<Weapon> callback)
    {
        string fullUrl = $"{apiUrl}weapon/{playerId}/{Uri.EscapeDataString(weaponName)}";
        Debug.Log("РћС‚РїСЂР°РІРєР° GET-Р·Р°РїСЂРѕСЃР° РїРѕ Р°РґСЂРµСЃСѓ: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
                callback?.Invoke(null);
            }
            else
            {
                string jsonResponse = request.downloadHandler.text;
                Weapon weapon = JsonConvert.DeserializeObject<Weapon>(jsonResponse);
                callback?.Invoke(weapon);
            }
        }
    }

    /*public IEnumerator UpdateWeapon(Weapon weapon)
    {
        string fullUrl = $"{apiUrl}weapon/{weapon.PlayerId}/{Uri.EscapeDataString(weapon.Name)}?totalShots={weapon.TotalShots}&totalKills={weapon.TotalKills}&timeUsed={weapon.TimeUsed}";
        Debug.Log("РћС‚РїСЂР°РІРєР° GET-Р·Р°РїСЂРѕСЃР° РїРѕ Р°РґСЂРµСЃСѓ: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                Debug.Log("РћСЂСѓР¶РёРµ РѕР±РЅРѕРІР»РµРЅРѕ: " + request.downloadHandler.text);
            }
        }
    }*/

    public IEnumerator CreateMatch(Match match, Action<int> callback)
    {
        string fullUrl = $"{apiUrl}match?startTime={Uri.EscapeDataString(match.StartTime.ToString("o"))}&team1Score={match.Team1Score}&team2Score={match.Team2Score}&mapId={match.MapId}";
        Debug.Log("РћС‚РїСЂР°РІРєР° GET-Р·Р°РїСЂРѕСЃР° РїРѕ Р°РґСЂРµСЃСѓ: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                Match createdMatch = JsonConvert.DeserializeObject<Match>(request.downloadHandler.text);
                currentMatchId = createdMatch.Id;
                callback?.Invoke(currentMatchId);
            }
        }
    }

    public IEnumerator GetMatch(int matchId, Action<Match> callback)
    {
        string fullUrl = apiUrl + "match/" + matchId;
        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                Match match = JsonConvert.DeserializeObject<Match>(request.downloadHandler.text);
                callback?.Invoke(match);
            }
        }
    }
    public IEnumerator GetMaps(Action<List<Map>> callback)
    {
        string fullUrl = apiUrl + "maps";
        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                List<Map> maps = JsonConvert.DeserializeObject<List<Map>>(request.downloadHandler.text);
                callback?.Invoke(maps);
            }
        }
    }

    public IEnumerator AddMap(Map map)
    {
        string fullUrl = $"{apiUrl}map?name={Uri.EscapeDataString(map.Name)}&description={Uri.EscapeDataString(map.Description ?? "")}&sizeX={map.SizeX}&sizeY={map.SizeY}&sectorCount={map.SectorCount}";
        Debug.Log("РћС‚РїСЂР°РІРєР° GET-Р·Р°РїСЂРѕСЃР° РїРѕ Р°РґСЂРµСЃСѓ: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                Debug.Log("РљР°СЂС‚Р° РґРѕР±Р°РІР»РµРЅР°: " + request.downloadHandler.text);
            }
        }
    }

    public IEnumerator GetAvailableWeapons()
    {
        if (playerData == null || playerClasses == null || playerClasses.Count == 0)
        {
            Debug.LogError("Данные игрока или класса не загружены.");
            yield break;
        }
        var playerClass = playerClasses[1];

        string fullUrl = $"{apiUrl}GetAvailableWeapons/{playerData.Id}/{playerClass.ClassId}";
        Debug.Log("Отправка запроса по адресу: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                string jsonResponse = request.downloadHandler.text;
                availableWeapons = JsonConvert.DeserializeObject<List<PlayerWeapon>>(jsonResponse);
                Debug.Log("Получено доступное оружие: " + jsonResponse);
            }
        }
        StartCoroutine(GetClassLoadoutsForPlayer());
    }

    public IEnumerator GetAvailableGranates()
    {
        if (playerData == null || playerClasses == null || playerClasses.Count == 0)
        {
            Debug.LogError("Данные игрока или класса не загружены.");
            yield break;
        }
        var playerClass = playerClasses[0];

        string fullUrl = $"{apiUrl}GetAvailableGranates/{playerData.Id}/{playerClass.ClassId}";
        Debug.Log("Отправка запроса по адресу: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                string jsonResponse = request.downloadHandler.text;
                availableGranates = JsonConvert.DeserializeObject<List<Granate>>(jsonResponse) ?? new List<Granate>();
                Debug.Log("Получено доступные гранаты: " + jsonResponse);
            }
        }
    }

    public IEnumerator GetPlayerGranates()
    {
        if (playerData == null)
        {
            Debug.LogError("Данные игрока не загружены.");
            yield break;
        }

        string fullUrl = $"{apiUrl}GetPlayerGranates/{playerData.Id}";
        Debug.Log("Отправка запроса по адресу: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                string jsonResponse = request.downloadHandler.text;
                playerGranates = JsonConvert.DeserializeObject<List<PlayerGranate>>(jsonResponse)?
                    .Select(pg => new PlayerGranate
                    {
                        Id = pg.Id,
                        PlayerId = pg.PlayerId,
                        WeaponId = pg.WeaponId,
                        IsUnlocked = pg.IsUnlocked,
                        TotalKills = pg.TotalKills,
                        Granate = pg.Granate
                    }).ToList() ?? new List<PlayerGranate>();
                Debug.Log("Получено PlayerGranates: " + jsonResponse);

                foreach (var playerGranate in playerGranates)
                {
                    Debug.Log($"PlayerGranate: Id={playerGranate.Id}, PlayerId={playerGranate.PlayerId}, WeaponId={playerGranate.WeaponId}, IsUnlocked={playerGranate.IsUnlocked}, TotalKills={playerGranate.TotalKills}");
                }
            }
        }
    }

    public IEnumerator GetClassLoadoutsForPlayer()
    {
        if (playerData == null)
        {
            Debug.LogError("Данные игрока не загружены.");
            yield break;
        }

        string fullUrl = $"{apiUrl}GetClassLoadoutsForPlayer/{playerData.Id}";
        Debug.Log("Отправка запроса по адресу: " + fullUrl);

        using (UnityWebRequest request = UnityWebRequest.Get(fullUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(request.error);
            }
            else
            {
                string jsonResponse = request.downloadHandler.text;
                Debug.Log("Получен ответ: " + jsonResponse);

                try
                {
                    var response = JsonConvert.DeserializeObject<List<ClassLoadout>>(jsonResponse);
                    classLoadouts = response?.Select(cl => new ClassLoadout
                    {
                        PlayerClassId = cl.PlayerClassId,
                        MainWeaponId = cl.MainWeaponId,
                        MainWeapon = cl.MainWeapon,
                        SecondaryWeaponId = cl.SecondaryWeaponId,
                        SecondaryWeapon = cl.SecondaryWeapon,
                        GadgetId = cl.GadgetId,
                        Gadget = cl.Gadget,
                        GranateId = cl.GranateId,
                        Granate = cl.Granate
                    }).ToList() ?? new List<ClassLoadout>();

                    Debug.Log($"Получено {classLoadouts.Count} ClassLoadouts.");
                }
                catch (JsonException ex)
                {
                    Debug.LogError($"Ошибка десериализации: {ex.Message}");
                }
            }
        }
    }

    public IEnumerator SaveLoadout(int classId, int mainWeaponId, int secondaryWeaponId, int gadgetId, int? granateId)
    {
        // =================================================================================
        // ШАГ 1: ОТПРАВКА НА СТАРЫЙ СЕРВЕР (ЧТОБЫ ИГРА РАБОТАЛА)
        // =================================================================================
        string oldFullUrl = $"{apiUrl}SaveLoadout/{classId}/{mainWeaponId}/{secondaryWeaponId}/{gadgetId}/{granateId}";
        Debug.Log($"[OLD SYSTEM] Сохранение: classId={classId}...");

        using (UnityWebRequest request = UnityWebRequest.PostWwwForm(oldFullUrl, "{}"))
        {
            request.SetRequestHeader("Content-Type", "application/json");
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[OLD SYSTEM] Ошибка: {request.error}");
            }
            else
            {
                Debug.Log("[OLD SYSTEM] Успешно сохранено.");
            }
        }

        // =================================================================================
        // ШАГ 2: ДУБЛИРОВАНИЕ НА НОВЫЙ СЕРВЕР (ДЛЯ ОТЧЕТА/КУРСОВОЙ)
        // =================================================================================
        // Отправляем только если мы залогинены через новую систему (есть токен)
        if (AuthService.Instance != null && AuthService.Instance.IsLoggedIn)
        {
            string newFullUrl = newGameLogicUrl + "save-loadout";

            // Создаем объект данных для нового сервера
            var dto = new SaveLoadoutDto
            {
                // Важный момент: Старая система шлет ClassId (1,2,3), новая ждет PlayerClassId (уникальный ID строки).
                // ДЛЯ ИМИТАЦИИ: Мы просто передаем classId. 
                // Чтобы это работало идеально, в новой БД ID PlayerClasses должны совпадать с 1,2,3...
                PlayerClassId = classId,

                // 0 в старой системе значит "пусто", в новой - null
                MainWeaponId = mainWeaponId == 0 ? null : (int?)mainWeaponId,
                SecondaryWeaponId = secondaryWeaponId == 0 ? null : (int?)secondaryWeaponId,
                GadgetId = gadgetId == 0 ? null : (int?)gadgetId
            };

            string jsonBody = JsonConvert.SerializeObject(dto);
            Debug.Log($"[NEW MICROSERVICE] Дублирование данных: {jsonBody}");

            using (UnityWebRequest newRequest = new UnityWebRequest(newFullUrl, "POST"))
            {
                byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
                newRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
                newRequest.downloadHandler = new DownloadHandlerBuffer();

                newRequest.SetRequestHeader("Content-Type", "application/json");
                // Обязательно прикрепляем токен!
                newRequest.SetRequestHeader("Authorization", "Bearer " + AuthService.Instance.AuthToken);
                newRequest.certificateHandler = new BypassCertificate();

                yield return newRequest.SendWebRequest();

                if (newRequest.result == UnityWebRequest.Result.Success)
                {
                    Debug.Log($"[NEW MICROSERVICE] <color=green>Данные успешно синхронизированы!</color>");
                }
                else
                {
                    // Не показываем ошибку игроку, только в консоль разработчика, т.к. это "теневая" отправка
                    Debug.LogWarning($"[NEW MICROSERVICE] Не удалось синхронизировать: {newRequest.error} | {newRequest.downloadHandler.text}");
                }
            }
        }
    }
}
[System.Serializable]
public class PlayerWeaponResponse
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public int WeaponId { get; set; }
    public bool IsUnlocked { get; set; }
    public double TimeUsed { get; set; }
    public int Kills { get; set; }
    public int TotalShots { get; set; }
    public int Headshots { get; set; }
    public Weapon Weapon { get; set; }
}
// Классы для десериализации ответа GetOrCreatePlayer
[System.Serializable]
public class PlayerResponse
{
    public Player Player { get; set; }
    public List<PlayerClass> PlayerClasses { get; set; }
    public List<PlayerGranate> PlayerGranates { get; set; }
    public bool IsNewPlayer { get; set; }
}

[Serializable]
public class Player
{
    public int Id;
    public string Username;
    public int Kills;
    public int Deaths;
    public int Level;
    public int Experience;
    public int Currency;

}

[Serializable]
public class Weapon
{
    public int Id;
    public string Name;
    public string Description;
    public string PrefabPath;
    public string WeaponCategory; // pistol, rifle etc
    public string WeaponСlassRequirement; // main, secondary, gadget etc.
    public string ClassRestriction; // "all" или название класса
    public string Cost;
}

[Serializable]
public class PlayerWeapon
{
    public int Id;
    public int PlayerId;
    public int WeaponId;
    public bool IsUnlocked = false;

    public int TotalShots; // Кол-во выстрелов
    public int Kills; // Кол-во убийств
    public int Headshots;
    public double TimeUsed; // Время использования (в секундах)
    public Weapon Weapon; 
}

[Serializable]
public class ClassLoadout
{
    public int PlayerClassId;
    public int? MainWeaponId;
    public int? SecondaryWeaponId;
    public int? GadgetId;
    public int? GranateId;
    public PlayerWeapon MainWeapon;
    public PlayerWeapon SecondaryWeapon;
    public PlayerWeapon Gadget;
    public PlayerGranate Granate; // Навигационное свойство
}
[Serializable]
public class Match
{
    public int Id;
    public DateTime StartTime;
    public DateTime? EndTime;
    public float Team1Score;
    public float Team2Score;
    public int MapId;
    public Map Map;
}

[Serializable]
public class Class
{
    public int Id;
    public string Name;
    public string Description;
}

[System.Serializable]
public class Granate
{
    public int Id;
    public string Name;
    public string Description;
    public string PrefabPath;
    public string ClassRestriction;
    public decimal Cost;
}

[System.Serializable]
public class PlayerGranate
{
    public int Id;
    public int PlayerId;
    public int WeaponId;
    public bool IsUnlocked;
    public int TotalKills;

    // Навигационное свойство (опционально)
    public Granate Granate;
}

[Serializable]
public class PlayerClass
{
    public int Id;
    public int PlayerId;
    public int ClassId;
    public int ClassLevel;
    public Class Class;
    public ClassLoadout ClassLoadout;
}


[Serializable]
public class Map
{
    public int Id;
    public string Name;
    public string Description;
    public int SizeX;
    public int SizeY;
    public int SectorCount;
}

[System.Serializable]
public class SaveLoadoutDto
{
    public int PlayerClassId;
    public int? MainWeaponId;
    public int? SecondaryWeaponId;
    public int? GadgetId;
}

public class BypassCertificate : CertificateHandler
{
    protected override bool ValidateCertificate(byte[] certificateData) => true;
}