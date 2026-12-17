using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public class EnemyMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    private Animator anim; 

    [Header("Attributes")]
    [SerializeField] private float moveSpeed = 2f;
    public int attackDamage = 100; // Damage ke Knight
    public int baseDamage = 1;     // Damage ke Markas 
    public float attackCooldown = 1.5f; 

    [Header("Scaling Kecepatan per Wave")]
    [Tooltip("Kenaikan kecepatan tiap wave (0.03 = +3% per wave)")]
    [SerializeField] private float speedBonusPerWave = 0.03f;
    [Tooltip("Batas maksimal kecepatan (1.5 = maksimal +50% dari speed awal)")]
    [SerializeField] private float maxSpeedMultiplier = 1.5f;

    private Transform target;
    private int pathIndex = 0;

    [Header("Sensor Knight (Defender)")]
    public LayerMask defenderLayer; 
    public float stopDistance = 0.6f; 
    
    private float currentSpeed;
    private float lastAttackTime;
    private float originalSpeed;

    private void Start() 
    {
        anim = GetComponent<Animator>();
        target = LevelManager.main.path[pathIndex];
        currentSpeed = moveSpeed;
        originalSpeed = moveSpeed;
    }

    private void Update()
    {
        if (target == null) return;

        if (currentSpeed > 0f)
        {
            if (Vector2.Distance(target.position, transform.position) <= 0.1f) 
            {
                pathIndex++;
                
                if (pathIndex == LevelManager.main.path.Length)
                {
                    // Hanya berikan damage jika baseDamage lebih dari 0
                    if (baseDamage > 0)
                    {
                        GameManager.main.BaseTakeDamage(baseDamage);
                    }
                    
                    EnemySpawner.OnEnemyDestroy.Invoke();
                    Destroy(gameObject);
                    return;
                } 
                else
                {
                    target = LevelManager.main.path[pathIndex];
                }
            }
        }
    }

    private void FixedUpdate()
    {
        if (target == null) return;

        Vector2 direction = (target.position - transform.position).normalized;

        // 1. Sensor sekarang mendeteksi Knight tanpa peduli nilai attackDamage musuh
        Collider2D hitDefender = Physics2D.OverlapCircle(transform.position, stopDistance, defenderLayer);

        if (hitDefender != null)
        {
            currentSpeed = 0f; // Domba (dan musuh lain) akan berhenti di sini

            // 2. Hanya jalankan animasi memukul dan damage jika musuh punya attackDamage > 0
            if (attackDamage > 0 && Time.time >= lastAttackTime + attackCooldown)
            {
                if (anim != null) anim.SetTrigger("Attack"); 
                
                KnightHealth knight = hitDefender.GetComponent<KnightHealth>();
                if (knight != null)
                {
                    knight.TakeDamage(attackDamage);
                }
                lastAttackTime = Time.time;
            }
        }
        else
        {
            currentSpeed = originalSpeed; 
        }

        rb.linearVelocity = direction * currentSpeed;

        float absoluteX = Mathf.Abs(transform.localScale.x);
        
        if (direction.x > 0)
        {
            transform.localScale = new Vector3(absoluteX, transform.localScale.y, transform.localScale.z);
        }
        else if (direction.x < 0)
        {
            transform.localScale = new Vector3(-absoluteX, transform.localScale.y, transform.localScale.z);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, stopDistance);
    }

    public void BoostSpeed(int waveNumber)
    {
        float multiplier = 1f + ((waveNumber - 1) * speedBonusPerWave);
        multiplier = Mathf.Min(multiplier, maxSpeedMultiplier);
        MultiplySpeed(multiplier);
    }

    public void ApplySlowEffect(float slowMultiplier)
    {
        originalSpeed = moveSpeed * slowMultiplier;
        if (currentSpeed > 0f) currentSpeed = originalSpeed; 
    }

    public void RemoveSlowEffect()
    {
        originalSpeed = moveSpeed;
        if (currentSpeed > 0f) currentSpeed = originalSpeed; 
    }

    public void MultiplySpeed(float multiplier)
    {
        moveSpeed *= multiplier;
        originalSpeed = moveSpeed;
        if (currentSpeed > 0f)
        {
            currentSpeed = originalSpeed;
        }
    }
}