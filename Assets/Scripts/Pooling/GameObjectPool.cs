using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace LaunchYourCar.Pooling
{
    public sealed class GameObjectPool
    {
        private readonly GameObject _prefab;
        private readonly Transform _poolRoot;
        private readonly ObjectPool<GameObject> _pool;

        public GameObjectPool(GameObject prefab, Transform poolRoot, int defaultCapacity = 8, int maxSize = 64)
        {
            _prefab = prefab;
            _poolRoot = poolRoot;

            _pool = new ObjectPool<GameObject>(
                createFunc: CreateInstance,
                actionOnGet: OnGetInstance,
                actionOnRelease: OnReleaseInstance,
                actionOnDestroy: OnDestroyInstance,
#if UNITY_EDITOR
                collectionCheck: true,
#else
                collectionCheck: false,
#endif
                defaultCapacity: defaultCapacity,
                maxSize: maxSize);
        }

        public void Prewarm(int count)
        {
            if (count <= 0) return;

            var temp = new List<GameObject>(count);
            for (int i = 0; i < count; i++)
            {
                temp.Add(_pool.Get());
            }

            for (int i = 0; i < temp.Count; i++)
            {
                _pool.Release(temp[i]);
            }
        }

        public GameObject Get(Vector3 position, Quaternion rotation, Transform parent = null)
        {
            GameObject instance = _pool.Get();
            Transform t = instance.transform;
            t.SetParent(parent != null ? parent : _poolRoot, false);
            t.SetPositionAndRotation(position, rotation);
            return instance;
        }

        public void Release(GameObject instance)
        {
            if (instance == null) return;
            _pool.Release(instance);
        }

        private GameObject CreateInstance()
        {
            GameObject go = Object.Instantiate(_prefab, _poolRoot);
            go.SetActive(false);
            return go;
        }

        private static void OnGetInstance(GameObject go)
        {
            go.SetActive(true);
        }

        private void OnReleaseInstance(GameObject go)
        {
            go.SetActive(false);
            if (_poolRoot != null)
            {
                go.transform.SetParent(_poolRoot, false);
            }
        }

        private static void OnDestroyInstance(GameObject go)
        {
            if (go != null)
            {
                Object.Destroy(go);
            }
        }
    }
}
