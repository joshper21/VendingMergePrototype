using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class MergeItem : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public int tier = 1;
    public int currentSlotIndex = -1;

    [Header("Merge Detection")]
    public float mergeDetectRadius = 0.35f;

    [Header("Juice")]
    public float popScaleMultiplier = 1.22f; // multiplies your REAL base scale
    public float popUpTime = 0.06f;
    public float popDownTime = 0.10f;

    private BoardManager _board;
    private Camera _cam;

    private Vector3 _startPos;
    private Vector3 _dragOffset;

    private Coroutine _popRoutine;
    private Vector3 _baseScale; // IMPORTANT: remember prefab scale

    void Awake()
    {
        _board = FindFirstObjectByType<BoardManager>();
        _cam = Camera.main;

        if (_board == null) Debug.LogError("MergeItem: BoardManager not found in scene.");
        if (_cam == null) Debug.LogError("MergeItem: Main Camera not found (tag it MainCamera).");

        _baseScale = transform.localScale; // capture original scale (e.g., 0.8)
    }

    void Start()
    {
        ApplyTierVisual();
        // Re-capture in Start too (in case something sets scale in editor/prefab)
        _baseScale = transform.localScale;
    }

    public void ApplyTierVisual()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;

        sr.color = tier switch
        {
            1 => new Color(0.75f, 0.75f, 0.75f),
            2 => new Color(0.35f, 0.85f, 0.45f),
            3 => new Color(0.35f, 0.55f, 0.95f),
            4 => new Color(0.75f, 0.35f, 0.95f),
            5 => new Color(0.95f, 0.65f, 0.25f),
            _ => new Color(1f, 0.9f, 0.2f)
        };
    }

    // Called after a merge spawns this item
    public void PlayPop()
    {
        // Always pop relative to the real base scale
        _baseScale = transform.localScale;

        if (_popRoutine != null) StopCoroutine(_popRoutine);
        _popRoutine = StartCoroutine(PopRoutine());
    }

    private IEnumerator PopRoutine()
    {
        Vector3 baseScale = _baseScale;
        Vector3 upScale = baseScale * popScaleMultiplier;

        // Pop up
        float t = 0f;
        float upDur = Mathf.Max(0.01f, popUpTime);
        while (t < upDur)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / upDur);
            float eased = 1f - Mathf.Pow(1f - u, 3f); // ease out
            transform.localScale = Vector3.Lerp(baseScale, upScale, eased);
            yield return null;
        }

        // Pop down
        t = 0f;
        float downDur = Mathf.Max(0.01f, popDownTime);
        while (t < downDur)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / downDur);
            float eased = u * u; // ease in
            transform.localScale = Vector3.Lerp(upScale, baseScale, eased);
            yield return null;
        }

        // HARD reset to base scale so it never stays “slightly bigger”
        transform.localScale = baseScale;
        _popRoutine = null;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_cam == null) return;

        _startPos = transform.position;

        Vector3 mouseWorld = _cam.ScreenToWorldPoint(eventData.position);
        mouseWorld.z = 0f;

        _dragOffset = transform.position - mouseWorld;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_cam == null) return;

        Vector3 mouseWorld = _cam.ScreenToWorldPoint(eventData.position);
        mouseWorld.z = 0f;

        transform.position = mouseWorld + _dragOffset;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_board == null || _cam == null)
        {
            transform.position = _startPos;
            return;
        }

        Vector3 mouseWorld3 = _cam.ScreenToWorldPoint(eventData.position);
        Vector2 mouseWorld = new Vector2(mouseWorld3.x, mouseWorld3.y);

        // MERGE detection
        MergeItem bestOther = FindBestOtherMergeItem(mouseWorld);
        if (bestOther != null)
        {
            bool merged = _board.TryMerge(this, bestOther.currentSlotIndex);
            if (merged) return;

            transform.position = _startPos;
            return;
        }

        // MOVE by gravity
        int closestSlot = _board.GetClosestSlotIndex(transform.position);
        Slot s = _board.GetSlot(closestSlot);
        if (s == null)
        {
            transform.position = _startPos;
            return;
        }

        float dist = Vector2.Distance(transform.position, s.transform.position);
        if (dist > 0.9f)
        {
            transform.position = _startPos;
            return;
        }

        bool moved = _board.TryMoveItemToSlotWithGravity(this, closestSlot);
        if (!moved)
            transform.position = _startPos;
    }

    private MergeItem FindBestOtherMergeItem(Vector2 center)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, mergeDetectRadius);
        if (hits == null || hits.Length == 0) return null;

        float bestDist = float.MaxValue;
        MergeItem best = null;

        foreach (var h in hits)
        {
            if (h == null) continue;

            MergeItem m = h.GetComponent<MergeItem>();
            if (m == null) continue;
            if (m == this) continue;

            float d = Vector2.Distance(center, m.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = m;
            }
        }

        return best;
    }
}
