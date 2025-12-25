// Assets/0_Game/Scripts/Core/AudioManager.cs
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class Sound
{
    public string name;
    public AudioClip clip;
    
    [Range(0f, 1f)] public float volume = 0.7f;
    [Range(0.1f, 3f)] public float pitch = 1f;
    public bool loop = false;
    public bool playOnAwake = false;
    
    [HideInInspector] public AudioSource source;
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    
    [Header("Настройки звука")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float musicVolume = 0.7f;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;
    
    [Header("Звуки")]
    public Sound[] sounds;
    
    [Header("Музыка")]
    public AudioClip[] musicTracks;
    public float musicFadeDuration = 1f;
    
    // Ссылки на источники звука
    private AudioSource musicSource;
    private AudioSource ambientSource;
    private List<AudioSource> sfxSources = new List<AudioSource>();
    private Dictionary<string, Sound> soundDictionary = new Dictionary<string, Sound>();
    
    // Музыка
    private int currentTrackIndex = 0;
    private bool isMusicPlaying = false;
    private Coroutine musicFadeCoroutine;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudioSystem();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Start()
    {
        // Загрузить настройки
        LoadAudioSettings();
        
        // Начать воспроизведение музыки
        PlayMusic();
    }
    
    private void InitializeAudioSystem()
    {
        // Создать источники звука
        GameObject musicObj = new GameObject("MusicSource");
        musicObj.transform.SetParent(transform);
        musicSource = musicObj.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        
        GameObject ambientObj = new GameObject("AmbientSource");
        ambientObj.transform.SetParent(transform);
        ambientSource = ambientObj.AddComponent<AudioSource>();
        ambientSource.loop = true;
        ambientSource.playOnAwake = false;
        
        // Инициализировать звуки
        foreach (Sound sound in sounds)
        {
            GameObject soundObj = new GameObject($"Sound_{sound.name}");
            soundObj.transform.SetParent(transform);
            
            AudioSource source = soundObj.AddComponent<AudioSource>();
            source.clip = sound.clip;
            source.volume = sound.volume * sfxVolume * masterVolume;
            source.pitch = sound.pitch;
            source.loop = sound.loop;
            source.playOnAwake = false;
            
            sound.source = source;
            soundDictionary[sound.name] = sound;
            
            if (!sound.loop)
            {
                sfxSources.Add(source);
            }
        }
        
        Debug.Log($"Аудио система инициализирована. Звуков: {sounds.Length}");
    }
    
    #region Управление звуком
    
    public void PlaySound(string soundName)
    {
        if (soundDictionary.ContainsKey(soundName))
        {
            Sound sound = soundDictionary[soundName];
            
            if (sound.source != null)
            {
                sound.source.volume = sound.volume * sfxVolume * masterVolume;
                sound.source.pitch = sound.pitch;
                
                if (sound.loop && !sound.source.isPlaying)
                {
                    sound.source.Play();
                }
                else if (!sound.loop)
                {
                    sound.source.PlayOneShot(sound.clip);
                }
            }
        }
        else
        {
            Debug.LogWarning($"Звук '{soundName}' не найден!");
        }
    }
    
    public void StopSound(string soundName)
    {
        if (soundDictionary.ContainsKey(soundName))
        {
            Sound sound = soundDictionary[soundName];
            if (sound.source != null && sound.source.isPlaying)
            {
                sound.source.Stop();
            }
        }
    }
    
    public void PlayRandomSound(string[] soundNames)
    {
        if (soundNames.Length > 0)
        {
            string randomSound = soundNames[Random.Range(0, soundNames.Length)];
            PlaySound(randomSound);
        }
    }
    
    public void PlaySoundAtPosition(string soundName, Vector3 position, float spatialBlend = 1f)
    {
        if (soundDictionary.ContainsKey(soundName))
        {
            Sound sound = soundDictionary[soundName];
            
            // Создать временный источник звука для 3D позиционирования
            GameObject tempAudioObj = new GameObject($"TempAudio_{soundName}");
            tempAudioObj.transform.position = position;
            
            AudioSource tempSource = tempAudioObj.AddComponent<AudioSource>();
            tempSource.clip = sound.clip;
            tempSource.volume = sound.volume * sfxVolume * masterVolume;
            tempSource.pitch = sound.pitch;
            tempSource.spatialBlend = spatialBlend;
            tempSource.Play();
            
            // Уничтожить после воспроизведения
            Destroy(tempAudioObj, sound.clip.length + 0.1f);
        }
    }
    
    #endregion
    
    #region Управление музыкой
    
    public void PlayMusic()
    {
        if (musicTracks.Length == 0 || musicSource == null) return;
        
        if (!isMusicPlaying)
        {
            currentTrackIndex = Random.Range(0, musicTracks.Length);
            StartCoroutine(PlayMusicSequence());
        }
    }
    
    private IEnumerator PlayMusicSequence()
    {
        isMusicPlaying = true;
        
        while (isMusicPlaying)
        {
            // Воспроизвести текущий трек
            musicSource.clip = musicTracks[currentTrackIndex];
            musicSource.volume = musicVolume * masterVolume;
            musicSource.Play();
            
            Debug.Log($"Воспроизведение музыки: {musicTracks[currentTrackIndex].name}");
            
            // Ждать окончания трека
            yield return new WaitForSeconds(musicTracks[currentTrackIndex].length);
            
            // Выбрать следующий трек (случайно, но не повторять предыдущий)
            int newIndex;
            do
            {
                newIndex = Random.Range(0, musicTracks.Length);
            } while (newIndex == currentTrackIndex && musicTracks.Length > 1);
            
            currentTrackIndex = newIndex;
        }
    }
    
    public void StopMusic()
    {
        if (musicSource != null && musicSource.isPlaying)
        {
            StartCoroutine(FadeOutMusic());
        }
        isMusicPlaying = false;
    }
    
    public void PauseMusic()
    {
        if (musicSource != null)
        {
            musicSource.Pause();
        }
    }
    
    public void ResumeMusic()
    {
        if (musicSource != null && !musicSource.isPlaying)
        {
            musicSource.UnPause();
        }
    }
    
    public void NextTrack()
    {
        if (musicTracks.Length == 0) return;
        
        currentTrackIndex = (currentTrackIndex + 1) % musicTracks.Length;
        
        if (musicSource != null && musicSource.isPlaying)
        {
            StartCoroutine(CrossfadeToNextTrack());
        }
    }
    
    private IEnumerator FadeOutMusic()
    {
        float startVolume = musicSource.volume;
        
        for (float t = 0; t < musicFadeDuration; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(startVolume, 0f, t / musicFadeDuration);
            yield return null;
        }
        
        musicSource.Stop();
        musicSource.volume = startVolume;
    }
    
    private IEnumerator CrossfadeToNextTrack()
    {
        // Плавно уменьшить громкость текущего трека
        float startVolume = musicSource.volume;
        
        for (float t = 0; t < musicFadeDuration / 2; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(startVolume, 0f, t / (musicFadeDuration / 2));
            yield return null;
        }
        
        // Переключить трек
        musicSource.Stop();
        musicSource.clip = musicTracks[currentTrackIndex];
        musicSource.Play();
        
        // Плавно увеличить громкость нового трека
        for (float t = 0; t < musicFadeDuration / 2; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(0f, startVolume, t / (musicFadeDuration / 2));
            yield return null;
        }
        
        musicSource.volume = startVolume;
    }
    
    #endregion
    
    #region Настройки громкости
    
    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
        SaveAudioSettings();
    }
    
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        
        if (musicSource != null)
        {
            musicSource.volume = musicVolume * masterVolume;
        }
        
        SaveAudioSettings();
    }
    
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
        SaveAudioSettings();
    }
    
    private void UpdateAllVolumes()
    {
        // Обновить музыку
        if (musicSource != null)
        {
            musicSource.volume = musicVolume * masterVolume;
        }
        
        // Обновить фоновые звуки
        if (ambientSource != null)
        {
            ambientSource.volume = sfxVolume * masterVolume;
        }
        
        // Обновить все звуки
        foreach (Sound sound in soundDictionary.Values)
        {
            if (sound.source != null)
            {
                sound.source.volume = sound.volume * sfxVolume * masterVolume;
            }
        }
    }
    
    #endregion
    
    #region Сохранение и загрузка настроек
    
    private void LoadAudioSettings()
    {
        masterVolume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        musicVolume = PlayerPrefs.GetFloat("MusicVolume", 0.7f);
        sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 0.8f);
        
        UpdateAllVolumes();
    }
    
    private void SaveAudioSettings()
    {
        PlayerPrefs.SetFloat("MasterVolume", masterVolume);
        PlayerPrefs.SetFloat("MusicVolume", musicVolume);
        PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
        PlayerPrefs.Save();
    }
    
    #endregion
    
    #region Специальные эффекты
    
    public void PlayWeaponSound(string weaponType, bool isCritical = false)
    {
        string soundName = $"weapon_{weaponType.ToLower()}";
        
        if (isCritical)
        {
            soundName += "_critical";
        }
        
        PlaySound(soundName);
    }
    
    public void PlayZombieSound(string zombieType, string action)
    {
        string soundName = $"zombie_{zombieType.ToLower()}_{action}";
        PlaySound(soundName);
    }
    
    public void PlayUISound(string uiAction)
    {
        string soundName = $"ui_{uiAction}";
        PlaySound(soundName);
    }
    
    public void PlayExplosionSound(float size = 1f)
    {
        string[] explosionSounds = { "explosion_small", "explosion_medium", "explosion_large" };
        
        int index = size switch
        {
            < 2f => 0,
            < 4f => 1,
            _ => 2
        };
        
        PlaySound(explosionSounds[index]);
    }
    
    #endregion
    
    #region Утилиты
    
    public bool IsSoundPlaying(string soundName)
    {
        if (soundDictionary.ContainsKey(soundName))
        {
            return soundDictionary[soundName].source.isPlaying;
        }
        return false;
    }
    
    public void StopAllSFX()
    {
        foreach (AudioSource source in sfxSources)
        {
            if (source.isPlaying)
            {
                source.Stop();
            }
        }
    }
    
    public void PauseAllAudio()
    {
        if (musicSource != null && musicSource.isPlaying)
        {
            musicSource.Pause();
        }
        
        foreach (AudioSource source in sfxSources)
        {
            if (source.isPlaying)
            {
                source.Pause();
            }
        }
    }
    
    public void ResumeAllAudio()
    {
        if (musicSource != null && !musicSource.isPlaying)
        {
            musicSource.UnPause();
        }
        
        foreach (AudioSource source in sfxSources)
        {
            if (!source.isPlaying)
            {
                source.UnPause();
            }
        }
    }
    
    #endregion
    
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            PauseAllAudio();
        }
        else
        {
            ResumeAllAudio();
        }
    }
    
    private void OnApplicationQuit()
    {
        SaveAudioSettings();
    }
}