using System.Collections.Generic;
using UnityEngine;

// [RequireComponent(typeof(LineRenderer))] <-- 제거!
public class DragTargetSelector : MonoBehaviour
{
    [Header("탐지 설정")]
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private float castRadius = 0.4f;

    [Header("궤적 연결")]
    [SerializeField] private LineRenderer previewLine; // 자식 오브젝트 AimLine 할당용

    private Camera mainCam;
    private Vector2 prevMouseWorldPos;
    private bool isSelecting = false;
    private int maxTargets = 0;

    public List<Enemy> SelectedTargets { get; private set; } = new List<Enemy>();

    private void Awake()
    {
        if (previewLine != null) previewLine.enabled = false;
        mainCam = Camera.main;
    }

    public void StartSelection(int maxTargetCount)
    {
        SelectedTargets.Clear();
        maxTargets = maxTargetCount;
        isSelecting = true;

        prevMouseWorldPos = GetMouseWorldPos();
        if (previewLine != null) previewLine.enabled = true;
        UpdatePreviewLine();
    }

    public void StopSelection()
    {
        isSelecting = false;
        if (previewLine != null) previewLine.enabled = false;
    }

    private void Update()
    {
        if (!isSelecting) return;

        Vector2 currentMouseWorldPos = GetMouseWorldPos();

        if (SelectedTargets.Count < maxTargets)
        {
            DetectEnemiesAlongPath(prevMouseWorldPos, currentMouseWorldPos);
        }

        prevMouseWorldPos = currentMouseWorldPos;
        UpdatePreviewLine();
    }

    private void DetectEnemiesAlongPath(Vector2 start, Vector2 end)
    {
        Vector2 dir = end - start;
        float dist = dir.magnitude;

        if (dist > 0.001f)
        {
            RaycastHit2D[] hits = Physics2D.CircleCastAll(start, castRadius, dir.normalized, dist, enemyLayer);
            foreach (var hit in hits)
            {
                if (SelectedTargets.Count >= maxTargets) break;
                TryAddEnemy(hit.collider);
            }
        }
        else
        {
            Collider2D[] cols = Physics2D.OverlapCircleAll(end, castRadius, enemyLayer);
            foreach (var col in cols)
            {
                if (SelectedTargets.Count >= maxTargets) break;
                TryAddEnemy(col);
            }
        }
    }

    private void TryAddEnemy(Collider2D col)
    {
        if (col == null) return;
        Enemy enemy = col.GetComponent<Enemy>();
        if (enemy != null && !enemy.IsDead && !SelectedTargets.Contains(enemy))
        {
            SelectedTargets.Add(enemy);
        }
    }

    private void UpdatePreviewLine()
    {
        if (previewLine == null) return;

        int count = SelectedTargets.Count + 1;
        previewLine.positionCount = count;
        previewLine.SetPosition(0, transform.position);

        for (int i = 0; i < SelectedTargets.Count; i++)
        {
            if (SelectedTargets[i] != null)
            {
                previewLine.SetPosition(i + 1, SelectedTargets[i].transform.position);
            }
        }
    }

    private Vector2 GetMouseWorldPos()
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = -mainCam.transform.position.z;
        Vector3 worldPos = mainCam.ScreenToWorldPoint(mousePos);
        return new Vector2(worldPos.x, worldPos.y);
    }
}