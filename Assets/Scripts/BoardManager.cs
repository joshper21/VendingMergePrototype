using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardManager : MonoBehaviour
{
    [Header("Grid")]
    public int columns = 5;
    public int rows = 6;
    public float cellSize = 1.2f;
    public Vector2 origin = new Vector2(-2.4f, 3f);

    [Header("Prefabs")]
    public Slot slotPrefab;
    public MergeItem mergeItemPrefab;

    [Header("Animations")]
    public float dropHeightAboveTop = 2.5f;
    public float fallDuration = 0.18f;
    public float slideDuration = 0.12f;

    private readonly List<Slot> _slots = new();
    private readonly Dictionary<int, MergeItem> _itemsBySlot = new();

    void Start()
    {
        GenerateSlots();
    }

    void GenerateSlots()
    {
        foreach (var s in _slots)
        {
            if (s != null) Destroy(s.gameObject);
        }
        _slots.Clear();
        _itemsBySlot.Clear();

        int index = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                Vector2 pos = origin + new Vector2(c * cellSize, -r * cellSize);

                Slot slot = Instantiate(slotPrefab, pos, Quaternion.identity, transform);
                slot.name = $"Slot_{index}";
                slot.index = index;
                slot.occupied = false;

                _slots.Add(slot);
                index++;
            }
        }
    }

    // ---------- Helpers ----------
    public Slot GetSlot(int index)
    {
        if (index < 0 || index >= _slots.Count) return null;
        return _slots[index];
    }

    public bool IsSlotOccupied(int index)
    {
        Slot s = GetSlot(index);
        return s != null && s.occupied;
    }

    public int GetClosestSlotIndex(Vector2 worldPos)
    {
        int bestIndex = -1;
        float bestDist = float.MaxValue;

        for (int i = 0; i < _slots.Count; i++)
        {
            float d = Vector2.Distance(worldPos, _slots[i].transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                bestIndex = i;
            }
        }
        return bestIndex;
    }

    int IndexFromCR(int c, int r) => r * columns + c;

    void CRFromIndex(int index, out int c, out int r)
    {
        r = index / columns;
        c = index % columns;
    }

    int FindLowestEmptyInColumn(int column)
    {
        for (int r = rows - 1; r >= 0; r--)
        {
            int idx = IndexFromCR(column, r);
            if (!IsSlotOccupied(idx))
                return idx;
        }
        return -1;
    }

    bool ColumnHasSpace(int column) => FindLowestEmptyInColumn(column) != -1;

    // ---------- Spawning ----------
    public bool TrySpawnRandomItem()
    {
        List<int> columnsWithSpace = new();
        for (int c = 0; c < columns; c++)
        {
            if (ColumnHasSpace(c)) columnsWithSpace.Add(c);
        }

        if (columnsWithSpace.Count == 0)
        {
            Debug.Log("Board full!");
            return false;
        }

        int chosenCol = columnsWithSpace[Random.Range(0, columnsWithSpace.Count)];
        int targetSlot = FindLowestEmptyInColumn(chosenCol);

        SpawnItemAtSlotGravity(targetSlot, tier: 1, playPop: false);
        return true;
    }

    MergeItem SpawnItemAtSlotGravity(int slotIndex, int tier, bool playPop)
    {
        Slot target = GetSlot(slotIndex);
        if (target == null) return null;

        CRFromIndex(slotIndex, out int c, out int _);

        int topSlotIndex = IndexFromCR(c, 0);
        Vector3 topPos = GetSlot(topSlotIndex).transform.position;

        Vector3 startPos = topPos + Vector3.up * dropHeightAboveTop;
        Vector3 endPos = target.transform.position;

        MergeItem item = Instantiate(mergeItemPrefab, startPos, Quaternion.identity);
        item.tier = tier;
        item.ApplyTierVisual();

        PlaceItemInSlotNoAnim(item, slotIndex);

        StartCoroutine(AnimateMove(item.transform, startPos, endPos, fallDuration, playPop ? item : null));
        return item;
    }

    void PlaceItemInSlotNoAnim(MergeItem item, int slotIndex)
    {
        if (item.currentSlotIndex != -1)
        {
            Slot oldSlot = GetSlot(item.currentSlotIndex);
            if (oldSlot != null) oldSlot.occupied = false;
            _itemsBySlot.Remove(item.currentSlotIndex);
        }

        Slot s = GetSlot(slotIndex);
        if (s != null) s.occupied = true;

        _itemsBySlot[slotIndex] = item;
        item.currentSlotIndex = slotIndex;

        item.transform.position = GetSlot(slotIndex).transform.position;
    }

    IEnumerator AnimateMove(Transform t, Vector3 start, Vector3 end, float duration, MergeItem popItemAfter)
    {
        if (t == null) yield break;

        float elapsed = 0f;
        duration = Mathf.Max(0.01f, duration);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / duration);
            float eased = u * u * (3f - 2f * u);
            if (t != null) t.position = Vector3.Lerp(start, end, eased);
            yield return null;
        }

        if (t != null) t.position = end;

        if (popItemAfter != null)
            popItemAfter.PlayPop();
    }

    // ---------- Moving ----------
    public bool TryMoveItemToSlotWithGravity(MergeItem item, int targetSlotIndex)
    {
        if (item == null) return false;

        CRFromIndex(targetSlotIndex, out int col, out int _);

        int oldIndex = item.currentSlotIndex;

        // Temporarily clear old
        Slot oldSlot = GetSlot(oldIndex);
        if (oldSlot != null) oldSlot.occupied = false;
        _itemsBySlot.Remove(oldIndex);

        int lowestEmpty = FindLowestEmptyInColumn(col);

        // Restore if cannot place
        if (lowestEmpty == -1)
        {
            if (oldSlot != null) oldSlot.occupied = true;
            _itemsBySlot[oldIndex] = item;
            return false;
        }

        Vector3 startPos = item.transform.position;
        Vector3 endPos = GetSlot(lowestEmpty).transform.position;

        PlaceItemInSlotNoAnim(item, lowestEmpty);
        StartCoroutine(AnimateMove(item.transform, startPos, endPos, fallDuration, null));

        ApplyGravityAnimated();
        return true;
    }

    // ---------- Remove ----------
    public void RemoveItemFromSlot(int slotIndex)
    {
        if (_itemsBySlot.TryGetValue(slotIndex, out var item))
        {
            if (item != null) Destroy(item.gameObject);
            _itemsBySlot.Remove(slotIndex);
        }

        Slot s = GetSlot(slotIndex);
        if (s != null) s.occupied = false;
    }

    // ---------- Merge (with coins + juice) ----------
   public bool TryMerge(MergeItem draggedItem, int targetSlotIndex)
{
    if (draggedItem == null) return false;

    if (!_itemsBySlot.TryGetValue(targetSlotIndex, out var targetItem) || targetItem == null)
        return false;

    if (targetItem == draggedItem) return false;
    if (targetItem.tier != draggedItem.tier) return false;

    int newTier = targetItem.tier + 1;
    int draggedSlotIndex = draggedItem.currentSlotIndex;

    // Column of the target
    CRFromIndex(targetSlotIndex, out int col, out int _);

    // World position where the merge happened (for VFX)
    Vector3 mergePos = GetSlot(targetSlotIndex).transform.position;

    RemoveItemFromSlot(draggedSlotIndex);
    RemoveItemFromSlot(targetSlotIndex);

    int spawnSlot = FindLowestEmptyInColumn(col);
    if (spawnSlot == -1) return false;

    // Spawn merged item (with pop when it lands)
    SpawnItemAtSlotGravity(spawnSlot, newTier, playPop: true);

    // Coins: tier * 5
    int coinsEarned = newTier * 5;

    GameManager gm = FindFirstObjectByType<GameManager>();
    if (gm != null)
    {
        gm.AddCoins(coinsEarned);
        gm.OnMergeFX(mergePos); // SFX + VFX + Shake
    }

    ApplyGravityAnimated();
    return true;
}

    // ---------- Gravity settle ----------
    public void ApplyGravityAnimated()
    {
        for (int c = 0; c < columns; c++)
        {
            List<MergeItem> items = new();
            for (int r = rows - 1; r >= 0; r--)
            {
                int idx = IndexFromCR(c, r);
                if (_itemsBySlot.TryGetValue(idx, out var it) && it != null)
                    items.Add(it);
            }

            for (int r = 0; r < rows; r++)
            {
                int idx = IndexFromCR(c, r);
                _itemsBySlot.Remove(idx);
                Slot s = GetSlot(idx);
                if (s != null) s.occupied = false;
            }

            int writeRow = rows - 1;
            foreach (var it in items)
            {
                int newIdx = IndexFromCR(c, writeRow);
                Vector3 startPos = it.transform.position;
                Vector3 endPos = GetSlot(newIdx).transform.position;

                PlaceItemInSlotNoAnim(it, newIdx);
                StartCoroutine(AnimateMove(it.transform, startPos, endPos, slideDuration, null));

                writeRow--;
            }
        }
    }
}
