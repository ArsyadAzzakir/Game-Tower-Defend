using UnityEngine;

public class LancerTurret : MonoBehaviour
{
    public float attackRange = 1f;
    public int baseDamage = 300;
    public float baseAttackCooldown = 1.5f;
    private float attackTimer;

    public LayerMask enemyMask;
    private Animator anim;
    private SpriteRenderer sr;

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
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (attackTimer > 0)
        {
            float slowMult = TryGetComponent(out BossSlowEffect slow) ? slow.SpeedMultiplier : 1f;
attackTimer -= Time.deltaTime * slowMult;
            return;
        }

        CheckAndAttack();
    }

    void CheckAndAttack()
    {
        Vector2[] directions = { Vector2.up, Vector2.down, Vector2.right, Vector2.left };
        float effectiveRange = attackRange + tileExtraRange;

        foreach (Vector2 dir in directions)
        {
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dir, effectiveRange, enemyMask);

            if (hit.collider != null)
            {
                ExecuteAttack(hit.collider.gameObject, dir);

                float speedMult = BuffManager.main != null ? BuffManager.main.lancerAttackSpeedMultiplier : 1f;
                attackTimer = (baseAttackCooldown / speedMult) * tileCooldownMult;

                break;
            }
        }
    }

    void ExecuteAttack(GameObject enemy, Vector2 direction)
    {
        if (direction == Vector2.up)
        {
            anim.SetTrigger("AttackUp");
        }
        else if (direction == Vector2.down)
        {
            anim.SetTrigger("AttackDown");
        }
        else if (direction == Vector2.right)
        {
            sr.flipX = false;
            anim.SetTrigger("AttackSide");
        }
        else if (direction == Vector2.left)
        {
            sr.flipX = true;
            anim.SetTrigger("AttackSide");
        }

        EnemyHealth eh = enemy.GetComponent<EnemyHealth>();
        if (eh != null)
        {
            float damageMult = BuffManager.main != null ? BuffManager.main.lancerDamageMultiplier : 1f;
            int currentDamage = Mathf.RoundToInt(baseDamage * damageMult * tileDamageMult);

            eh.TakeDamage(currentDamage);
            AudioManager.main?.PlayLancerSpear();

            float bleedDuration = BuffManager.main != null ? BuffManager.main.lancerBleedDuration : 0f;
            if (bleedDuration > 0f)
            {
                int bleedDamage = Mathf.Max(1, Mathf.RoundToInt(currentDamage * 0.1f));
                eh.ApplyBleed(bleedDuration, bleedDamage);
            }
        }
    }
}