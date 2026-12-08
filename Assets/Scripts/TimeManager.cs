using System.Collections;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    private float baseTimeScale = 1f; // 평상시 1f, 블링크 슬래시 중엔 0.05f 등으로 변경될 값
    private Coroutine hitStopCoroutine;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // 3단계에서 슬로우 모션을 켤 때 호출할 함수 (미리 자리 마련)
    public void SetBaseTimeScale(float scale)
    {
        baseTimeScale = scale;
        Time.timeScale = baseTimeScale;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
    }

    // 역경직 (히트스톱)
    public void HitStop(float duration)
    {
        if (hitStopCoroutine != null) StopCoroutine(hitStopCoroutine);
        hitStopCoroutine = StartCoroutine(HitStopRoutine(duration));
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(duration);

        // 무조건 1f가 아니라 현재 기본 시간 배율(baseTimeScale)로 복구
        Time.timeScale = baseTimeScale;
        hitStopCoroutine = null;
    }
}