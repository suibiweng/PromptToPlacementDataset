#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;

[Serializable] class DS_Subject { public string id; public string name; public string cls; }
[Serializable] class DS_Object  { public string id; public string name; public string cls; }
[Serializable] class DS_TargetPose { public float[] position_m; public float yaw_deg; public float[] rotation_quat; }
[Serializable] class DS_Record {
    public string id;
    public string frame;                         // "world" or "anchor:<Name>"
    public DS_Subject subject;
    public List<DS_Object> context_objects;
    public string[] tokens;                      // canonical facts (distance-aware)
    public DS_TargetPose target_pose;            // anchor-local
    public string sentence;                      // optional: seed sentence (can be blank)
    public Dictionary<string, string> meta;      // scene_id, seed, id_map, etc.
}

#if UNITY_EDITOR
public class PlacementDatasetExporter : EditorWindow
{
    string exportPath = "Assets/placement_dataset.jsonl";
    string sceneId = "scn0001";
    int seed = 1337;

    AnchorTag frameAnchor;        // optional (sets reference frame)
    Collider anchorCollider;      // optional (edge/corner hints)
    DistanceConfigSO cfgAsset;    // optional (inspector-assignable)

    List<PlaceableTag> placeables;

    [MenuItem("Tools/Placement Dataset Exporter")]
    public static void ShowWin() => GetWindow<PlacementDatasetExporter>("Placement Dataset Exporter");

    void OnFocus() => RefreshSceneObjects();

    void OnGUI()
    {
        if (GUILayout.Button("Refresh Scene Objects")) RefreshSceneObjects();

        EditorGUILayout.Space();
        frameAnchor    = (AnchorTag)EditorGUILayout.ObjectField("Frame Anchor (optional)", frameAnchor, typeof(AnchorTag), true);
        anchorCollider = (Collider)EditorGUILayout.ObjectField("Anchor Collider (optional)", anchorCollider, typeof(Collider), true);
        cfgAsset       = (DistanceConfigSO)EditorGUILayout.ObjectField("Distance Config (optional)", cfgAsset, typeof(DistanceConfigSO), false);

        EditorGUILayout.Space();
        exportPath = EditorGUILayout.TextField("Export JSONL Path", exportPath);
        sceneId    = EditorGUILayout.TextField("Scene ID", sceneId);
        seed       = EditorGUILayout.IntField("Seed", seed);

        EditorGUILayout.Space();
        if (GUILayout.Button("Export Records (one per subject)"))
        {
            ExportAll();
            EditorUtility.RevealInFinder(Path.GetFullPath(exportPath));
        }

        EditorGUILayout.Space();
        GUILayout.Label("Detected Placeables:", EditorStyles.boldLabel);
        if (placeables == null || placeables.Count == 0) GUILayout.Label("(none found)");
        else foreach (var p in placeables) GUILayout.Label($"• {p.name} ({p.subjectClass})");
    }

    void RefreshSceneObjects()
    {
        placeables = GameObject.FindObjectsOfType<PlaceableTag>(includeInactive: false).ToList();
        if (!frameAnchor) frameAnchor = GameObject.FindObjectOfType<AnchorTag>();
        if (!anchorCollider && frameAnchor) anchorCollider = frameAnchor.GetComponent<Collider>();
    }

    void ExportAll()
    {
        if (placeables == null || placeables.Count == 0)
        {
            Debug.LogWarning("No PlaceableTag objects found.");
            return;
        }

        var frameT = frameAnchor ? frameAnchor.transform : null;
        var cfg = cfgAsset ? cfgAsset.ToRuntime() : DistanceConfig.Default();

        var idByPlaceable = new Dictionary<PlaceableTag, string>();
        for (int i = 0; i < placeables.Count; i++) idByPlaceable[placeables[i]] = $"obj{i+1:D02}";

        var ctxObjs = placeables.Select(p => new DS_Object
        {
            id  = idByPlaceable[p],
            name = p.name,
            cls = p.subjectClass
        }).ToList();

        using var sw = new StreamWriter(exportPath, append: true, Encoding.UTF8);

        foreach (var subj in placeables)
        {
            string subjId = idByPlaceable[subj];
            var tokens = new HashSet<string>();
            string sampleSentence = string.Empty;

            foreach (var other in placeables)
            {
                if (other == subj) continue;
                var rel = DistanceAwareRelations.DescribeAB(
                    subj.transform, subj.name,
                    other.transform, other.name,
                    frameT, anchorCollider, cfg
                );

                foreach (var t in rel.tokens)
                    tokens.Add(t);

                if (string.IsNullOrEmpty(sampleSentence)) sampleSentence = rel.sentence;
            }

            Vector3 localPos = frameT ? frameT.InverseTransformPoint(subj.transform.position) : subj.transform.position;
            Quaternion localRot = frameT ? Quaternion.Inverse(frameT.rotation) * subj.transform.rotation : subj.transform.rotation;
            float yaw = localRot.eulerAngles.y; if (yaw > 180f) yaw -= 360f;

            var rec = new DS_Record
            {
                id = $"{sceneId}_{subjId}",
                frame = frameT ? $"anchor:{frameT.name}" : "world",
                subject = new DS_Subject { id = subjId, name = subj.name, cls = subj.subjectClass },
                context_objects = ctxObjs.Where(o => o.id != subjId).ToList(),
                tokens = tokens.OrderBy(s => s).ToArray(),
                target_pose = new DS_TargetPose
                {
                    position_m = new[] { localPos.x, localPos.y, localPos.z },
                    yaw_deg = yaw,
                    rotation_quat = new[] { localRot.x, localRot.y, localRot.z, localRot.w }
                },
                sentence = sampleSentence,
                meta = new Dictionary<string, string>
                {
                    { "scene_id", sceneId },
                    { "seed", seed.ToString() }
                }
            };

            sw.WriteLine(JsonUtility.ToJson(rec));
        }

        Debug.Log($"Exported {placeables.Count} records to {exportPath}");
    }
}
#endif
