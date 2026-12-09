using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine;

public class BlinkSystemManager : MonoBehaviour
{
    [Header("스킬 설정")]
    [SerializeField] private float slowMotionScale = 0.05f;
    [SerializeField] private float maxAimDuration = 2.0f; // 2초 제한
    [SerializeField] private int blinkDamage = 999;       // 일섬 데미지

    [Header("연출 및 궤적 설정")]
    [SerializeField] private float dashInterval = 0.06f;  // 적 사이를 순간이동하는 간격
    [SerializeField] private float finishDelay = 0.25f;   // 마지막 적 도착 후 피가 터지기 전 딜레이
    [SerializeField] private LineRenderer slashTrailLine; // 붉은색 이동 궤적용 LineRenderer

    [Header("게이지 (4단계 연동 전 테스트용)")]
    [SerializeField] private int maxGauge = 4;
    [SerializeField] private int currentGauge = 4; // 테스트를 위해 초기값 4 부여

    // 외부(UI 등)에서 남은 시간과 게이지를 읽을 수 있도록 프로퍼티 제공
    public float RemainingTimeRatio => isAiming ? Mathf.Clamp01(aimTimer / maxAimDuration) : 0f;
    public int CurrentGauge => currentGauge;
    public int MaxGauge => maxGauge;
    public bool IsSkillActive => isAiming || isExecuting;

    private DragTargetSelector targetSelector;
    private PlayerMovement playerMovement;
    private PlayerAttack playerAttack;
    private Rigidbody2D rb;
    private Collider2D playerCol;

    private bool isAiming = false;
    private bool isExecuting = false;
    private float aimTimer = 0f;
    private float originalGravity;

    [Header("화면 연출 (흑백)")]
    [SerializeField] private Volume globalVolume;
    private ColorAdjustments colorAdjustments;

    private void Awake()
    {
        targetSelector = GetComponent<DragTargetSelector>();
        playerMovement = GetComponent<PlayerMovement>();
        playerAttack = GetComponent<PlayerAttack>();
        rb = GetComponent<Rigidbody2D>();
        playerCol = GetComponent<Collider2D>();
        originalGravity = rb.gravityScale;

        if (slashTrailLine != null) slashTrailLine.enabled = false;

        if (globalVolume != null && globalVolume.profile != null)
        {
            globalVolume.profile.TryGet(out colorAdjustments);
        }
    }

    // 흑백 전환 헬퍼 메서드
    private void SetGrayscale(bool active)
    {
        if (colorAdjustments == null) return;
        colorAdjustments.saturation.overrideState = true;
        colorAdjustments.saturation.value = active ? -100f : 0f;
    }

    private void Update()
    {
        if (isExecuting) return;

        // 1. 우클릭 누름: 게이지가 1칸 이상일 때 조준 시작
        if (Input.GetMouseButtonDown(1) && !isAiming && currentGauge > 0)
        {
            StartAiming();
        }

        // 2. 조준 중 상태 처리
        if (isAiming)
        {
            // 슬로우 모션 영향을 받지 않도록 unscaledDeltaTime 사용
            aimTimer -= Time.unscaledDeltaTime;

            // 시간 초과 시 강제 캔슬 + 게이지 초기화
            if (aimTimer <= 0f)
            {
                CancelAiming(resetGauge: true);
                return;
            }

            // 우클릭을 뗐을 때 실행 판정
            if (Input.GetMouseButtonUp(1))
            {
                if (targetSelector.SelectedTargets.Count > 0)
                {
                    StartCoroutine(ExecuteBlinkSlashRoutine());
                }
                else
                {
                    // 타겟이 없으면 단순 취소 (게이지 유지)
                    CancelAiming(resetGauge: false);
                }
            }
        }
    }

