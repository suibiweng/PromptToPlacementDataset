using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum ProximityBucket { Adjacent, VeryClose, Near, Medium, Far }
public enum AxisStrength { Slight, Normal, Strong }

[Serializable]
public class RelationMeta
{
    public string frame;
    public float distance_m;
    public float refSize_m;
}

[Serializable]
public class RelationSentence
{
    public List<string> tokens;
    public string sentence;
    public RelationMeta meta;
}

public static class DistanceAwareRelations
{
    public struct AxisResult
    {
        public AxisStrength rightStrength;  // used when dx > 0
        public AxisStrength leftStrength;   // used when dx < 0
        public AxisStrength frontStrength;  // used when dz > 0
        public AxisStrength behindStrength; // used when dz < 0
    }

    /// <summary>
    /// Build distance-aware relation tokens + sentence for A relative to B in an optional frame (null = world).
    /// If anchorCollider is provided, adds edge/corner hints for A. Uses DistanceConfig; if cfg is null, defaults are used.
    /// </summary>
    public static RelationSentence DescribeAB(
        Transform A, string nameA,
        Transform B, string nameB,
        Transform frame = null,
        Collider anchorCollider = null,
        DistanceConfig cfg = null)
    {
        cfg ??= DistanceConfig.Default();

        Vector3 pA = ToFrame(A.position, frame);
        Vector3 pB = ToFrame(B.position, frame);

        float refSize = ReferenceSize(anchorCollider, frame, cfg);

        Vector3 d = pA - pB;
        float dx = d.x, dz = d.z;

        var axial = AxisQualifiers(dx, dz, refSize, cfg);
        ProximityBucket prox = ProximityFromDistance(d.magnitude, refSize, cfg, touching: AreTouching(A, B, cfg.adjacentMeters));

        var edgeHints = EdgeHintsForPoint(pA, anchorCollider, frame);

        var tokens = new List<string>();
        if (dx > 0) tokens.Add(axial.rightStrength switch {
            AxisStrength.Slight => $"slightly_right_of:{nameB}",
            AxisStrength.Strong => $"far_right_of:{nameB}",
            _                   => $"right_of:{nameB}"
        });
        if (dx < 0) tokens.Add(axial.leftStrength switch {
            AxisStrength.Slight => $"slightly_left_of:{nameB}",
            AxisStrength.Strong => $"far_left_of:{nameB}",
            _                   => $"left_of:{nameB}"
        });
        if (dz > 0) tokens.Add(axial.frontStrength switch {
            AxisStrength.Slight => $"slightly_in_front_of:{nameB}",
            AxisStrength.Strong => $"far_in_front_of:{nameB}",
            _                   => $"in_front_of:{nameB}"
        });
        if (dz < 0) tokens.Add(axial.behindStrength switch {
            AxisStrength.Slight => $"slightly_behind:{nameB}",
            AxisStrength.Strong => $"far_behind:{nameB}",
            _                   => $"behind:{nameB}"
        });

        tokens.Add(prox switch {
            ProximityBucket.Adjacent  => $"adjacent_to:{nameB}",
            ProximityBucket.VeryClose => $"very_close_to:{nameB}",
            ProximityBucket.Near      => $"near:{nameB}",
            ProximityBucket.Medium    => $"at_moderate_distance_from:{nameB}",
            _                         => $"far_from:{nameB}"
        });

        tokens.AddRange(edgeHints);

        string sentence = BuildSentence(nameA, nameB, axial, prox, edgeHints);

        return new RelationSentence
        {
            tokens = tokens,
            sentence = sentence,
            meta = new RelationMeta
            {
                frame = frame ? $"anchor:{frame.name}" : "world",
                distance_m = d.magnitude,
                refSize_m = refSize
            }
        };
    }

    public static List<RelationSentence> DescribeAllPairs(
        IList<(Transform t, string displayName)> objs,
        Transform frame = null,
        Collider anchorCollider = null,
        DistanceConfig cfg = null)
    {
        var outList = new List<RelationSentence>();
        for (int i = 0; i < objs.Count; i++)
        for (int j = 0; j < objs.Count; j++)
        {
            if (i == j) continue;
            var A = objs[i]; var B = objs[j];
            outList.Add(DescribeAB(A.t, A.displayName, B.t, B.displayName, frame, anchorCollider, cfg));
        }
        return outList;
    }

    static Vector3 ToFrame(Vector3 p, Transform frame) => frame ? frame.InverseTransformPoint(p) : p;

    static float ReferenceSize(Collider anchorCollider, Transform frame, DistanceConfig cfg)
    {
        if (!anchorCollider) return cfg.defaultRefSize;
        var b = anchorCollider.bounds;
        if (frame)
        {
            var extentsLocal = Quaternion.Inverse(frame.rotation) * b.extents;
            var sizeLocal    = new Vector3(Mathf.Abs(extentsLocal.x)*2f, Mathf.Abs(extentsLocal.y)*2f, Mathf.Abs(extentsLocal.z)*2f);
            return sizeLocal.magnitude;
        }
        return b.size.magnitude;
    }

