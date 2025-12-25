// Assets/0_Game/Scripts/Camera/CameraController.cs
using UnityEngine;
using System.Collections;

public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }
    
    [Header("Основные настройки")]
    public Transform target; // Цель слежения (обычно игрок)
    public float smoothSpeed = 0.125f;
    public Vector3 offset = new Vector3(0f, 0f, -10f);
    public float minZoom = 5f;
    public float maxZoom = 10f;
    public float zoomSpeed = 2f;
    
    [Header("Границы камеры")]
    public bool useBounds = true;
    public Vector2 minBounds = new Vector2(-50f, -50f);
    public Vector2 maxBounds = new Vector2(50f, 50f);
    
    [Header("Эффекты")]
    public float shakeDuration = 0.1f;
    public float shakeMagnitude = 0.1f;
    
    // Компоненты
    private Camera cam;
    private float targetZoom;
    
    // Для эффектов
    private float shakeTimer = 0f;
    private Vector3 originalPosition;
    private bool isShaking = false;
    
    // Для плавного движения
    private Vector3 velocity = Vector3.zero;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        
        cam = GetComponent<Camera>();
        originalPosition = transform.localPosition;
        targetZoom = cam.orthographicSize;
    }
    
    private void Start()
    {
        if (target == null)
        {
            // Попытаться найти игрока
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
            }
        }
    }
    
    private void LateUpdate()
    {
        if (target == null) return;
        
        // Основное слежение
        FollowTarget();
        
        // Обработка зума
        HandleZoom();
        
        // Эффекты
        UpdateCameraEffects();
    }
    
    private void FollowTarget()
    {
        // Целевая позиция камеры
        Vector3 desiredPosition = target.position + offset;
        
        // Применение границ
        if (useBounds)
        {
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, minBounds.x, maxBounds.x);
            desiredPosition.y = Mathf.Clamp(desiredPosition.y, minBounds.y, maxBounds.y);
        }
        
        // Плавное движение
        Vector3 smoothedPosition = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothSpeed);
        transform.position = smoothedPosition;
    }
    
    private void HandleZoom()
    {
        // Изменение зума колесом мыши
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0f)
        {
            targetZoom -= scroll * zoomSpeed;
            targetZoom = Mathf.Clamp(targetZoom, minZoom, maxZoom);
        }
        
        // Плавный зум
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetZoom, Time.deltaTime * 5f);
    }
    
    #region Эффекты камеры
    
    public void ApplyShake(float duration = 0.1f, float magnitude = 0.1f)
    {
        if (!isShaking)
        {
            shakeDuration = duration;
            shakeMagnitude = magnitude;
            shakeTimer = 0f;
            isShaking = true;
            originalPosition = transform.localPosition;
        }
    }
    
    private void UpdateCameraEffects()
    {
        if (isShaking)
        {
            shakeTimer += Time.deltaTime;
            
            if (shakeTimer < shakeDuration)
            {
                // Случайное смещение
                float x = Random.Range(-1f, 1f) * shakeMagnitude;
                float y = Random.Range(-1f, 1f) * shakeMagnitude;
                
                transform.localPosition = originalPosition + new Vector3(x, y, 0f);
            }
            else
            {
                // Завершение тряски
                transform.localPosition = originalPosition;
                isShaking = false;
            }
        }
    }
    
    public void ApplyImpact(Vector3 direction, float force = 0.1f)
    {
        // Эффект отдачи
        StartCoroutine(ImpactEffect(direction, force));
    }
    
    private IEnumerator ImpactEffect(Vector3 direction, float force)
    {
        Vector3 startPos = transform.localPosition;
        Vector3 targetPos = startPos + direction.normalized * force;
        
        float duration = 0.1f;
        float elapsed = 0f;
        
        // Отдача
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localPosition = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }
        
        // Возврат
        elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localPosition = Vector3.Lerp(targetPos, startPos, t);
            yield return null;
        }
        
        transform.localPosition = startPos;
    }
    
    public void ZoomIn(float targetSize, float duration = 1f)
    {
        StartCoroutine(ZoomEffect(targetSize, duration));
    }
    
    private IEnumerator ZoomEffect(float targetSize, float duration)
    {
        float startSize = cam.orthographicSize;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            cam.orthographicSize = Mathf.Lerp(startSize, targetSize, t);
            yield return null;
        }
        
        cam.orthographicSize = targetSize;
    }
    
    #endregion
    
    #region Утилиты
    
    public bool IsTargetInView(Vector3 targetPosition)
    {
        Vector3 viewportPoint = cam.WorldToViewportPoint(targetPosition);
        return viewportPoint.x >= 0 && viewportPoint.x <= 1 && 
               viewportPoint.y >= 0 && viewportPoint.y <= 1;
    }
    
    public Vector3 GetMouseWorldPosition()
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = -cam.transform.position.z;
        return cam.ScreenToWorldPoint(mousePos);
    }
    
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }
    
    public void SetBounds(Vector2 min, Vector2 max)
    {
        minBounds = min;
        maxBounds = max;
        useBounds = true;
    }
    
    public void DisableBounds()
    {
        useBounds = false;
    }
    
    #endregion
    
    #region Для других систем
    
    public void OnPlayerDamaged()
    {
        ApplyShake(0.2f, 0.15f);
    }
    
    public void OnWeaponFired()
    {
        ApplyShake(0.05f, 0.05f);
    }
    
    public void OnExplosion()
    {
        ApplyShake(0.3f, 0.2f);
    }
    
    public void OnBossSpawn()
    {
        StartCoroutine(BossIntroEffect());
    }
    
    private IEnumerator BossIntroEffect()
    {
        // Эффект при появлении босса
        float originalZoom = cam.orthographicSize;
        
        // Отъезд камеры
        yield return ZoomEffect(originalZoom * 1.5f, 1f);
        yield return new WaitForSeconds(1f);
        
        // Возврат
        yield return ZoomEffect(originalZoom, 1f);
    }
    
    #endregion
    
    #region Отладка
    
    private void OnDrawGizmosSelected()
    {
        if (useBounds)
        {
            Gizmos.color = Color.green;
            Vector3 center = new Vector3(
                (minBounds.x + maxBounds.x) / 2f,
                (minBounds.y + maxBounds.y) / 2f,
                transform.position.z
            );
            
            Vector3 size = new Vector3(
                maxBounds.x - minBounds.x,
                maxBounds.y - minBounds.y,
                0.1f
            );
            
            Gizmos.DrawWireCube(center, size);
        }
    }
    
    #endregion
}