using UnityEngine;
using System.Collections.Generic;

public class RandomFiveSpawner : MonoBehaviour
{
    public Transform prefab;
    public Vector3 center = Vector3.zero;
    public Vector3 halfExtents = new Vector3(1.5f, 0f, 1.0f); // horizontal area in local space
    public int count = 5;

    [ContextMenu("Spawn & Label 5 Objects")]
    public void SpawnAndLabel()
    {
        var toDestroy = new List<Transform>();
        foreach (Transform c in transform) toDestroy.Add(c);
        foreach (var t in toDestroy) { if (Application.isEditor) GameObject.DestroyImmediate(t.gameObject); else GameObject.Destroy(t.gameObject); }

        for (int i = 0; i < count; i++)
        {
            var p = new Vector3(
                Random.Range(-halfExtents.x, halfExtents.x),
                center.y,
                Random.Range(-halfExtents.z, halfExtents.z)
            ) + center;

            var worldP = transform.TransformPoint(p);
            var t = Instantiate(prefab, worldP, Quaternion.Euler(0, Random.Range(0, 360), 0), transform);
            t.name = $"Obj{i+1}";
            var tag = t.gameObject.GetComponent<PlaceableTag>();
            if (!tag) tag = t.gameObject.AddComponent<PlaceableTag>();
            tag.subjectClass = "Generic";
        }

        Debug.Log($"Spawned {count} objects under {name}.");
    }
}
