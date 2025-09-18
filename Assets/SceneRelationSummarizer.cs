using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ObjInfo
{
    public string name;
    public string cls;
    public Vector3 posWorld;
    public Quaternion rotWorld;
    public Vector3 sizeEst; // optional
}

[Serializable]
public class ObjRelations
{
    public string name;
    public List<string> relToFrame = new();   // left_of_frame, in_front_of_frame
    public List<string> relToObjs = new();    // left_of:ObjB, in_front_of:ObjC, closest_to:ObjD, between:ObjA|ObjC
}

[Serializable]
public class SceneGraphSummary
{
    public string frame = "world"; // or "anchor:<Name>"
    public string units = "meters";
    public List<ObjInfo> objects = new();
    public List<ObjRelations> relations = new();
}

public static class SceneRelationSummarizer
{
    const float BetweenMaxOffset = 0.15f;  // m
    const float NearDist = 0.25f;          // m

    public static SceneGraphSummary BuildSummary(IEnumerable<(Transform t, string displayName, string cls)> objs,
                                                 Transform frame = null,
                                                 string frameName = "world")
    {
        var list = objs.ToList();
        var sg = new SceneGraphSummary { frame = frame ? $"anchor:{frameName}" : frameName };

        foreach (var (t, name, cls) in list)
        {
            sg.objects.Add(new ObjInfo
            {
                name = name,
                cls = cls,
                posWorld = t.position,
                rotWorld = t.rotation,
                sizeEst = EstimateSize(t)
            });
        }

        Vector3 ToFrame(Vector3 p) => frame ? frame.InverseTransformPoint(p) : p;

        foreach (var o in sg.objects)
        {
            var rel = new ObjRelations { name = o.name };
            var pf = ToFrame(o.posWorld);
            rel.relToFrame.Add(pf.x >= 0 ? "right_of_frame" : "left_of_frame");
            rel.relToFrame.Add(pf.z >= 0 ? "in_front_of_frame" : "behind_frame");

            var others = sg.objects.Where(x => x.name != o.name).ToList();

            var nn = others.OrderBy(x => Vector3.Distance(o.posWorld, x.posWorld)).FirstOrDefault();
            if (nn != null)
            {
                float d = Vector3.Distance(o.posWorld, nn.posWorld);
                rel.relToObjs.Add($"closest_to:{nn.name}");
                if (d <= NearDist) rel.relToObjs.Add($"near:{nn.name}");
            }

            foreach (var p in others)
            {
                var v = ToFrame(o.posWorld) - ToFrame(p.posWorld);
                var rightDot = Vector3.Dot(v.normalized, Vector3.right);
                var fwdDot   = Vector3.Dot(v.normalized, Vector3.forward);
                if (rightDot >  +0.2f) rel.relToObjs.Add($"right_of:{p.name}");
                if (rightDot <  -0.2f) rel.relToObjs.Add($"left_of:{p.name}");
                if (fwdDot   >  +0.2f) rel.relToObjs.Add($"in_front_of:{p.name}");
                if (fwdDot   <  -0.2f) rel.relToObjs.Add($"behind:{p.name}");
            }

            for (int i = 0; i < others.Count; i++)
            for (int j = i + 1; j < others.Count; j++)
            {
                var A = others[i]; var B = others[j];
                if (IsBetween(ToFrame(A.posWorld), ToFrame(B.posWorld), ToFrame(o.posWorld), out float t, out float off))
                {
                    if (t >= 0f && t <= 1f && off <= BetweenMaxOffset)
                        rel.relToObjs.Add($"between:{A.name}|{B.name}");
                }
            }

            sg.relations.Add(rel);
        }

        return sg;
    }

    static bool IsBetween(Vector3 A, Vector3 B, Vector3 P, out float t, out float off)
    {
        var AB = B - A;
        var AP = P - A;
        t = Vector3.Dot(AP, AB) / Mathf.Max(AB.sqrMagnitude, 1e-6f);
        var proj = A + Mathf.Clamp01(t) * AB;
        off = Vector3.Distance(P, proj);
        return true;
    }

    static Vector3 EstimateSize(Transform t)
    {
        var r = t.GetComponentInChildren<Renderer>();
        return r ? r.bounds.size : Vector3.one * 0.1f;
    }
}