    static bool AreTouching(Transform A, Transform B, float eps)
    {
        var ca = A.GetComponentInChildren<Collider>();
        var cb = B.GetComponentInChildren<Collider>();
        if (ca && cb)
        {
            var da = ca.bounds.SqrDistance(cb.bounds.center);
            var db = cb.bounds.SqrDistance(ca.bounds.center);
            return da <= eps*eps || db <= eps*eps;
        }
        return Vector3.Distance(A.position, B.position) <= eps;
    }

    static ProximityBucket ProximityFromDistance(float d, float refSize, DistanceConfig cfg, bool touching)
    {
        if (touching || d <= cfg.adjacentMeters) return ProximityBucket.Adjacent;
        float vClose = cfg.veryCloseFrac * refSize;
        float near   = cfg.nearFrac      * refSize;
        float far    = cfg.farFrac       * refSize;
        if (d <= vClose) return ProximityBucket.VeryClose;
        if (d <= near)   return ProximityBucket.Near;
        if (d >= far)    return ProximityBucket.Far;
        return ProximityBucket.Medium;
    }

    static AxisResult AxisQualifiers(float dx, float dz, float refSize, DistanceConfig cfg)
    {
        float ax = Mathf.Abs(dx);
        float az = Mathf.Abs(dz);
        float slightX = cfg.slightAxisFrac * refSize;
        float strongX = cfg.strongAxisFrac * refSize;
        float slightZ = cfg.slightAxisFrac * refSize;
        float strongZ = cfg.strongAxisFrac * refSize;

        AxisStrength StrX(float v) => v < slightX ? AxisStrength.Slight : v > strongX ? AxisStrength.Strong : AxisStrength.Normal;
        AxisStrength StrZ(float v) => v < slightZ ? AxisStrength.Slight : v > strongZ ? AxisStrength.Strong : AxisStrength.Normal;

        return new AxisResult
        {
            rightStrength  = StrX(ax),
            leftStrength   = StrX(ax),
            frontStrength  = StrZ(az),
            behindStrength = StrZ(az),
        };
    }

    static IEnumerable<string> EdgeHintsForPoint(Vector3 pInFrame, Collider anchorCollider, Transform frame)
    {
        if (!anchorCollider) yield break;
        var bWorld = anchorCollider.bounds;
        Vector3 center = frame ? frame.InverseTransformPoint(bWorld.center) : bWorld.center;
        Vector3 ext    = frame ? Quaternion.Inverse(frame.rotation) * bWorld.extents : bWorld.extents;
        ext = new Vector3(Mathf.Abs(ext.x), Mathf.Abs(ext.y), Mathf.Abs(ext.z));

        float nearEdge = 0.15f * new Vector3(ext.x*2, 0, ext.z*2).magnitude;

        float dxRight = (center.x + ext.x) - pInFrame.x;
        float dxLeft  = pInFrame.x - (center.x - ext.x);
        float dzFront = (center.z + ext.z) - pInFrame.z;
        float dzBack  = pInFrame.z - (center.z - ext.z);

        if (dxRight <= nearEdge) yield return "near_right_edge";
        if (dxLeft  <= nearEdge) yield return "near_left_edge";
        if (dzFront <= nearEdge) yield return "near_front_edge";
        if (dzBack  <= nearEdge) yield return "near_back_edge";

        bool nearFR = dxRight <= nearEdge && dzFront <= nearEdge;
        bool nearFL = dxLeft  <= nearEdge && dzFront <= nearEdge;
        bool nearBR = dxRight <= nearEdge && dzBack  <= nearEdge;
        bool nearBL = dxLeft  <= nearEdge && dzBack  <= nearEdge;

        if (nearFR) yield return "near_front_right_corner";
        if (nearFL) yield return "near_front_left_corner";
        if (nearBR) yield return "near_back_right_corner";
        if (nearBL) yield return "near_back_left_corner";
    }

    static string BuildSentence(string nameA, string nameB, AxisResult axial, ProximityBucket prox, IEnumerable<string> edgeHints)
    {
        var parts = new List<string>();

        string proxPhrase = prox switch
        {
            ProximityBucket.Adjacent  => "adjacent to",
            ProximityBucket.VeryClose => "very close to",
            ProximityBucket.Near      => "near",
            ProximityBucket.Medium    => "at a moderate distance from",
            _                         => "far from"
        };

        parts.Add($"{nameA} is {proxPhrase} {nameB}");

        var hints = edgeHints?.ToList() ?? new List<string>();
        if (hints.Count > 0)
        {
            string map(string h) => h switch
            {
                "near_front_edge" => "near the front edge",
                "near_back_edge"  => "near the back edge",
                "near_right_edge" => "along the right edge",
                "near_left_edge"  => "along the left edge",
                "near_front_right_corner" => "near the front-right corner",
                "near_front_left_corner"  => "near the front-left corner",
                "near_back_right_corner"  => "near the back-right corner",
                "near_back_left_corner"   => "near the back-left corner",
                _ => null
            };
            var mapped = hints.Select(map).Where(s => !string.IsNullOrEmpty(s)).ToList();
            if (mapped.Count > 0) parts.Add(string.Join(", ", mapped));
        }

        string s1 = parts[0];
        string tail = string.Join(", ", parts.Skip(1));
        return string.IsNullOrEmpty(tail) ? s1 + "." : s1 + ", " + tail + ".";
    }
}
