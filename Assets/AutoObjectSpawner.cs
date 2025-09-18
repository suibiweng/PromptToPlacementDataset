using UnityEngine;
using System.Collections.Generic;

public class AutoObjectSpawner : MonoBehaviour
{
    [Header("What to spawn")]
    public Transform[] prefabs;
    [Tooltip("How many objects to spawn")] public int count = 5;
    [Tooltip("Attach PlaceableTag to each spawned object with this default class (overridden by prefab name if not empty)")]
    public string defaultSubjectClass = "Generic";

    [Header("Placement area")]
    [Tooltip("Optional: anchor surface; if set, sampling stays within its bounds and Y is set to its top + yOffset.")]
    public Collider anchorCollider;
    [Tooltip("Optional: local frame for area; if null, uses this.transform")] public Transform frame;
    [Tooltip("Used only if no anchorCollider. Local-space area center.")] public Vector3 centerLocal = Vector3.zero;
    [Tooltip("Used only if no anchorCollider. Local-space half extents on XZ.")] public Vector3 halfExtents = new Vector3(1.5f, 0, 1.0f);
    [Tooltip("Height offset above the anchor top (if anchorCollider set) or above frame position (if not).")] public float yOffset = 0.0f;

    [Header("Placement constraints")]
    [Tooltip("Minimum separation between object centers in meters")] public float minSeparation = 0.25f;
    [Tooltip("Max attempts per object before giving up")] public int maxTriesPerObject = 100;

    [Header("Randomization")]
    public bool randomYaw = true;
    public Vector2 uniformScaleRange = new Vector2(1f, 1f);
    [Tooltip("Random seed; set < 0 to use Time.frameCount-based seed")] public int seed = 1337;

    readonly List<Transform> spawned = new List<Transform>();

    public void ClearChildren()
    {
        spawned.Clear();
        var toDestroy = new List<Transform>();
        foreach (Transform c in transform) toDestroy.Add(c);
#if UNITY_EDITOR
        foreach (var t in toDestroy) { if (Application.isEditor) GameObject.DestroyImmediate(t.gameObject); else GameObject.Destroy(t.gameObject); }
#else
        foreach (var t in toDestroy) GameObject.Destroy(t.gameObject);
#endif
    }

    [ContextMenu("Respawn (Clear & Spawn)")]
    public void Respawn()
    {
        ClearChildren();
        Spawn();
    }

    [ContextMenu("Spawn")]
    public void Spawn()
    {
        SpawnN(count);
    }

    public void SpawnN(int n)
    {
        if (prefabs == null || prefabs.Length == 0)
        {
            Debug.LogError("AutoObjectSpawner: No prefabs assigned.");
            return;
        }

        if (seed >= 0) Random.InitState(seed);

        var usedPositions = new List<Vector3>();
        var parent = transform;
        var frameT = frame ? frame : transform;

        float anchorTopYWorld = 0f;
        Vector3 areaCenterLocal = centerLocal;
        Vector3 areaHalfExtents = halfExtents;

        if (anchorCollider)
        {
            var b = anchorCollider.bounds;
            if (frameT)
            {
                var centerLocalAnchor = frameT.InverseTransformPoint(b.center);
                var extentsLocal = Quaternion.Inverse(frameT.rotation) * b.extents;
                areaCenterLocal = new Vector3(centerLocalAnchor.x, 0, centerLocalAnchor.z);
                areaHalfExtents = new Vector3(Mathf.Abs(extentsLocal.x), 0, Mathf.Abs(extentsLocal.z));
            }
            anchorTopYWorld = b.center.y + b.extents.y;
        }

        int spawnedCount = 0;
        int safety = 100000;

        while (spawnedCount < n && safety-- > 0)
        {
            var prefab = prefabs[Random.Range(0, prefabs.Length)];

            Vector3 local;
            if (anchorCollider)
            {
                local = new Vector3(
                    Random.Range(areaCenterLocal.x - areaHalfExtents.x, areaCenterLocal.x + areaHalfExtents.x),
                    0,
                    Random.Range(areaCenterLocal.z - areaHalfExtents.z, areaCenterLocal.z + areaHalfExtents.z)
                );
            }
            else
            {
                local = new Vector3(
                    Random.Range(centerLocal.x - halfExtents.x, centerLocal.x + halfExtents.x),
                    0,
                    Random.Range(centerLocal.z - halfExtents.z, centerLocal.z + halfExtents.z)
                );
            }

            var world = frameT.TransformPoint(local);
            if (anchorCollider) world.y = anchorTopYWorld + yOffset;
            else world.y = frameT.position.y + yOffset;

            bool ok = true;
            foreach (var p in usedPositions)
            {
                if (Vector3.Distance(p, world) < minSeparation) { ok = false; break; }
            }
            if (!ok) continue;

            var rot = randomYaw ? Quaternion.Euler(0, Random.Range(0f, 360f), 0) : Quaternion.identity;
            var t = Instantiate(prefab, world, rot, parent);
            if (uniformScaleRange.x != 1f || uniformScaleRange.y != 1f)
            {
                float s = Random.Range(uniformScaleRange.x, uniformScaleRange.y);
                t.localScale = Vector3.one * s;
            }

            var tag = t.GetComponent<PlaceableTag>();
            if (!tag) tag = t.gameObject.AddComponent<PlaceableTag>();
            tag.subjectClass = !string.IsNullOrEmpty(defaultSubjectClass) ? defaultSubjectClass : "Generic";

            t.name = $"{prefab.name}_{spawnedCount+1:D2}";

            spawned.Add(t);
            usedPositions.Add(world);
            spawnedCount++;
        }

        if (spawnedCount < n)
            Debug.LogWarning($"AutoObjectSpawner: spawned {spawnedCount}/{n} (minSeparation or area too small).");
        else
            Debug.Log($"AutoObjectSpawner: spawned {spawnedCount} objects.");
    }

    public IReadOnlyList<Transform> GetSpawned() => spawned;
}
