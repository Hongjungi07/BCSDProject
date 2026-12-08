using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float patrolDistance = 3f;

    private Enemy enemy;
    private Rigidbody2D rb;
    private Vector2 startPos;
    private int direction = 1;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        rb = GetComponent<Rigidbody2D>();
        startPos = transform.position;
    }

    private void FixedUpdate()
    {
        // 죽었거나 피격 넉백 중이면 AI 이동 정지 (넉백 물리력이 덮어씌워지는 것 방지)
        if (enemy.IsDead) return;

        // 왕복 순찰
        float offset = transform.position.x - startPos.x;
        if (offset > patrolDistance) direction = -1;
        else if (offset < -patrolDistance) direction = 1;

        // 현재 속도가 너무 크면(넉백 중) 이동 개입 안 함
        if (Mathf.Abs(rb.linearVelocity.x) <= moveSpeed + 0.5f)
        {
            rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
            transform.localScale = new Vector3(direction, 1, 1);
        }
    }
}