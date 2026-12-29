#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;

namespace StrikeZero.Presentation
{
    /// <summary>Zero-GC pooled VFX spawner for thrusters, beam streaks, parry flares, and 4-stage nuclear explosions.</summary>
    public sealed class VFXPoolManager : MonoBehaviour
    {
        [System.Serializable]
        public sealed class PoolEntry { public string key; public GameObject prefab; public int initialSize = 8; }

        [SerializeField] private PoolEntry[] entries;
        private readonly Dictionary<string, Queue<GameObject>> _pools = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();

        private void Awake()
        {
            if (entries == null) return;
            foreach (var e in entries)
            {
                if (e == null || string.IsNullOrEmpty(e.key) || e.prefab == null) continue;
                var q = new Queue<GameObject>(e.initialSize);
                _prefabs[e.key] = e.prefab;
                for (int i = 0; i < e.initialSize; i++)
                {
                    var go = Instantiate(e.prefab, transform);
                    go.SetActive(false);
                    q.Enqueue(go);
                }
                _pools[e.key] = q;
            }
        }

        public GameObject Spawn(string key, Vector3 position, Quaternion rotation, float lifeSec = 1.0f)
        {
            if (!_pools.TryGetValue(key, out var q)) return null;
            var go = q.Count > 0 ? q.Dequeue() : Instantiate(_prefabs[key], transform);
            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            if (lifeSec > 0f) StartCoroutine(RecycleAfter(key, go, lifeSec));
            return go;
        }

        private System.Collections.IEnumerator RecycleAfter(string key, GameObject go, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (go != null)
            {
                go.SetActive(false);
                _pools[key].Enqueue(go);
            }
        }
    }
}
#endif
