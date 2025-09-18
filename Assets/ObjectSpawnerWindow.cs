#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class ObjectSpawnerWindow : EditorWindow
{
    Transform parent;
    Transform[] prefabs = new Transform[1];
    int count = 5;

    Collider anchorCollider;
    Transform frame;
    Vector3 centerLocal = Vector3.zero;
    Vector3 halfExtents = new Vector3(1.5f, 0, 1.0f);
    float yOffset = 0f;

    float minSeparation = 0.25f;
    int maxTriesPerObject = 100;

    bool randomYaw = true;
    Vector2 uniformScaleRange = new Vector2(1f, 1f);
    int seed = 1337;
    string defaultSubjectClass = "Generic";

    [MenuItem("Tools/Object Spawner")]
    public static void ShowWindow() => GetWindow<ObjectSpawnerWindow>("Object Spawner");

    void OnGUI()
    {
        EditorGUILayout.LabelField("Parent / Prefabs", EditorStyles.boldLabel);
        parent = (Transform)EditorGUILayout.ObjectField("Parent (container)", parent, typeof(Transform), true);

        int newSize = Mathf.Max(1, EditorGUILayout.IntField("Prefab slots", Mathf.Max(1, prefabs.Length)));
        if (newSize != prefabs.Length)
        {
            System.Array.Resize(ref prefabs, newSize);
        }
        for (int i = 0; i < prefabs.Length; i++)
        {
            prefabs[i] = (Transform)EditorGUILayout.ObjectField($"Prefab {i+1}", prefabs[i], typeof(Transform), false);
        }

        count = EditorGUILayout.IntField("Count", count);
        defaultSubjectClass = EditorGUILayout.TextField("Default subject class", defaultSubjectClass);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Area / Anchor", EditorStyles.boldLabel);
        anchorCollider = (Collider)EditorGUILayout.ObjectField("Anchor Collider (optional)", anchorCollider, typeof(Collider), true);
        frame = (Transform)EditorGUILayout.ObjectField("Frame (optional)", frame, typeof(Transform), true);
        centerLocal = EditorGUILayout.Vector3Field("Center Local (no anchor)", centerLocal);
        halfExtents = EditorGUILayout.Vector3Field("Half Extents (no anchor)", halfExtents);
        yOffset = EditorGUILayout.FloatField("Y Offset", yOffset);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Constraints / Randomness", EditorStyles.boldLabel);
        minSeparation = EditorGUILayout.FloatField("Min Separation", minSeparation);
        maxTriesPerObject = EditorGUILayout.IntField("Max Tries per Object", maxTriesPerObject);
        randomYaw = EditorGUILayout.Toggle("Random Yaw", randomYaw);
        uniformScaleRange = EditorGUILayout.Vector2Field("Uniform Scale Range", uniformScaleRange);
        seed = EditorGUILayout.IntField("Seed (-1 for random)", seed);

        EditorGUILayout.Space();
        if (GUILayout.Button("Spawn"))
        {
            if (parent == null) { Debug.LogError("Object Spawner: assign a Parent GameObject."); return; }
            var spawner = parent.GetComponent<AutoObjectSpawner>();
            if (!spawner) spawner = parent.gameObject.AddComponent<AutoObjectSpawner>();

            spawner.prefabs = prefabs;
            spawner.count = count;
            spawner.defaultSubjectClass = defaultSubjectClass;

            spawner.anchorCollider = anchorCollider;
            spawner.frame = frame ? frame : parent;
            spawner.centerLocal = centerLocal;
            spawner.halfExtents = halfExtents;
            spawner.yOffset = yOffset;

            spawner.minSeparation = minSeparation;
            spawner.maxTriesPerObject = maxTriesPerObject;

            spawner.randomYaw = randomYaw;
            spawner.uniformScaleRange = uniformScaleRange;
            spawner.seed = seed;

            spawner.Respawn();
        }

        if (GUILayout.Button("Clear Children of Parent"))
        {
            if (parent == null) { Debug.LogError("Object Spawner: assign a Parent GameObject."); return; }
            var spawner = parent.GetComponent<AutoObjectSpawner>();
            if (!spawner) spawner = parent.gameObject.AddComponent<AutoObjectSpawner>();
            spawner.ClearChildren();
        }
    }
}
#endif
