using UnityEngine;

public class Turret : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject arrowPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private Animator animator;

    [Header("Attributes")]
    [SerializeField] private float targetingRange = 3f;
    [SerializeField] private float fireRate = 1f;

    [Header("Audio Tembakan")]
    public AudioSource sumberSuara;
    public AudioClip suaraSwish;
    private static float waktuBolehBunyiTembak = 0f;

    private Transform currentTarget;
    private float timeUntilFire;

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

    private void Update()
    {
        float slowMult = TryGetComponent(out BossSlowEffect slow) ? slow.SpeedMultiplier : 1f;
timeUntilFire += Time.deltaTime * slowMult;
        FindTarget();

        if (currentTarget == null) return;

        RotateTowardsTarget();

        float buffSpeed = BuffManager.main != null ? BuffManager.main.archerAttackSpeedMultiplier : 1f;
        float effectiveFireRate = (fireRate * buffSpeed) / tileCooldownMult;

        if (timeUntilFire >= 1f / effectiveFireRate)
        {
            if (animator != null)
            {
                animator.ResetTrigger("Shoot");
                animator.SetTrigger("Shoot");
            }
            timeUntilFire = 0f;
        }
    }

    private void FindTarget()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        float shortestDistance = Mathf.Infinity;
        GameObject nearestEnemy = null;

        float buffRange = BuffManager.main != null ? BuffManager.main.archerAttackRangeMultiplier : 1f;
        float effectiveRange = (targetingRange * buffRange) + tileExtraRange;

        foreach (GameObject enemy in enemies)
        {
            float distanceToEnemy = Vector2.Distance(transform.position, enemy.transform.position);
            if (distanceToEnemy < shortestDistance && distanceToEnemy <= effectiveRange)
            {
                shortestDistance = distanceToEnemy;
                nearestEnemy = enemy;
            }
        }

        if (nearestEnemy != null) currentTarget = nearestEnemy.transform;
        else currentTarget = null;
    }

    private void RotateTowardsTarget()
    {
        if (currentTarget.position.x > transform.position.x)
            transform.localScale = new Vector3(1, 1, 1);
        else
            transform.localScale = new Vector3(-1, 1, 1);
    }

    public void Shoot()
    {
        if (currentTarget == null) return;

        GameObject arrow = Instantiate(arrowPrefab, firePoint.position, Quaternion.identity);
        Arrow arrowScript = arrow.GetComponent<Arrow>();
        if (arrowScript != null)
        {
            arrowScript.SetTileDamageMultiplier(tileDamageMult);
            arrowScript.SetTarget(currentTarget);
        }

        if (sumberSuara != null && suaraSwish != null)
        {
            if (Time.time >= waktuBolehBunyiTembak)
            {
                sumberSuara.pitch = Random.Range(0.85f, 1.15f);
                sumberSuara.PlayOneShot(suaraSwish, 0.3f);
                waktuBolehBunyiTembak = Time.time + 0.1f;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        float currentRange = targetingRange;
        if (Application.isPlaying && BuffManager.main != null)
        {
            currentRange = (targetingRange * BuffManager.main.archerAttackRangeMultiplier) + tileExtraRange;
        }

        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, currentRange);
    }
}