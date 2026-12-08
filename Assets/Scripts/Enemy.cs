using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Enemy : MonoBehaviour, IDamageable
{
    [Header("기본 스탯")]
    [SerializeField] private int maxHp = 2;
    private int currentHp;

    [Header("피격 및 타격감 설정")]
    [SerializeField] private float knockbackForce = 12f;
    [SerializeField] private float upwardKnockback = 4f;
    [SerializeField] private float hitStopDuration = 0.06f;
    [SerializeField] private float stunDuration = 0.3f;

    [Header("벽 튕김 설정")]
    [SerializeField] private float bounceDamping = 0.7f; // 벽에 튕길 때 속도 유지율

    [Header("시각 피드백")]
    [SerializeField] private Color hitFlashColor = Color.white;
    [SerializeField] private float flashDuration = 0.1f;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Color originalColor;
    private Vector2 lastVelocity; // 충돌 직전 속도 저장용

    private bool isKnockedBack = false;
    public bool IsDead { get; private set; } = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        currentHp = maxHp;
        if (sr != null) originalColor = sr.color;
    }

    private void FixedUpdate()
    {
        // 충돌 시 반사 벡터 계산을 위해 직전 프레임 속도를 기록
        lastVelocity = rb.linearVelocity;
    }

    public void TakeDamage(int damage, Vector2 hitPoint, Vector2 hitDirection)
    {
        if (IsDead) return;

        currentHp -= damage;

        // 1. 역경직 발동
        if (TimeManager.Instance != null)
        {
            TimeManager.Instance.HitStop(hitStopDuration);
        }

        // 2. 피격 점멸
        StartCoroutine(FlashRoutine());

        // 3. 넉백 적용 (날아가는 방향 = 공격 방향 + 살짝 위쪽)
        Vector2 knockbackDir = new Vector2(hitDirection.normalized.x, 0f) * knockbackForce;
        knockbackDir.y = upwardKnockback;

        rb.linearVelocity = Vector2.zero;
        rb.AddForce(knockbackDir, ForceMode2D.Impulse);

        StopCoroutine(nameof(KnockbackStateRoutine));
        StartCoroutine(KnockbackStateRoutine());

        // 4. 사망 판정
        if (currentHp <= 0)
        {
            Die();
        }
    }

    private IEnumerator FlashRoutine()
    {
        if (sr == null) yield break;

        // 기본 스프라이트 머티리얼(Sprites-Default)에서는 Color를 바꾸면 단색 흰색이 아니라 곱연산됨.
        // 확실한 흰색 번쩍임은 6단계에서 Paint/Flash 셰이더를 쓰거나, 지금은 붉은색/어두운색 틴트로 대체 테스트 권장.
        sr.color = Color.red;
        yield return new WaitForSeconds(flashDuration);
        sr.color = originalColor;
    }

    private IEnumerator KnockbackStateRoutine()
    {
        isKnockedBack = true;
        yield return new WaitForSeconds(stunDuration);
        isKnockedBack = false;
    }

    // 벽 튕김 처리
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // 날아가는 중이거나 죽었을 때 벽(Ground 레이어 등)에 부딪히면 튕김
        if ((isKnockedBack || IsDead) && collision.contacts.Length > 0)
        {
            Vector2 normal = collision.contacts[0].normal;

            // 바닥이 아닌 옆벽(수직면)에 부딪혔을 때 강하게 튕기도록 필터링
            if (Mathf.Abs(normal.x) > 0.5f)
            {
                Vector2 reflectDir = Vector2.Reflect(lastVelocity, normal);
                rb.linearVelocity = reflectDir * bounceDamping;
            }
        }
    }

    private void Die()
    {
        IsDead = true;
        // 죽었을 때 바로 사라지지 않고, 넉백으로 날아가다 벽에 튕기고 바닥에 눕게 하기 위해 
        // 콜라이더 레이어를 바꾸거나 일정 시간 후 비활성화 처리
        gameObject.layer = LayerMask.NameToLayer("DeadEnemy"); // Player 공격이나 Enemy 탐색에서 제외
        // 테스트용: 2초 뒤 오브젝트 삭제 (추후 사망 애니메이션이나 시체 남기기 연출로 변경)
        Destroy(gameObject, 2f);
    }
}