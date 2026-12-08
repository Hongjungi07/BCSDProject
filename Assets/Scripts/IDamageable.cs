using UnityEngine;

public interface IDamageable
{
    // 피격 위치와 방향을 넘겨 역경직, 넉백, 이펙트 처리에 활용
    void TakeDamage(int damage, Vector2 hitPoint, Vector2 hitDirection);
}