using Mirror;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public class ClassSelection : NetworkBehaviour
{
    public List<Button> classButtons;
    public Color selectedColor = Color.white;
    public Color unselectedColor = Color.black;
    public ClassButton assaultClass;
    public ClassButton medixClass;
    public ClassButton supportClass;
    [SyncVar] public ClassData classData;
    [SyncVar(hook = nameof(OnSelectedButtonIndexChanged))] public int selectedButtonIndex = -1;
    [SyncVar] public int index;

    [SyncVar] public PlayerClass currentPlayerClass;

    public GameObject Customization_Window;
    public GameObject Customization_Environment;
    public GameObject Deploy_Window;
    public Button _selectedButton;
    public ClassWeapon mainWeaponDeploy;
    public ClassWeapon secondWeaponDeploy;
    public ClassWeapon classGadgetDeploy;
    public ClassWeapon classGranateDeploy;
    public AudioSource UISelection_Sound;
    public AudioSource WeaponSelection_Sound;
    public List<AudioClip> UI_Sounds;

    public string currentClassName; // Текущий класс
    public string mainWeaponPath; // Путь к основному оружию
    public string classDescription; // Описание класса
    public string currentClassRestriction; //Выбранный класс (Assault, Medic, Support)
    [Header("Customization Window")]

    public ClassWeapon mainWeaponCustomization;
    public ClassWeapon secondWeaponCustomization;
    public ClassWeapon classGadgetCustomization;
    public ClassWeapon classGranateCustomization;

    [Header("Weapon List")]
    public GameObject weaponListPanel; // Панель, на которой будет отображаться список оружия
    public GameObject weaponListElementPrefab; // Префаб элемента списка оружия
    public GameObject granadeListElementPrefab; // Префаб элемента списка оружия
    public int numberOfDuplicates = 3; // Количество дубликатов оружия для вывода в списке
    private string currentlySelectedWeaponType;


    void Start()
    {
        /*if (isLocalPlayer)
        {
            Debug.Log($"Локальный PlayerConnector подключен");
            CmdSelectClass(0);
            UpdateButtons();
        }*/
        //StartCoroutine(DatabaseManager.Instance.GetPlayerData("123"));
        //StartCoroutine(DatabaseManager.Instance.GetAvailableWeapons());
        //StartCoroutine(DatabaseManager.Instance.GetClassLoadoutsForPlayer());
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartClient();
        SelectClass(classButtons[0]);
        UpdateButtons();
    }

    public void CustomizeButton()
    {
        if (isLocalPlayer)
        {
            Customization_Window.SetActive(true);
            Customization_Environment.SetActive(true);
            Deploy_Window.SetActive(false);

            RpcPlaySound(0);
        }
    }

    public void DeployButton()
    {
        if (isLocalPlayer)
        {
            Customization_Window.SetActive(false);
            Customization_Environment.SetActive(false);
            Deploy_Window.SetActive(true);

            RpcPlaySound(0);
        }
    }

    public void SelectClass(Button selectedButton)
    {
        if (isLocalPlayer)
        {
            int index = classButtons.IndexOf(selectedButton);
            if (index == selectedButtonIndex) return;

            CmdSelectClass(index);
            RpcPlaySound(0);
        }
    }
    [Command(requiresAuthority = false)]
    void CmdSelectClass(int index, NetworkConnectionToClient sender = null)
    {
        // 1. Присваиваем данные на сервере (оставил твой код как есть)
        switch (index)
        {
            case 0:
                foreach (var i in DatabaseManager.Instance.playerClasses)
                {
                    if (i.Class.Name == "Assault") { SetClassDataOnServer(i); }
                }
                break;
            case 1:
                foreach (var i in DatabaseManager.Instance.playerClasses)
                {
                    if (i.Class.Name == "Medic") { SetClassDataOnServer(i); }
                }
                break;
            case 2:
                foreach (var i in DatabaseManager.Instance.playerClasses)
                {
                    if (i.Class.Name == "Support") { SetClassDataOnServer(i); }
                }
                break;
        }

        selectedButtonIndex = index; // Обновляем индекс

        // 2. ОТПРАВЛЯЕМ 100% ПРАВИЛЬНЫЕ ДАННЫЕ КЛИЕНТУ ДЛЯ UI
        TargetUpdateUI(sender, classData.mainWeaponPath, classData.secondWeaponPath, classData.classGadgetPath, classData.granatePath, index);
    }

    // Вспомогательный метод для чистоты кода
    [Server]
    void SetClassDataOnServer(PlayerClass pClass)
    {
        classData.className = pClass.Class.Name;
        currentPlayerClass = pClass;

        classData.mainWeapon = pClass.ClassLoadout.MainWeapon;
        classData.mainWeaponPath = pClass.ClassLoadout.MainWeapon.Weapon.PrefabPath;

        classData.secondWeapon = pClass.ClassLoadout.SecondaryWeapon;
        classData.secondWeaponPath = pClass.ClassLoadout.SecondaryWeapon.Weapon.PrefabPath;

        classData.classGadget = pClass.ClassLoadout.Gadget;
        classData.classGadgetPath = pClass.ClassLoadout.Gadget.Weapon.PrefabPath;

        classData.granate = pClass.ClassLoadout.Granate;
        classData.granatePath = pClass.ClassLoadout.Granate.Granate.PrefabPath;
    }

    // 3. TARGET RPC: Выполняется только на клиенте, который нажал кнопку
    [TargetRpc]
    void TargetUpdateUI(NetworkConnection target, string mainPath, string secPath, string gadgetPath, string granatePath, int index)
    {
        // Принудительно ставим пути локально, не дожидаясь SyncVar
        classData.mainWeaponPath = mainPath;
        classData.secondWeaponPath = secPath;
        classData.classGadgetPath = gadgetPath;
        classData.granatePath = granatePath;
        selectedButtonIndex = index;

        // Рисуем UI
        UpdateButtons();
    }

    [ClientRpc]
    public void SelectClassRpc(int index)
    {
        switch (index)
        {
            case (0):
                foreach (var i in DatabaseManager.Instance.playerClasses)
                {
                    if (i.Class.Name == "Assault")
                    {
                        classData.className = "Assault";
                        currentPlayerClass = i;
                        classData.mainWeapon = i.ClassLoadout.MainWeapon;
                        classData.mainWeaponPath = i.ClassLoadout.MainWeapon.Weapon.PrefabPath;
                        classData.secondWeapon = i.ClassLoadout.SecondaryWeapon;
                        classData.secondWeaponPath = i.ClassLoadout.SecondaryWeapon.Weapon.PrefabPath;
                        classData.classGadget = i.ClassLoadout.Gadget;
                        classData.classGadgetPath = i.ClassLoadout.Gadget.Weapon.PrefabPath;
                        classData.granate = i.ClassLoadout.Granate;
                        classData.granatePath = i.ClassLoadout.Granate.Granate.PrefabPath;
                    }
                }
                break;

            case (1):
                foreach (var i in DatabaseManager.Instance.playerClasses)
                {
                    if (i.Class.Name == "Medic")
                    {
                        classData.className = "Medic";
                        currentPlayerClass = i;
                        classData.mainWeapon = i.ClassLoadout.MainWeapon;
                        classData.mainWeaponPath = i.ClassLoadout.MainWeapon.Weapon.PrefabPath;
                        classData.secondWeapon = i.ClassLoadout.SecondaryWeapon;
                        classData.secondWeaponPath = i.ClassLoadout.SecondaryWeapon.Weapon.PrefabPath;
                        classData.classGadget = i.ClassLoadout.Gadget;
                        classData.classGadgetPath = i.ClassLoadout.Gadget.Weapon.PrefabPath;
                        classData.granate = i.ClassLoadout.Granate;
                        classData.granatePath = i.ClassLoadout.Granate.Granate.PrefabPath;
                    }
                }
                break;

            case (2):
                foreach (var i in DatabaseManager.Instance.playerClasses)
                {
                    if (i.Class.Name == "Support")
                    {
                        classData.className = "Support";
                        currentPlayerClass = i;
                        classData.mainWeapon = i.ClassLoadout.MainWeapon;
                        classData.mainWeaponPath = i.ClassLoadout.MainWeapon.Weapon.PrefabPath;
                        classData.secondWeapon = i.ClassLoadout.SecondaryWeapon;
                        classData.secondWeaponPath = i.ClassLoadout.SecondaryWeapon.Weapon.PrefabPath;
                        classData.classGadget = i.ClassLoadout.Gadget;
                        classData.classGadgetPath = i.ClassLoadout.Gadget.Weapon.PrefabPath;
                        classData.granate = i.ClassLoadout.Granate;
                        classData.granatePath = i.ClassLoadout.Granate.Granate.PrefabPath;
                    }
                }
                break;
            default:
                break;
        }
        Debug.Log(index);
        //foreach (Transform child in weaponListPanel.transform)
        //{
        //    Destroy(child.gameObject);
        //}
        //StartCoroutine(DatabaseManager.Instance.GetAvailableWeapons());

        selectedButtonIndex = index;
    }



    [Command(requiresAuthority = false)]
    void ClassDataServerUpdate(string className, string mainWeaponPath, string secondWeaponPath, string classWeaponPath, string granatePath, int selectedIndex)
    {
        classData.className = className;
        classData.mainWeaponPath = mainWeaponPath;
        classData.secondWeaponPath = secondWeaponPath;
        classData.classGadgetPath = classWeaponPath;
        classData.granatePath = granatePath;

        //selectedButtonIndex = index;
    }

    void TargetUpdateClassData(string className, string mainWeaponPath, string secondWeaponPath, string classWeaponPath, string granatePath, int selectedIndex)
    {
        if (!isLocalPlayer) return;
     
        classData.className = className;
        classData.mainWeaponPath = mainWeaponPath;
        classData.secondWeaponPath = secondWeaponPath;
        classData.classGadgetPath = classWeaponPath;
        classData.granatePath = granatePath;

        //selectedButtonIndex = index;

        RpcPlaySound(0);
    }
    /*
    private void OnClassesLoaded(List<Class> classes)
    {
        if (classes != null && classes.Count > 0)
        {
            // Устанавливаем первый класс как текущий
            currentClassName = classes[0].Name;
            mainWeaponPath = classes[0].;
            classDescription = classes[0].Description;
            Debug.Log($"Загружен класс: {currentClassName}, Оружие: {mainWeaponPath}");
            // Обновляем UI или другие компоненты
        }
    }*/
    void OnSelectedButtonIndexChanged(int oldIndex, int newIndex)
    {
        if (isLocalPlayer)
        {
            UpdateButtons();
        }
    }

    void UpdateButtons()
    {
        if (!isLocalPlayer) return;

        if (selectedButtonIndex >= 0 && selectedButtonIndex < classButtons.Count)
        {
            if (_selectedButton != null)
            {
                SetButtonColor(_selectedButton, unselectedColor, selectedColor);
            }

            _selectedButton = classButtons[selectedButtonIndex];
            SetButtonColor(_selectedButton, selectedColor, unselectedColor);

            // ИСПОЛЬЗУЕМ СТРОКИ (Paths), А НЕ СЛОЖНЫЕ КЛАССЫ!
            if (!string.IsNullOrEmpty(classData.mainWeaponPath))
            {
                GunComponent gc = Resources.Load<GameObject>(classData.mainWeaponPath + "_Local")?.GetComponent<GunComponent>();
                if (gc != null && gc.gun != null)
                {
                    mainWeaponDeploy.weaponImagePart1.sprite = gc.gun.weapon_part_1;
                    mainWeaponDeploy.weaponImagePart2.sprite = gc.gun.weapon_part_2;
                    mainWeaponCustomization.weaponImagePart1.sprite = gc.gun.weapon_part_1;
                    mainWeaponCustomization.weaponImagePart2.sprite = gc.gun.weapon_part_2;
                }
            }

            if (!string.IsNullOrEmpty(classData.secondWeaponPath))
            {
                GunComponent gc = Resources.Load<GameObject>(classData.secondWeaponPath + "_Local")?.GetComponent<GunComponent>();
                if (gc != null && gc.gun != null)
                {
                    secondWeaponDeploy.weaponImagePart1.sprite = gc.gun.weapon_part_1;
                    secondWeaponDeploy.weaponImagePart2.sprite = gc.gun.weapon_part_2;
                    secondWeaponCustomization.weaponImagePart1.sprite = gc.gun.weapon_part_1;
                    secondWeaponCustomization.weaponImagePart2.sprite = gc.gun.weapon_part_2;
                }
            }

            if (!string.IsNullOrEmpty(classData.classGadgetPath))
            {
                GunComponent gc = Resources.Load<GameObject>(classData.classGadgetPath + "_Local")?.GetComponent<GunComponent>();
                if (gc != null && gc.gun != null)
                {
                    classGadgetDeploy.weaponImagePart1.sprite = gc.gun.weapon_part_1;
                    classGadgetDeploy.weaponImagePart2.sprite = gc.gun.weapon_part_2;
                    classGadgetCustomization.weaponImagePart1.sprite = gc.gun.weapon_part_1;
                    classGadgetCustomization.weaponImagePart2.sprite = gc.gun.weapon_part_2;
                }
            }

            if (!string.IsNullOrEmpty(classData.granatePath))
            {
                GranateScript gs = Resources.Load<GameObject>(classData.granatePath + "_Local")?.GetComponent<GranateScript>();
                if (gs != null)
                {
                    classGranateDeploy.weaponImagePart1.sprite = gs.icon;
                    classGranateDeploy.weaponImagePart2.sprite = gs.icon;
                    classGranateCustomization.weaponImagePart1.sprite = gs.icon;
                    classGranateCustomization.weaponImagePart2.sprite = gs.icon;
                }
            }
        }
    }


    private void SetButtonColor(Button button, Color color, Color inverseColor)
    {
        var image = button.GetComponent<Button>();
        if (image != null)
        {
            ColorBlock cb = button.colors;
            cb.normalColor = color;
            cb.highlightedColor = color;
            cb.pressedColor = color;
            cb.selectedColor = color;
            button.colors = cb;

            button.GetComponent<ClassButton>().iconImage.color = inverseColor;
        }
        else
        {
            Debug.LogError("Button " + button.name + " has no image attached.");
        }
    }

    void RpcPlaySound(int i)
    {
        if (isLocalPlayer)
        {
            UISelection_Sound.PlayOneShot(UI_Sounds[i]);
        }
    }
    [Command(requiresAuthority = false)]
    public void SetWeapon(PlayerWeapon weapon, NetworkConnectionToClient sender = null)
    {
        switch (weapon.Weapon.WeaponCategory)
        {
            case ("main"):
                classData.mainWeapon = weapon;
                classData.mainWeaponPath = weapon.Weapon.PrefabPath;
                currentPlayerClass.ClassLoadout.MainWeapon = weapon;
                break;
            case ("secondary"):
                classData.secondWeapon = weapon;
                classData.secondWeaponPath = weapon.Weapon.PrefabPath;
                currentPlayerClass.ClassLoadout.SecondaryWeapon = weapon;
                break;
            case ("gadget"):
                classData.classGadget = weapon;
                classData.classGadgetPath = weapon.Weapon.PrefabPath;
                currentPlayerClass.ClassLoadout.Gadget = weapon;
                break;
            default:
                break;
        }

        TargetSyncWeaponLocal(sender, weapon.Weapon.WeaponCategory, weapon.Weapon.PrefabPath);
    }

    [TargetRpc]
    private void TargetSyncWeaponLocal(NetworkConnection target, string category, string prefabPath)
    {
        // 1. Обновляем локальную базу/переменные ТОЛЬКО У СЕБЯ
        switch (category)
        {
            case "main":
                currentPlayerClass.ClassLoadout.MainWeapon = classData.mainWeapon;
                break;
            case "secondary":
                currentPlayerClass.ClassLoadout.SecondaryWeapon = classData.secondWeapon;
                break;
            case "gadget":
                currentPlayerClass.ClassLoadout.Gadget = classData.classGadget;
                break;
        }

        // 2. Звук и UI
        RpcPlaySound(1); // Если это просто метод проигрывания звука у себя

        foreach (Transform child in weaponListPanel.transform)
        {
            Destroy(child.gameObject);
        }

        // 3. Сохранение в БД (Только локально!)
        StartCoroutine(DatabaseManager.Instance.SaveLoadout(currentPlayerClass.Id, classData.mainWeapon.Id, classData.secondWeapon.Id, classData.classGadget.Id, classData.granate.Id));

        // 4. Обновляем картинки
        UpdateButtons();
    }

    [ClientRpc]
    private void RpcSyncLoadout(ClassData syncedClassData)
    {
        // Обновляем данные на клиенте
        classData = syncedClassData;
        currentPlayerClass.ClassLoadout.MainWeapon = syncedClassData.mainWeapon;
        currentPlayerClass.ClassLoadout.SecondaryWeapon = syncedClassData.secondWeapon;
        currentPlayerClass.ClassLoadout.Gadget = syncedClassData.classGadget;

        StartCoroutine(DatabaseManager.Instance.SaveLoadout(currentPlayerClass.Id, classData.mainWeapon.Id, classData.secondWeapon.Id, classData.classGadget.Id, classData.granate.Id));

        // Обновляем UI только на клиенте

        UpdateButtons();
    }

    [ClientRpc]
    private void RpcSyncWeapon(PlayerWeapon weapon)
    {
        switch (weapon.Weapon.WeaponCategory)
        {
            case ("main"):
                classData.mainWeapon = weapon;
                classData.mainWeaponPath = weapon.Weapon.PrefabPath;
                currentPlayerClass.ClassLoadout.MainWeapon = weapon;
                break;
            case ("secondary"):
                classData.secondWeapon = weapon;
                classData.secondWeaponPath = weapon.Weapon.PrefabPath;
                currentPlayerClass.ClassLoadout.SecondaryWeapon = weapon;
                break;
            case ("gadget"):
                classData.classGadget = weapon;
                classData.classGadgetPath = weapon.Weapon.PrefabPath;
                currentPlayerClass.ClassLoadout.Gadget = weapon;
                break;
            default:
                break;
        }

        StartCoroutine(DatabaseManager.Instance.SaveLoadout(currentPlayerClass.Id, classData.mainWeapon.Id, classData.secondWeapon.Id, classData.classGadget.Id, classData.granate.Id));

        UpdateButtons();
    }

    public void SetGranade(PlayerGranate granade)
    {
        classData.granate = granade;
        classData.granatePath = granade.Granate.PrefabPath;
        currentPlayerClass.ClassLoadout.Granate = granade;

        RpcPlaySound(1);

        foreach (Transform child in weaponListPanel.transform)
        {
            Destroy(child.gameObject);
        }

        StartCoroutine(DatabaseManager.Instance.SaveLoadout(currentPlayerClass.Id, classData.mainWeapon.Id, classData.secondWeapon.Id, classData.classGadget.Id, classData.granate.Id));

        UpdateButtons();
    }

    public void ShowWeaponList(string weaponType)
    {
        RpcPlaySound(2);
        if (weaponType == "granade")
        {
            foreach (Transform child in weaponListPanel.transform)
            {
                Destroy(child.gameObject);
            }

            // Проверяем, что availableWeapons не null и содержит данные
            if (DatabaseManager.Instance.availableGranates == null || DatabaseManager.Instance.availableGranates.Count == 0)
            {
                Debug.LogWarning("Список доступного оружия пуст.");
                weaponListPanel.SetActive(false); // Скрываем панель, если нет оружия
                return;
            }

            // Заполняем список доступным оружием
            foreach (PlayerGranate granade in DatabaseManager.Instance.playerGranates)
            {
                GameObject weaponElement = Instantiate(granadeListElementPrefab, weaponListPanel.transform);
                GranadeListElement elementScript = weaponElement.GetComponent<GranadeListElement>();
                elementScript.classSelection = gameObject.GetComponent<ClassSelection>();
                // Загружаем иконку из пути, указанного в Weapon.IconPath

                // Устанавливаем данные оружия в элемент списка
                elementScript.SetGranadeData(granade); // Используем Weapon.Name как название
                                                        //elementScript.weaponId = weapon.Id; // Сохраняем ID оружия в элементе списка

                // Добавляем Listener на кнопку
                Button button = weaponElement.GetComponent<Button>();
                //button.onClick.AddListener(() => OnWeaponSelected(weapon));
            }

            weaponListPanel.SetActive(true); // Отображаем панель со списком оружия
        }
        else
        {

            foreach (Transform child in weaponListPanel.transform)
            {
                Destroy(child.gameObject);
            }

            // Проверяем, что availableWeapons не null и содержит данные
            if (DatabaseManager.Instance.availableWeapons == null || DatabaseManager.Instance.availableWeapons.Count == 0)
            {
                Debug.LogWarning("Список доступного оружия пуст.");
                weaponListPanel.SetActive(false); // Скрываем панель, если нет оружия
                return;
            }

            // Заполняем список доступным оружием
            foreach (PlayerWeapon weapon in DatabaseManager.Instance.availableWeapons)
            {
                if (weapon.Weapon.WeaponCategory == weaponType &&  (weapon.Weapon.ClassRestriction == classData.className || weapon.Weapon.ClassRestriction == "all"))
                {
                    GameObject weaponElement = Instantiate(weaponListElementPrefab, weaponListPanel.transform);
                    WeaponListElement elementScript = weaponElement.GetComponent<WeaponListElement>();
                    elementScript.classSelection = gameObject.GetComponent<ClassSelection>();
                    // Загружаем иконку из пути, указанного в Weapon.IconPath

                    // Устанавливаем данные оружия в элемент списка
                    elementScript.SetWeaponData(weapon); // Используем Weapon.Name как название
                                                         //elementScript.weaponId = weapon.Id; // Сохраняем ID оружия в элементе списка

                    // Добавляем Listener на кнопку
                    Button button = weaponElement.GetComponent<Button>();
                    //button.onClick.AddListener(() => OnWeaponSelected(weapon));
                }
            }

            weaponListPanel.SetActive(true); // Отображаем панель со списком оружия
        }
    }
}
