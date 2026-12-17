using UnityEngine;

public class MonkTower : MonoBehaviour
{
    [Header("Attributes")]
    public float range = 3f;
    public float fireRate = 2f;
    public int damage = 300;
    private float fireCountdown = 0f;

    [Header("Referensi")]
    public GameObject explosionPrefab;

    private Transform target;
    private Animator monkAnimator;

    // Bonus dari SpecialTile
    private float tileDamageMult = 1f;
    private float tileCooldownMult = 1f;
    private float tileExtraRange = 0f;

    public void ApplyTileBonus(float dmgMult, float cdMult, float extraRange)
    {
        tileDamageMult = dmgMult;
        tileCooldownMult = cdMult;
        tileExtraRange = extraRange;
    }

    private void Awake()
    {
        monkAnimator = GetComponent<Animator>();
        InvokeRepeating("UpdateTarget", 0f, 0.5f);
    }

    private void UpdateTarget()
    {
        float effectiveRange = range + tileExtraRange;
        Collider2D[] enemies = Physics2D.OverlapCircleAll(transform.position, effectiveRange);
        float shortestDistance = Mathf.Infinity;
        Transform nearestEnemy = null;

        foreach (Collider2D enemy in enemies)
        {
            EnemyHealth enemyScript = enemy.GetComponent<EnemyHealth>();
            if (enemyScript != null)
            {
                float distanceToEnemy = Vector2.Distance(transform.position, enemy.transform.position);
                if (distanceToEnemy < shortestDistance)
                {
                    shortestDistance = distanceToEnemy;
                    nearestEnemy = enemy.transform;
                }
            }
        }

        if (nearestEnemy != null && shortestDistance <= effectiveRange)
        {
            target = nearestEnemy;
        }
        else
        {
            target = null;
        }
    }

    private void Update()
    {
        if (target == null) return;

        if (fireCountdown <= 0f)
        {
            monkAnimator.SetTrigger("Attack");

            float buffSpeed = BuffManager.main != null ? BuffManager.main.monkAttackSpeedMultiplier : 1f;
            float effectiveFireRate = fireRate * buffSpeed;
            fireCountdown = (1f / effectiveFireRate) * tileCooldownMult;
        }

        float slowMult = TryGetComponent(out BossSlowEffect slow) ? slow.SpeedMultiplier : 1f;
fireCountdown -= Time.deltaTime * slowMult;
    }

    public void SpawnExplosionAtTarget()
    {
        if (explosionPrefab == null || target == null) return;

        GameObject explosion = Instantiate(explosionPrefab, target.position, Quaternion.identity);
        MonkExplosionAoE explosionScript = explosion.GetComponent<MonkExplosionAoE>();
        if (explosionScript != null)
        {
            int finalDamage = Mathf.RoundToInt(damage * tileDamageMult);
            explosionScript.Setup(finalDamage);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, range + tileExtraRange);
    }
}