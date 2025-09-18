using UnityEngine;
using System.Collections.Generic;

public class ExampleDescribeAll : MonoBehaviour
{
    public List<Transform> objects;  // assign your 5 objects
    public AnchorTag frameAnchor;    // optional: anchor transform (e.g., Table)
    public Collider anchorCollider;  // optional: collider on the anchor for edge/corner hints
    public DistanceConfigSO config;  // optional: create an asset via Create > Spatial > Distance Config

    [ContextMenu("Describe All Pairs (Log)")]
    void DescribeAll()
    {
        var list = new List<(Transform, string)>();
        foreach (var t in objects) list.Add((t, t.name));

        var results = DistanceAwareRelations.DescribeAllPairs(
            list,
            frameAnchor ? frameAnchor.transform : null,
            anchorCollider,
            config ? config.ToRuntime() : null
        );

        foreach (var r in results)
        {
            Debug.Log($"TOKENS: {string.Join(" | ", r.tokens)}\nSENTENCE: {r.sentence}\nMETA: frame={r.meta.frame}, d={r.meta.distance_m:F2}m, ref={r.meta.refSize_m:F2}m\n");
        }
    }
}
