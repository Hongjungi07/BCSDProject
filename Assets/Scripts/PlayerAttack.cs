using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("공격 설정")]
    [SerializeField] private Transform attackPoint;
    [SerializeField] private float attackRange = 0.8f;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float attackCooldown = 0.35f;

    [Header("타격 피드백")]
    [SerializeField] private float attackStopDuration = 0.05f; // 공격자 순간 멈춤(히트스톱) 준비용

    private float nextAttackTime = 0f;
    private PlayerMovement movement;
    private Animator anim;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        anim = GetComponent<Animator>();
    }

    private void Update()
    {
        if (Time.time >= nextAttackTime)
        {
            if (Input.GetMouseButtonDown(0)) // 좌클릭 공격
            {
                Attack();
                nextAttackTime = Time.time + attackCooldown;
            }
        }
    }

    private void Attack()
    {
        // 애니메이션 트리거
        if (anim != null) anim.SetTrigger("Attack");

        // 공격 판정
        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(attackPoint.position, attackRange, enemyLayer);

        Vector2 attackDirection = transform.right; // Flip 방식이 Y축 180도 회전이므로 transform.right 사용 가능

        foreach (Collider2D enemy in hitEnemies)
        {
            IDamageable damageable = enemy.GetComponent<IDamageable>();
            if (damageable != null)
            {
                Vector2 hitPoint = enemy.ClosestPoint(attackPoint.position);
                damageable.TakeDamage(attackDamage, hitPoint, attackDirection);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRange);
    }
}