using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Mirror; // Для сетевых команд

public class GameConsole : MonoBehaviour
{
    [Header("UI")]
    public GameObject consoleCanvas; // Ссылка на канвас консоли
    public TMP_InputField commandInput; // Поле ввода
    public Transform logsContainer; // Куда спавнить текст
    public GameObject logItemPrefab; // Префаб текста

    [Header("Settings")]
    public KeyCode toggleKey = KeyCode.BackQuote; // Тильда (ё)
    public int maxLogs = 50;

    // Словарь команд: "имя команды" -> "функция"
    private Dictionary<string, Action<string[]>> commands = new Dictionary<string, Action<string[]>>();
    private bool isOpen = false;

    void Awake()
    {
        // Подписываемся на логи Unity
        Application.logMessageReceived += HandleLog;

        // Регистрируем базовые команды
        RegisterCommand("help", Help);
        RegisterCommand("quit", (args) => Application.Quit());
        RegisterCommand("fps", (args) => Debug.Log($"FPS: {1.0f / Time.smoothDeltaTime:0}"));

        // ЧИТЫ / ТЕСТЫ
        RegisterCommand("give", CmdGiveWeapon);
        RegisterCommand("god", CmdGodMode);
        RegisterCommand("kill", CmdKillSelf);
        RegisterCommand("connect", CmdConnect);

        consoleCanvas.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleConsole();
        }
    }

    void ToggleConsole()
    {
        isOpen = !isOpen;
        consoleCanvas.SetActive(isOpen);

        if (isOpen)
        {
            // Фокус на ввод, разблокировать курсор
            commandInput.ActivateInputField();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Тут можно остановить инпут игрока (PlayerInput.enabled = false)
        }
        else
        {
            // Вернуть курсор в игру
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            commandInput.text = ""; // Очистить
            // Вернуть инпут игрока
        }
    }

    // Вызывается Unity, когда что-то пишется в Debug.Log
    void HandleLog(string logString, string stackTrace, LogType type)
    {
        // Создаем текст
        GameObject logObj = Instantiate(logItemPrefab, logsContainer);
        TextMeshProUGUI text = logObj.GetComponent<TextMeshProUGUI>();

        text.text = logString;

        // Цвет в зависимости от типа
        switch (type)
        {
            case LogType.Error: text.color = Color.red; break;
            case LogType.Exception: text.color = Color.magenta; break;
            case LogType.Warning: text.color = Color.yellow; break;
            default: text.color = Color.white; break; // Обычный лог
        }

        // Чистим старые логи, чтобы не забить память
        if (logsContainer.childCount > maxLogs)
        {
            Destroy(logsContainer.GetChild(0).gameObject);
        }
    }

    // Метод, который вешается на событие "On End Edit" у InputField
    public void OnSubmitCommand(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return;

        // Пишем в лог то, что ввел игрок
        Debug.Log($"> {input}");

        // Парсинг: "give ak47" -> команда "give", аргумент "ak47"
        string[] parts = input.Split(' ');
        string commandName = parts[0].ToLower();
        string[] args = new string[parts.Length - 1];
        Array.Copy(parts, 1, args, 0, args.Length);

        if (commands.ContainsKey(commandName))
        {
            try
            {
                commands[commandName].Invoke(args);
            }
            catch (Exception e)
            {
                Debug.LogError($"Error executing '{commandName}': {e.Message}");
            }
        }
        else
        {
            Debug.LogError($"Unknown command: {commandName}");
        }

        commandInput.text = "";
        commandInput.ActivateInputField(); // Оставляем фокус, чтобы писать дальше
    }

    // --- API для регистрации команд ---
    public void RegisterCommand(string name, Action<string[]> action)
    {
        if (!commands.ContainsKey(name))
        {
            commands.Add(name.ToLower(), action);
        }
    }

    // --- ПРИМЕРЫ КОМАНД ---

    void Help(string[] args)
    {
        string list = "Available commands: ";
        foreach (var key in commands.Keys) list += key + ", ";
        Debug.Log(list);
    }

    void CmdConnect(string[] args)
    {
        if (args.Length > 0)
        {
            NetworkManager.singleton.networkAddress = args[0];
            NetworkManager.singleton.StartClient();
            Debug.Log($"Connecting to {args[0]}...");
        }
    }

    void CmdGiveWeapon(string[] args)
    {
        // Тут логика выдачи оружия
        if (args.Length > 0)
            Debug.Log($"Trying to give weapon: {args[0]} (Implement logic!)");
        else
            Debug.LogWarning("Usage: give [weapon_name]");
    }

    void CmdGodMode(string[] args)
    {
        // Ищешь локального игрока и включаешь бессмертие
        Debug.Log("God mode toggled (Implement logic!)");
    }

    void CmdKillSelf(string[] args)
    {
        // Самоубийство для теста респавна
        // NetworkClient.localPlayer.GetComponent<PlayerScript>().TakeDamage(9999);
    }
}