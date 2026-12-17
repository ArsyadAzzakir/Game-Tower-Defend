using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KnightAutoCombat : MonoBehaviour
{
    [Header("Status Serangan")]
    public int damagePerHit = 250;
    public float attackCooldown = 1.5f;
    public float attackRange = 1f;

    [Header("Pengaturan Combo")]
    public float delayBetweenHits = 0.3f;

    private float cooldownTimer = 0f;
    private Animator anim;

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

    void Start()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        float slowMult = TryGetComponent(out BossSlowEffect slow) ? slow.SpeedMultiplier : 1f;
cooldownTimer -= Time.deltaTime * slowMult;

        if (cooldownTimer <= 0f)
        {
            CariMusuhDanSerang();
        }
    }

void CariMusuhDanSerang()
    {
        float rangeMult = (BuffManager.main != null && BuffManager.main.knightAttackRangeMultiplier > 0f)
            ? BuffManager.main.knightAttackRangeMultiplier
            : 1f;
        float currentRange = (attackRange * rangeMult) + tileExtraRange;

        Collider2D[] semuaBendaDiSekitar = Physics2D.OverlapCircleAll(transform.position, currentRange);
        List<EnemyHealth> daftarMusuhAsli = new List<EnemyHealth>();

        foreach (Collider2D benda in semuaBendaDiSekitar)
        {
            EnemyHealth musuh = benda.GetComponentInParent<EnemyHealth>();
            if (musuh != null && !daftarMusuhAsli.Contains(musuh))
            {
                daftarMusuhAsli.Add(musuh);
            }
        }

        if (daftarMusuhAsli.Count > 0)
        {
            Transform targetEnemy = daftarMusuhAsli[0].transform;

            if (targetEnemy.position.x > transform.position.x)
                transform.localScale = new Vector3(1, 1, 1);
            else if (targetEnemy.position.x < transform.position.x)
                transform.localScale = new Vector3(-1, 1, 1);

            anim.ResetTrigger("Attack");
            anim.SetTrigger("Attack");

            StartCoroutine(LakukanTebasanArea(currentRange));

            float speedMult = (BuffManager.main != null && BuffManager.main.knightAttackSpeedMultiplier > 0f)
                ? BuffManager.main.knightAttackSpeedMultiplier
                : 1f;
            cooldownTimer = (attackCooldown / speedMult) * tileCooldownMult;
        }
    }

    IEnumerator LakukanTebasanArea(float radiusTebasan)
    {
        BerikanDamageKeSemua(radiusTebasan);
        yield return new WaitForSeconds(delayBetweenHits);
        BerikanDamageKeSemua(radiusTebasan);
    }

void BerikanDamageKeSemua(float radiusTebasan)
    {
        float damageMult = BuffManager.main != null ? BuffManager.main.knightDamageMultiplier : 1f;
        int currentDamage = Mathf.RoundToInt(damagePerHit * damageMult * tileDamageMult);

        Collider2D[] bendaKenaTebas = Physics2D.OverlapCircleAll(transform.position, radiusTebasan);
        HashSet<EnemyHealth> sudahKena = new HashSet<EnemyHealth>();

        foreach (Collider2D benda in bendaKenaTebas)
        {
            EnemyHealth musuh = benda.GetComponentInParent<EnemyHealth>();
            if (musuh != null && sudahKena.Add(musuh))
            {
                musuh.TakeDamage(currentDamage);
                AudioManager.main?.PlayKnightSword();
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        float rangeMult = Application.isPlaying && BuffManager.main != null ? BuffManager.main.knightAttackRangeMultiplier : 1f;
        Gizmos.DrawWireSphere(transform.position, (attackRange * rangeMult) + tileExtraRange);
    }
}