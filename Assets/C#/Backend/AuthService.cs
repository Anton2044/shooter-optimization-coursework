using Newtonsoft.Json;
using System.Text;
using System;
using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using UnityEngine.UI;

public class AuthService : MonoBehaviour
{
    public static AuthService Instance;

    public string ApiBaseUrl = "https://localhost:7261/api/Auth/"; // Укажите ваш URL

    // Состояние сессии
    public string authToken;
    public int playerId;
    public string username;

    public InputField usernameInput;
    public InputField passwordInput;
    public Text result;
    public Button login;
    public Button register;

    public int PlayerId => playerId;
    public string Username => username;
    public string AuthToken => authToken;
    public bool IsLoggedIn => !string.IsNullOrEmpty(authToken);

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void Register()
    {
        StartCoroutine(RegisterCoroutine(usernameInput.text, passwordInput.text));
    }

    public void Login()
    {
        StartCoroutine(LoginCoroutine(usernameInput.text, passwordInput.text));
    }

    // --- Корутины для выполнения веб-запросов ---

    public IEnumerator RegisterCoroutine(string user, string pass)
    {
        string url = ApiBaseUrl + "register";
        var registerDto = new RegisterDto { Username = user, Password = pass };
        string jsonBody = JsonConvert.SerializeObject(registerDto);

        Debug.Log("Отправка запроса на регистрацию по адресу: " + url);
        Debug.Log("Тело запроса (JSON): " + jsonBody);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.certificateHandler = new BypassCertificate();

            yield return request.SendWebRequest();

            // Проверяем результат запроса
            switch (request.result)
            {
                case UnityWebRequest.Result.ConnectionError:
                case UnityWebRequest.Result.DataProcessingError:
                case UnityWebRequest.Result.ProtocolError:
                    // Если есть ошибка, выводим всё в консоль
                    Debug.LogError("Ошибка регистрации!");
                    Debug.LogError("URL: " + request.url);
                    Debug.LogError("Код ответа: " + request.responseCode);
                    Debug.LogError("Ошибка: " + request.error);
                    Debug.LogError("Текст ответа от сервера: " + request.downloadHandler.text);

                    // Также выводим в ваш UI-элемент
                    if (result != null)
                    {
                        result.text = "Error: " + request.downloadHandler.text;
                    }
                    break;

                case UnityWebRequest.Result.Success:
                    Debug.Log("Регистрация успешна!");
                    Debug.Log("Код ответа: " + request.responseCode);
                    Debug.Log("Текст ответа от сервера: " + request.downloadHandler.text);

                    try
                    {
                        var response = JsonConvert.DeserializeObject<AuthResponse>(request.downloadHandler.text);
                        if (result != null)
                        {
                            result.text = "Success! Token received.";
                        }
                        StoreSession(response);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError("Ошибка десериализации JSON: " + ex.Message);
                        Debug.LogError("Полученный JSON: " + request.downloadHandler.text);
                        if (result != null)
                        {
                            result.text = "JSON parsing error.";
                        }
                    }
                    break;
            }
        }
    }
    public IEnumerator LoginCoroutine(string user, string pass)
    {
        string url = ApiBaseUrl + "login";
        var loginDto = new LoginDto { Username = user, Password = pass };
        string jsonBody = JsonConvert.SerializeObject(loginDto);

        using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            // Для обхода проблем с SSL-сертификатом на localhost
            request.certificateHandler = new BypassCertificate();

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                var response = JsonConvert.DeserializeObject<AuthResponse>(request.downloadHandler.text);
                StoreSession(response);
                //onSuccess?.Invoke(response);
            }
            else
            {
                //onError?.Invoke($"Error: {request.responseCode} - {request.downloadHandler.text}");
            }
        }

        StartCoroutine(DatabaseManager.Instance.GetPlayerData(username));
    }

    public void StoreSession(AuthResponse response)
    {
        this.authToken = response.Token;
        this.playerId = response.PlayerId;
        this.username = response.Username;
        Debug.Log($"Login successful! PlayerID: {playerId}, Token: {authToken}");
    }

    public void Logout()
    {
        authToken = null;
        playerId = 0;
        username = null;
    }
}


[Serializable]
public class RegisterDto
{
    public string Username;
    public string Password;
}

[Serializable]
public class LoginDto
{
    public string Username;
    public string Password;
}

[Serializable]
public class AuthResponse
{
    // Имена полей должны точно совпадать с теми, что в C# DTO на сервере (AuthResponseDto)
    public int PlayerId;
    public string Username;
    public string Token;
    public bool IsNewPlayer;
}