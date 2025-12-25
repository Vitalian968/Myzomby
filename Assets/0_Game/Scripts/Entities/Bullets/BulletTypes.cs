// Assets/0_Game/Scripts/Entities/Bullets/BulletTypes.cs
using UnityEngine;
using System.Collections;

// Лазерный луч
public class LaserBeam : MonoBehaviour
{
    [Header("Настройки лазера")]
    public float range = 20f;
    public float duration = 0.5f;
    public int damagePerTick = 5;
    public float tickRate = 0.1f;
    public Color laserColor = Color.cyan;
    
    [Header("Компоненты")]
    public LineRenderer lineRenderer;
    public ParticleSystem startParticles;
    public ParticleSystem endParticles;
    
    private float timer = 0f;
    private float tickTimer = 0f;
    private bool isActive = true;
    
    private void Start()
    {
        SetupLaser();
        CastLaser();
    }
    
    private void Update()
    {
        if (!isActive) return;
        
        timer += Time.deltaTime;
        tickTimer += Time.deltaTime;
        
        // Мерцание
        float alpha = Mathf.Sin(timer * 20f) * 0.3f + 0.7f;
        Color colorWithAlpha = new Color(laserColor.r, laserColor.g, laserColor.b, alpha);
        lineRenderer.startColor = colorWithAlpha;
        lineRenderer.endColor = new Color(laserColor.r, laserColor.g, laserColor.b, alpha * 0.5f);
        
        // Нанесение урона
        if (tickTimer >= tickRate)
        {
            DamageAlongLaser();
            tickTimer = 0f;
        }
        
        // Завершение
        if (timer >= duration)
        {
            FadeOut();
        }
    }
    
    private void SetupLaser()
    {
        if (lineRenderer == null)
            lineRenderer = GetComponent<LineRenderer>();
        
        lineRenderer.startColor = laserColor;
        lineRenderer.endColor = new Color(laserColor.r, laserColor.g, laserColor.b, 0.5f);
        lineRenderer.startWidth = 0.3f;
        lineRenderer.endWidth = 0.1f;
        
        if (startParticles != null)
            startParticles.Play();
    }
    
    private void CastLaser()
    {
        Vector2 direction = transform.up;
        RaycastHit2D hit = Physics2D.Raycast(transform.position, direction, range);
        
        Vector3 endPoint;
        if (hit.collider != null)
        {
            endPoint = hit.point;
            
            // Нанести урон цели
            if (hit.collider.CompareTag("Zombie"))
            {
                ZombieController zombie = hit.collider.GetComponent<ZombieController>();
                if (zombie != null)
                {
                    zombie.TakeDamage(damagePerTick * 2);
                }
            }
        }
        else
        {
            endPoint = transform.position + (Vector3)direction * range;
        }
        
        // Установить точки линии
        lineRenderer.SetPosition(0, transform.position);
        lineRenderer.SetPosition(1, endPoint);
        
        // Частицы на конце
        if (endParticles != null)
        {
            endParticles.transform.position = endPoint;
            endParticles.Play();
        }
    }
    
    private void DamageAlongLaser()
    {
        Vector2 direction = transform.up;
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, direction, range);
        
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider.CompareTag("Zombie"))
            {
                ZombieController zombie = hit.collider.GetComponent<ZombieController>();
                if (zombie != null)
                {
                    zombie.TakeDamage(damagePerTick);
                }
            }
        }
    }
    
    private void FadeOut()
    {
        isActive = false;
        
        // Плавное исчезновение
        StartCoroutine(FadeOutRoutine());
    }
    
    private IEnumerator FadeOutRoutine()
    {
        float fadeTime = 0.2f;
        float elapsed = 0f;
        
        Color startColor = lineRenderer.startColor;
        Color endColor = lineRenderer.endColor;
        
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeTime;
            
            lineRenderer.startColor = Color.Lerp(startColor, Color.clear, t);
            lineRenderer.endColor = Color.Lerp(endColor, Color.clear, t);
            
            yield return null;
        }
        
        Destroy(gameObject);
    }
}

// Огнемет
public class FlamethrowerParticle : MonoBehaviour
{
    public int damage = 3;
    public float lifetime = 0.5f;
    public float speed = 10f;
    
    private float timer = 0f;
    private ParticleSystem particles;
    
    private void Start()
    {
        particles = GetComponent<ParticleSystem>();
        Destroy(gameObject, lifetime);
    }
    
    private void Update()
    {
        timer += Time.deltaTime;
        
        // Движение
        transform.position += transform.up * speed * Time.deltaTime;
        
        // Уменьшение размера
        float scale = 1f - (timer / lifetime);
        transform.localScale = Vector3.one * scale;
    }
    
    private void OnParticleCollision(GameObject other)
    {
        if (other.CompareTag("Zombie"))
        {
            ZombieController zombie = other.GetComponent<ZombieController>();
            if (zombie != null)
            {
                zombie.TakeDamage(damage);
                
                // Эффект горения
                zombie.SlowDown(0.7f, 1f);
            }
        }
    }
}

// Тесла-дуга (цепная молния)
public class TeslaArc : MonoBehaviour
{
    public int damage = 12;
    public int maxTargets = 3;
    public float arcDuration = 0.3f;
    public Color arcColor = new Color(0f, 0.8f, 1f);
    
    private LineRenderer lineRenderer;
    private Transform[] targets;
    private float timer = 0f;
    
    public void Initialize(Transform[] targetTransforms)
    {
        targets = targetTransforms;
        SetupArc();
        
        // Нанести урон всем целям
        foreach (Transform target in targets)
        {
            if (target != null)
            {
                ZombieController zombie = target.GetComponent<ZombieController>();
                if (zombie != null)
                {
                    zombie.TakeDamage(damage);
                }
            }
        }
        
        Destroy(gameObject, arcDuration);
    }
    
    private void SetupArc()
    {
        lineRenderer = gameObject.AddComponent<LineRenderer>();
        lineRenderer.positionCount = targets.Length;
        lineRenderer.startColor = arcColor;
        lineRenderer.endColor = new Color(arcColor.r, arcColor.g, arcColor.b, 0.5f);
        lineRenderer.startWidth = 0.2f;
        lineRenderer.endWidth = 0.05f;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null)
            {
                lineRenderer.SetPosition(i, targets[i].position);
            }
        }
    }
    
    private void Update()
    {
        timer += Time.deltaTime;
        
        // Мерцание
        float alpha = Mathf.Sin(timer * 30f) * 0.4f + 0.6f;
        lineRenderer.startColor = new Color(arcColor.r, arcColor.g, arcColor.b, alpha);
        lineRenderer.endColor = new Color(arcColor.r, arcColor.g, arcColor.b, alpha * 0.5f);
    }
}