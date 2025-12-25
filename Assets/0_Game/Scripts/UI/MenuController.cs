// Assets/0_Game/Scripts/UI/MenuController.cs
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class MenuController : MonoBehaviour
{
    [Header("Основные панели")]
    public GameObject mainMenuPanel;
    public GameObject optionsPanel;
    public GameObject creditsPanel;
    public GameObject loadingPanel;
    
    [Header("Основные кнопки")]
    public Button playButton;
    public Button continueButton;
    public Button optionsButton;
    public Button creditsButton;
    public Button quitButton;
    public Button backButton;
    
    [Header("Настройки")]
    public Slider musicVolumeSlider;
    public Slider sfxVolumeSlider;
    public Toggle fullscreenToggle;
    public Dropdown resolutionDropdown;
    public Dropdown qualityDropdown;
    
    [Header("Загрузка")]
    public Slider loadingSlider;
    public Text loadingText;
    public Text loadingTipText;
    
    [Header("Титры")]
    public ScrollRect creditsScroll;
    public float creditsScrollSpeed = 20f;
    
    [Header("Audio")]
    public AudioClip buttonClickSound;
    public AudioClip menuMusic;
    
    // Приватные переменные
    private AudioSource audioSource;
    private bool isCreditsScrolling = false;
    private string[] loadingTips = {
        "Стреляйте в голову зомби для большего урона!",
        "Используйте разные виды оружия для разных ситуаций",
        "Не забывайте собирать монеты для покупки улучшений",
        "Комбо увеличивает получаемый опыт",
        "Разрушайте бочки - иногда они содержат полезные предметы",
        "Двигайтесь постоянно, чтобы избежать окружения",
        "Используйте укрытия для перезарядки",
        "Следите за волнами - с каждой волной зомби становятся сильнее"
    };
    
    private void Awake()
    {
        InitializeMenu();
    }
    
    private void Start()
    {
        PlayMenuMusic();
        UpdateContinueButton();
    }
    
    private void Update()
    {
        if (isCreditsScrolling && creditsScroll != null)
        {
            ScrollCredits();
        }
        
        // Горячие клавиши
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapePress();
        }
    }
    
    private void InitializeMenu()
    {
        // Найти AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        // Настроить кнопки
        if (playButton != null)
            playButton.onClick.AddListener(StartNewGame);
        
        if (continueButton != null)
            continueButton.onClick.AddListener(ContinueGame);
        
        if (optionsButton != null)
            optionsButton.onClick.AddListener(ShowOptions);
        
        if (creditsButton != null)
            creditsButton.onClick.AddListener(ShowCredits);
        
        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);
        
        if (backButton != null)
            backButton.onClick.AddListener(ShowMainMenu);
        
        // Настроить настройки
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.value = PlayerPrefs.GetFloat("MusicVolume", 0.7f);
            musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        }
        
        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.value = PlayerPrefs.GetFloat("SFXVolume", 0.8f);
            sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);
        }
        
        if (fullscreenToggle != null)
        {
            fullscreenToggle.isOn = Screen.fullScreen;
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }
        
        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            qualityDropdown.AddOptions(new System.Collections.Generic.List<string>(QualitySettings.names));
            qualityDropdown.value = QualitySettings.GetQualityLevel();
            qualityDropdown.onValueChanged.AddListener(SetQuality);
        }
        
        if (resolutionDropdown != null)
        {
            SetupResolutionDropdown();
        }
        
        // Показать главное меню
        ShowMainMenu();
    }
    
    private void SetupResolutionDropdown()
    {
        resolutionDropdown.ClearOptions();
        
        System.Collections.Generic.List<string> options = new System.Collections.Generic.List<string>();
        int currentResolutionIndex = 0;
        
        Resolution[] resolutions = Screen.resolutions;
        
        for (int i = 0; i < resolutions.Length; i++)
        {
            string option = $"{resolutions[i].width} x {resolutions[i].height}";
            options.Add(option);
            
            if (resolutions[i].width == Screen.currentResolution.width &&
                resolutions[i].height == Screen.currentResolution.height)
            {
                currentResolutionIndex = i;
            }
        }
        
        resolutionDropdown.AddOptions(options);
        resolutionDropdown.value = currentResolutionIndex;
        resolutionDropdown.onValueChanged.AddListener(SetResolution);
    }
    
    #region Навигация по меню
    
    public void ShowMainMenu()
    {
        HideAllPanels();
        mainMenuPanel.SetActive(true);
        
        PlayButtonSound();
    }
    
    public void ShowOptions()
    {
        HideAllPanels();
        optionsPanel.SetActive(true);
        
        PlayButtonSound();
    }
    
    public void ShowCredits()
    {
        HideAllPanels();
        creditsPanel.SetActive(true);
        
        // Начать прокрутку титров
        StartCreditsScroll();
        
        PlayButtonSound();
    }
    
    public void ShowLoadingScreen()
    {
        HideAllPanels();
        loadingPanel.SetActive(true);
        
        // Установить случайную подсказку
        if (loadingTipText != null)
        {
            string tip = loadingTips[Random.Range(0, loadingTips.Length)];
            loadingTipText.text = $"Совет: {tip}";
        }
    }
    
    private void HideAllPanels()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        if (loadingPanel != null) loadingPanel.SetActive(false);
        
        // Остановить прокрутку титров
        StopCreditsScroll();
    }
    
    private void HandleEscapePress()
    {
        if (optionsPanel != null && optionsPanel.activeSelf)
        {
            ShowMainMenu();
        }
        else if (creditsPanel != null && creditsPanel.activeSelf)
        {
            ShowMainMenu();
        }
    }
    
    #endregion
    
    #region Игровые действия
    
    public void StartNewGame()
    {
        PlayButtonSound();
        
        // Сбросить сохранение (опционально)
        // SaveSystem.Instance?.CreateNewSave();
        
        // Загрузить игровую сцену
        StartCoroutine(LoadGameScene("Game"));
    }
    
    public void ContinueGame()
    {
        PlayButtonSound();
        
        // Загрузить существующее сохранение
        if (SaveSystem.Instance != null && SaveSystem.Instance.HasSaveFile())
        {
            StartCoroutine(LoadGameScene("Game"));
        }
        else
        {
            // Если сохранения нет, начать новую игру
            StartNewGame();
        }
    }
    
    private IEnumerator LoadGameScene(string sceneName)
    {
        ShowLoadingScreen();
        
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;
        
        while (!operation.isDone)
        {
            float progress = Mathf.Clamp01(operation.progress / 0.9f);
            
            if (loadingSlider != null)
                loadingSlider.value = progress;
            
            if (loadingText != null)
                loadingText.text = $"Загрузка... {Mathf.Round(progress * 100)}%";
            
            if (operation.progress >= 0.9f)
            {
                // Ждем немного перед активацией сцены
                yield return new WaitForSeconds(1f);
                operation.allowSceneActivation = true;
            }
            
            yield return null;
        }
    }
    
    public void QuitGame()
    {
        PlayButtonSound();
        
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
    
    #endregion
    
    #region Настройки
    
    private void SetMusicVolume(float volume)
    {
        PlayerPrefs.SetFloat("MusicVolume", volume);
        
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(volume);
        }
    }
    
    private void SetSFXVolume(float volume)
    {
        PlayerPrefs.SetFloat("SFXVolume", volume);
        
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(volume);
        }
    }
    
    private void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
    }
    
    private void SetQuality(int qualityIndex)
    {
        QualitySettings.SetQualityLevel(qualityIndex);
    }
    
    private void SetResolution(int resolutionIndex)
    {
        Resolution[] resolutions = Screen.resolutions;
        
        if (resolutionIndex >= 0 && resolutionIndex < resolutions.Length)
        {
            Resolution resolution = resolutions[resolutionIndex];
            Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);
        }
    }
    
    public void SaveSettings()
    {
        PlayerPrefs.Save();
        ShowMainMenu();
        
        PlayButtonSound();
    }
    
    public void ResetSettings()
    {
        // Сбросить настройки к значениям по умолчанию
        if (musicVolumeSlider != null)
            musicVolumeSlider.value = 0.7f;
        
        if (sfxVolumeSlider != null)
            sfxVolumeSlider.value = 0.8f;
        
        if (fullscreenToggle != null)
            fullscreenToggle.isOn = true;
        
        if (qualityDropdown != null)
            qualityDropdown.value = 2;
        
        SaveSettings();
    }
    
    #endregion
    
    #region Титры
    
    private void StartCreditsScroll()
    {
        isCreditsScrolling = true;
        
        if (creditsScroll != null)
        {
            creditsScroll.verticalNormalizedPosition = 1f;
        }
    }
    
    private void StopCreditsScroll()
    {
        isCreditsScrolling = false;
    }
    
    private void ScrollCredits()
    {
        if (creditsScroll == null) return;
        
        // Прокрутка вниз
        creditsScroll.verticalNormalizedPosition -= Time.deltaTime * creditsScrollSpeed / 1000f;
        
        // Если долистали до конца, вернуться в меню
        if (creditsScroll.verticalNormalizedPosition <= 0.01f)
        {
            ShowMainMenu();
        }
    }
    
    #endregion
    
    #region Audio
    
    private void PlayMenuMusic()
    {
        if (AudioManager.Instance != null && menuMusic != null)
        {
            // AudioManager.Instance.PlayMusic(menuMusic);
        }
    }
    
    private void PlayButtonSound()
    {
        if (audioSource != null && buttonClickSound != null)
        {
            audioSource.PlayOneShot(buttonClickSound);
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayUISound("button_click");
        }
    }
    
    #endregion
    
    #region Утилиты
    
    private void UpdateContinueButton()
    {
        if (continueButton != null)
        {
            bool hasSave = SaveSystem.Instance != null && SaveSystem.Instance.HasSaveFile();
            continueButton.interactable = hasSave;
            
            if (!hasSave)
            {
                continueButton.GetComponentInChildren<Text>().text = "НОВАЯ ИГРА";
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(StartNewGame);
            }
        }
    }
    
    public void OpenURL(string url)
    {
        Application.OpenURL(url);
    }
    
    #endregion
    
    #region Статические методы
    
    public static void ShowPauseMenu()
    {
        MenuController menu = FindObjectOfType<MenuController>();
        if (menu != null)
        {
            menu.ShowOptions();
        }
    }
    
    public static void ReturnToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
    
    #endregion
}