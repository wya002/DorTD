using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.InputSystem;

public class TowerPlacementManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap pathTilemap;
    [SerializeField] private Tilemap blockTilemap;

    [Header("Tower")]
    [SerializeField] private GameObject towerPrefab;
    [SerializeField] private Transform towerParent; // optional (e.g., "Towers")

    [Header("Preview")]
    [SerializeField] private float previewAlpha = 0.65f;
    [SerializeField] private Color validColor = new Color(0.3f, 1f, 0.3f, 1f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private bool showPreview = true;
    [SerializeField] private int previewSortingOrder = 50;

    [Header("Economy (optional)")]
    [SerializeField] private int startGold = 100;
    [SerializeField] private int towerCost = 50;

    [Header("Placement Rules")]
    [SerializeField] private int minSpacingCells = 2; // 타워 간 최소 간격(셀)
    [SerializeField] private bool includeDiagonals = true; // 대각 포함 간격 체크

    [Header("Cancel")]
    [SerializeField] private bool allowCancel = true;

    public int Gold { get; private set; }

    // 설치된 셀 기록(중복 설치 방지)
    private readonly HashSet<Vector3Int> occupiedCells = new HashSet<Vector3Int>();

    // Preview(고스트)
    private GameObject previewInstance;
    private SpriteRenderer[] previewRenderers;

    // UI Raycast 캐시 (Input System에서도 안정적으로 UI 위인지 판별)
    private PointerEventData pointerEventData;
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>(8);
    private bool missingRefsLogged;

    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        Gold = startGold;

        if (EventSystem.current != null)
            pointerEventData = new PointerEventData(EventSystem.current);

        if (showPreview)
            CreatePreview();
    }

    private void OnDisable()
    {
        DestroyPreview();
    }

    private void Update()
    {
        if ((mainCamera == null || grid == null) && !missingRefsLogged)
        {
            Debug.LogError("[TowerPlacement] Missing references. Assign Main Camera and Grid.");
            missingRefsLogged = true;
        }

        if (mainCamera == null || grid == null)
            return;

        // 0) 취소 입력(PC: 우클릭/ESC, 모바일: 2손가락 탭)
        if (allowCancel && IsCancelPressedThisFrame())
        {
            // "선택된 타워" 개념이 있다면 여기서 선택 해제까지 같이 처리하면 더 좋음
            // selectedTowerPrefab = null;

            HidePreview();
            return;
        }

        // 1) 현재 포인터(마우스/첫 터치) 위치 얻기
        bool hasPointer = TryGetPointerScreenPos(out Vector2 screenPos);
        bool isOverUI = hasPointer && IsPointerOverUI(screenPos);

        // 2) 프리뷰 업데이트
        if (showPreview && previewInstance != null)
        {
            if (hasPointer && !isOverUI)
                UpdatePreview(screenPos);
            else
                HidePreview();
        }

        // 3) 설치 입력
        if (!hasPointer) return;
        if (isOverUI) return;

        if (IsPrimaryClickDown())
            TryPlaceAtScreen(screenPos);
    }

    private void CreatePreview()
    {
        if (towerPrefab == null)
        {
            Debug.LogWarning("[TowerPlacement] towerPrefab is null. Preview disabled.");
            return;
        }

        previewInstance = Instantiate(towerPrefab);
        previewInstance.name = "TowerPreview_Ghost";

        // 고스트는 실제 충돌/공격 로직이 필요 없으니 콜라이더는 끔
        foreach (var c in previewInstance.GetComponentsInChildren<Collider2D>(true))
            c.enabled = false;
        foreach (var c in previewInstance.GetComponentsInChildren<Collider>(true))
            c.enabled = false;
        foreach (var b in previewInstance.GetComponentsInChildren<MonoBehaviour>(true))
            b.enabled = false;

        // 렌더러 모으기
        previewRenderers = previewInstance.GetComponentsInChildren<SpriteRenderer>(true);
        if (previewRenderers == null || previewRenderers.Length == 0)
        {
            Debug.LogWarning("[TowerPlacement] No SpriteRenderer found on towerPrefab. Preview won't be visible.");
        }
        else
        {
            // 타일맵 위로 확실히 올라오게
            for (int i = 0; i < previewRenderers.Length; i++)
            {
                if (previewRenderers[i] == null) continue;
                previewRenderers[i].sortingOrder = Mathf.Max(previewRenderers[i].sortingOrder, previewSortingOrder);
            }
        }

        previewInstance.SetActive(false);
    }

    private void DestroyPreview()
    {
        if (previewInstance != null)
        {
            Destroy(previewInstance);
            previewInstance = null;
            previewRenderers = null;
        }
    }

    private void HidePreview()
    {
        if (previewInstance != null && previewInstance.activeSelf)
            previewInstance.SetActive(false);
    }

    private void UpdatePreview(Vector2 screenPos)
    {
        if (previewInstance == null) return;

        Vector3 world = mainCamera.ScreenToWorldPoint(screenPos);
        world.z = 0f;

        Vector3Int cell = grid.WorldToCell(world);
        Vector3 center = grid.GetCellCenterWorld(cell);
        center.z = 0f;

        previewInstance.transform.position = center;
        if (!previewInstance.activeSelf) previewInstance.SetActive(true);

        bool canPlace = CanPlaceAtCell(cell);
        ApplyPreviewColor(canPlace ? validColor : invalidColor);
    }

    private void ApplyPreviewColor(Color baseColor)
    {
        if (previewRenderers == null) return;

        Color c = baseColor;
        c.a = previewAlpha;

        for (int i = 0; i < previewRenderers.Length; i++)
        {
            var r = previewRenderers[i];
            if (r == null) continue;
            r.color = c;
        }
    }

    private bool CanPlaceAtCell(Vector3Int cell)
    {
        // Path/Block 위면 설치 금지
        if (pathTilemap != null && pathTilemap.HasTile(cell)) return false;
        if (blockTilemap != null && blockTilemap.HasTile(cell)) return false;

        // 이미 설치된 셀이면 금지
        if (occupiedCells.Contains(cell)) return false;

        // ✅ 타워 간 최소 간격 유지
        foreach (var occ in occupiedCells)
        {
            int dx = Mathf.Abs(occ.x - cell.x);
            int dy = Mathf.Abs(occ.y - cell.y);

            if (includeDiagonals)
            {
                // 체비쇼프 거리(대각 포함): max(dx,dy) <= minSpacingCells
                if (Mathf.Max(dx, dy) <= minSpacingCells)
                    return false;
            }
            else
            {
                // 직교만(대각 제외): 같은 행/열에서만 거리 체크
                if ((dx == 0 && dy <= minSpacingCells) || (dy == 0 && dx <= minSpacingCells))
                    return false;
            }
        }

        // 골드 부족이면 금지
        if (Gold < towerCost) return false;

        return true;
    }

    private void TryPlaceAtScreen(Vector2 screenPos)
    {
        if (towerPrefab == null)
            return;

        Vector3 world = mainCamera.ScreenToWorldPoint(screenPos);
        world.z = 0f;

        Vector3Int cell = grid.WorldToCell(world);

        if (!CanPlaceAtCell(cell))
            return;

        Vector3 placePos = grid.GetCellCenterWorld(cell);
        placePos.z = 0f;

        Instantiate(towerPrefab, placePos, Quaternion.identity, towerParent);
        occupiedCells.Add(cell);
        Gold -= towerCost;
    }

    private bool TryGetPointerScreenPos(out Vector2 screenPos)
    {
        screenPos = default;

        // 마우스(PC)
        if (Mouse.current != null)
        {
            screenPos = Mouse.current.position.ReadValue();
            return true;
        }

        // 터치(모바일) - 현재 눌린 터치가 있을 때만
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        return false;
    }

    private bool IsPointerOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        if (pointerEventData == null) pointerEventData = new PointerEventData(EventSystem.current);

        raycastResults.Clear();
        pointerEventData.position = screenPos;
        EventSystem.current.RaycastAll(pointerEventData, raycastResults);
        return raycastResults.Count > 0;
    }

    private bool IsPrimaryClickDown()
    {
        // PC
        if (Mouse.current != null)
            return Mouse.current.leftButton.wasPressedThisFrame;

        // Mobile
        if (Touchscreen.current != null)
            return Touchscreen.current.primaryTouch.press.wasPressedThisFrame;

        return false;
    }

    private bool IsCancelPressedThisFrame()
    {
        // PC: 우클릭 또는 ESC
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            return true;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            return true;

        // Mobile: 2손가락 탭(이번 프레임에 두 개 이상 터치가 눌리기 시작)
        if (Touchscreen.current != null)
        {
            int beganCount = 0;
            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                if (touches[i].press.wasPressedThisFrame)
                    beganCount++;
                if (beganCount >= 2)
                    return true;
            }
        }

        return false;
    }
}
