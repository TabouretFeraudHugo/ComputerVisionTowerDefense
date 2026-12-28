using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class EnnemyPool : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;

    private ObjectPool<GameObject> pool;
    // Start is called before the first frame update
    void Awake()
    {
        pool = new ObjectPool<GameObject>(
            createFunc: CreateItem,
            actionOnGet: OnGet,
            actionOnRelease: OnRelease,
            actionOnDestroy: OnDestroyItem,
            collectionCheck: true,   // helps catch double-release mistakes
            defaultCapacity: 10,
            maxSize: 50100);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public GameObject GetEnemy()
    {
        return pool.Get();
    }

    public void ReleaseEnemy(GameObject enemy)
    {
        pool.Release(enemy);
    }

    private GameObject CreateItem()
    {
        if (enemyPrefab == null)
        {
            throw new System.InvalidOperationException("Assign an enemy prefab to the enemy pool.");
        }

        GameObject pooledObject = Instantiate(enemyPrefab, transform);
        pooledObject.SetActive(false);
        return pooledObject;
    }

    // Called when an item is taken from the pool.
    private void OnGet(GameObject pooledObject)
    {
        pooledObject.SetActive(true);
    }

    // Called when an item is returned to the pool.
    private void OnRelease(GameObject pooledObject)
    {
        pooledObject.SetActive(false);
    }

    // Called when the pool decides to destroy an item (e.g., above max size).
    private void OnDestroyItem(GameObject pooledObject)
    {
        Destroy(pooledObject);
    }
}
