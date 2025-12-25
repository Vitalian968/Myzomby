// Assets/0_Game/Scripts/Systems/Economy/CoinController.cs
using UnityEngine;
using System.Collections;

public class CoinController : MonoBehaviour
{
    [Header("Основные настройки")]
    public int value = 1;
    public float lifetime = 30f;
    public float magnetRange = 3f;
    public float magnetSpeed = 5f;
    
    [Header("Визуальные эффекты")]
    public ParticleSystem collectEffect;
    public AudioClip collectSound;
    public float floatAmplitude = 0.2f;
    public float floatSpeed = 2f;
    
    [Header("Вращение")]
    public float rotationSpeed = 90f;
    public bool randomRotation = true;
    
    // Компоненты
    private SpriteRenderer spriteRenderer;
    private Collider2D coinCollider;
    private AudioSource audioSource;
    
    // Состояние
    private bool isCollected = false;
    private bool isMagnetized = false;
    private Transform magnetTarget;
    private float floatTimer = 0f;
    private Vector3 startPosition;
    
    private void Awake()
    {
        InitializeComponents();
    }
    
    private void Start()
    {
        startPosition = transform.position;
        
        // Случайное начальное вращение
        if (randomRotation)
        {
            floatTimer = Random.Range(0f, Mathf.PI * 2f);
        }
        
        // Автоуничтожение через время
        if (lifetime > 0)
        {
            Destroy(gameObject, lifetime);
        }
    }
    
    private void Update()
    {
        if (isCollected) return;
        
        // Плавное парение
        UpdateFloating();
        
        // Вращение
        UpdateRotation();
        
        // Магнитный эффект к игроку
        if (isMagnetized && magnetTarget != null)
        {
            MoveTowardsTarget();
        }
        else
        {
            // Проверка игрока в радиусе магнита
            CheckForMagnet();
        }
    }
    
    private void InitializeComponents()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        coinCollider = GetComponent<Collider2D>();
        audioSource = GetComponent<AudioSource>();
        
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.maxDistance = 15f;
        }
    }
    
    private void UpdateFloating()
    {
        floatTimer += Time.deltaTime * floatSpeed;
        
        float yOffset = Mathf.Sin(floatTimer) * floatAmplitude;
        transform.position = startPosition + new Vector3(0f, yOffset, 0f);
    }
    
    private void UpdateRotation()
    {
        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
    }
    
    private void CheckForMagnet()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            float distance = Vector3.Distance(transform.position, player.transform.position);
            
            if (distance <= magnetRange)
            {
                isMagnetized = true;
                magnetTarget = player.transform;
            }
        }
    }
    
    private void MoveTowardsTarget()
    {
        if (magnetTarget == null) return;
        
        Vector3 direction = (magnetTarget.position - transform.position).normalized;
        transform.position += direction * magnetSpeed * Time.deltaTime;
        
        // Ускорение при приближении
        float distance = Vector3.Distance(transform.position, magnetTarget.position);
        if (distance < 1f)
        {
            magnetSpeed = Mathf.Lerp(magnetSpeed, 10f, Time.deltaTime * 5f);
        }
    }
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected) return;
        
        if (other.CompareTag("Player"))
        {
            CollectCoin(other.GetComponent<PlayerController>());
        }
    }
    
    public void CollectCoin(PlayerController player = null)
    {
        if (isCollected) return;
        
        isCollected = true;
        
        // Отключить коллайдер и визуал
        if (coinCollider != null)
            coinCollider.enabled = false;
        
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;
        
        // Эффект сбора
        PlayCollectEffect();
        
        // Звук
        PlayCollectSound();
        
        // Дать монету игроку
        if (player != null)
        {
            player.AddCoin(value);
        }
        else
        {
            // Или GameManager
            GameManager.Instance?.AddCoin(value);
        }
        
        // Уничтожить через короткое время
        Destroy(gameObject, 2f);
    }
    
    private void PlayCollectEffect()
    {
        if (collectEffect != null)
        {
            ParticleSystem effect = Instantiate(collectEffect, transform.position, Quaternion.identity);
            effect.Play();
            
            // Изменить цвет в зависимости от значения
            if (value > 1)
            {
                ParticleSystem.MainModule main = effect.main;
                main.startColor = Color.Lerp(Color.yellow, Color.red, Mathf.Min(value / 10f, 1f));
            }
            
            Destroy(effect.gameObject, 2f);
        }
    }
    
    private void PlayCollectSound()
    {
        if (collectSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(collectSound);
        }
        else
        {
            // Использовать AudioManager
            AudioManager.Instance?.PlaySound("coin_collect");
        }
    }
    
    // Методы для внешнего управления
    
    public void SetValue(int newValue)
    {
        value = newValue;
        UpdateVisuals();
    }
    
    public void SetMagnetRange(float range)
    {
        magnetRange = range;
    }
    
    public void AttractToTarget(Transform target)
    {
        isMagnetized = true;
        magnetTarget = target;
    }
    
    private void UpdateVisuals()
    {
        if (spriteRenderer == null) return;
        
        // Изменить размер в зависимости от значения
        float sizeMultiplier = 1f + (value - 1) * 0.1f;
        transform.localScale = Vector3.one * Mathf.Min(sizeMultiplier, 2f);
        
        // Изменить цвет в зависимости от значения
        if (value == 1)
        {
            spriteRenderer.color = Color.yellow;
        }
        else if (value <= 5)
        {
            spriteRenderer.color = new Color(1f, 0.7f, 0f); // Оранжевый
        }
        else
        {
            spriteRenderer.color = Color.red;
        }
    }
    
    // Для пула объектов
    
    public void ResetCoin()
    {
        isCollected = false;
        isMagnetized = false;
        magnetTarget = null;
        
        if (coinCollider != null)
            coinCollider.enabled = true;
        
        if (spriteRenderer != null)
            spriteRenderer.enabled = true;
        
        transform.localScale = Vector3.one;
    }
    
    private void OnDrawGizmosSelected()
    {
        // Радиус магнита
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, magnetRange);
    }
}