    private void StartAiming()
    {
        isAiming = true;
        aimTimer = maxAimDuration;
        SetGrayscale(true); // 슬로우 모션과 함께 흑백 ON

        // 일반 이동/공격 잠금
        playerMovement.CanMove = false;
        if (playerAttack != null) playerAttack.enabled = false;

        // 슬로우 모션 ON
        TimeManager.Instance.SetBaseTimeScale(slowMotionScale);

        // 현재 게이지 수만큼 타겟팅 허용
        targetSelector.StartSelection(currentGauge);
    }

    private void CancelAiming(bool resetGauge)
    {
        isAiming = false;
        targetSelector.StopSelection();
        SetGrayscale(false); // 캔슬 시 흑백 OFF
        TimeManager.Instance.SetBaseTimeScale(1f);

        playerMovement.CanMove = true;
        if (playerAttack != null) playerAttack.enabled = true;

        if (resetGauge)
        {
            currentGauge = 0;
            Debug.Log("시간 초과! 블링크 슬래시 캔슬 및 게이지 초기화");
        }
    }

    private IEnumerator ExecuteBlinkSlashRoutine()
    {
        isAiming = false;
        isExecuting = true;

        // 타겟 리스트 복사 및 노란색 가이드 선 끄기
        List<Enemy> targets = new List<Enemy>(targetSelector.SelectedTargets);
        targetSelector.StopSelection();

        // 타겟팅한 수만큼 게이지 차감
        currentGauge = Mathf.Max(0, currentGauge - targets.Count);

        // 시간 배율 정상 복구 (일섬은 제 속도로 빠르게!)
        TimeManager.Instance.SetBaseTimeScale(1f);

        // 일섬 돌진 시작과 동시에 컬러 복구
        SetGrayscale(false);

        // 순간이동 중 물리/중력/충돌 해제
        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = 0f;
        playerCol.enabled = false;

        // 붉은색 궤적 초기화
        List<Vector3> trailPositions = new List<Vector3> { transform.position };
        if (slashTrailLine != null)
        {
            slashTrailLine.enabled = true;
            slashTrailLine.positionCount = 1;
            slashTrailLine.SetPosition(0, transform.position);
        }

        // 1. 타겟들을 순회하며 순간이동 + 붉은색 궤적 연장
        foreach (Enemy target in targets)
        {
            if (target == null || target.IsDead) continue;

            // 적의 위치로 순간이동 (적 바로 뒤나 약간 옆으로 가고 싶다면 오프셋 추가 가능)
            Vector3 nextPos = target.transform.position;
            transform.position = nextPos;

            trailPositions.Add(nextPos);
            if (slashTrailLine != null)
            {
                slashTrailLine.positionCount = trailPositions.Count;
                slashTrailLine.SetPositions(trailPositions.ToArray());
            }

            // (6단계에서 여기에 '적 앞 잔상 스폰' 및 '순간이동 번개 사운드' 추가 예정)

            yield return new WaitForSeconds(dashInterval);
        }

        // 2. 마지막 적 도착 후 납도/일괄 처형 전 짧은 정적 (카타나 제로 감성)
        yield return new WaitForSeconds(finishDelay);

        // 3. 궤적이 빛나며 타겟팅된 모든 적 일괄 피격!
        for (int i = 0; i < targets.Count; i++)
        {
            Enemy target = targets[i];
            if (target != null && !target.IsDead)
            {
                // 진행 방향 계산 (이전 지점 -> 타겟 지점)
                Vector2 prevPos = i == 0 ? (Vector2)trailPositions[0] : (Vector2)trailPositions[i];
                Vector2 dir = ((Vector2)target.transform.position - prevPos).normalized;
                if (dir == Vector2.zero) dir = transform.right;

                target.TakeDamage(blinkDamage, target.transform.position, dir);
            }
        }

        // 붉은색 궤적 잠깐 유지 후 끄기
        yield return new WaitForSeconds(0.15f);
        if (slashTrailLine != null) slashTrailLine.enabled = false;

        // 물리/조작 복구
        rb.gravityScale = originalGravity;
        playerCol.enabled = true;
        playerMovement.CanMove = true;
        if (playerAttack != null) playerAttack.enabled = true;

        isExecuting = false;
    }
}