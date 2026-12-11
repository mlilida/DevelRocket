using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TableItemPool : MonoBehaviour
{
    [Serializable]
    private class ItemLimit
    {
        public GameObject prefab;
        [Min(1)] public int maxActive = 10;
    }

    [SerializeField, Min(1)] private int defaultItemLimit = 10;
    [SerializeField] private List<ItemLimit> itemLimits = new List<ItemLimit>();

    private readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
    private readonly Dictionary<GameObject, ObjectPool<GameObject>> activeItems = new Dictionary<GameObject, ObjectPool<GameObject>>();
    private Transform inactiveItems;

    internal IEnumerable<GameObject> ActiveItems => activeItems.Keys;
    internal event Action<GameObject> Returning;

    internal GameObject Rent(GameObject prefab, Transform parent, Vector3 position, bool restoring)
    {
        if (!pools.TryGetValue(prefab, out ObjectPool<GameObject> pool))
        {
            pool = CreatePool(prefab);
            pools.Add(prefab, pool);
        }

        ItemLimit limit = itemLimits.Find(entry => entry != null && entry.prefab == prefab);
        if (!restoring && pool.CountActive >= Mathf.Max(1, limit?.maxActive ?? defaultItemLimit))
            return null;

        GameObject item = pool.Get();
        activeItems.Add(item, pool);
        item.transform.SetParent(parent, false);
        item.transform.SetPositionAndRotation(position, Quaternion.identity);
        item.SetActive(true);
        return item;
    }

    internal static bool TryReturn(GameObject item)
    {
        TableItemPool owner = item.GetComponent<IInspectableSource>() switch
        {
            Lottery lottery => lottery.Pool,
            Trophy trophy => trophy.Pool,
            _ => null
        };

        if (owner == null)
            return false;

        owner.Return(item);
        return true;
    }

    internal void Return(GameObject item)
    {
        if (item == null || !activeItems.TryGetValue(item, out ObjectPool<GameObject> pool))
            return;

        activeItems.Remove(item);
        Returning?.Invoke(item);
        pool.Release(item);
    }

    private ObjectPool<GameObject> CreatePool(GameObject prefab)
    {
        if (inactiveItems == null)
        {
            GameObject container = new GameObject("Inactive Table Items");
            container.SetActive(false);
            container.transform.SetParent(transform, false);
            inactiveItems = container.transform;
        }

        return new ObjectPool<GameObject>(
            createFunc: () =>
            {
                GameObject item = Instantiate(prefab, inactiveItems, false);
                item.SetActive(false);
                if (item.TryGetComponent(out Lottery lottery))
                    lottery.Pool = this;
                if (item.TryGetComponent(out Trophy trophy))
                    trophy.Pool = this;

                ButtonClickAudio.RegisterButtons(item);
                return item;
            },
            actionOnGet: item =>
            {
                RestoreVisuals(item.transform, prefab.transform);
                item.transform.localScale = prefab.transform.localScale;
            },
            actionOnRelease: ResetAndStore,
            actionOnDestroy: item =>
            {
                if (item != null)
                    Destroy(item);
            },
            // Older saves can exceed the purchase limit. Keep those copies for reuse.
            maxSize: int.MaxValue);
    }

    private void ResetAndStore(GameObject item)
    {
        InspectViewManager.Instance?.CloseInspectFor(item);
        foreach (ScratchBot bot in ScratchBot.ActiveBots)
            bot.ReleaseLotterySlot(item);

        item.SetActive(false);
        if (item.TryGetComponent(out Lottery lottery))
            lottery.ResetForPool();
        if (item.TryGetComponent(out Trophy trophy))
            trophy.ResetForPool();

        item.transform.SetParent(inactiveItems, false);
    }

    private static void RestoreVisuals(Transform instance, Transform prefab)
    {
        if (instance.TryGetComponent(out Image image) && prefab.TryGetComponent(out Image originalImage))
            image.color = originalImage.color;
        if (instance.TryGetComponent(out SpriteRenderer sprite) &&
            prefab.TryGetComponent(out SpriteRenderer originalSprite))
            sprite.color = originalSprite.color;

        for (int i = 0; i < prefab.childCount; i++)
        {
            Transform child = instance.GetChild(i);
            Transform originalChild = prefab.GetChild(i);
            child.gameObject.SetActive(originalChild.gameObject.activeSelf);
            RestoreVisuals(child, originalChild);
        }
    }

    private void OnDestroy()
    {
        foreach (ObjectPool<GameObject> pool in pools.Values)
            pool.Dispose();
    }
}
