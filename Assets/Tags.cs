using UnityEngine;

[DisallowMultipleComponent]
public class AnchorTag : MonoBehaviour
{
    [Tooltip("Semantic class, e.g., Table, Floor, Desk.")]
    public string anchorClass = "Table";

    [Tooltip("Optional: forward direction of the anchor in local space (used to define 'front'). Leave (0,0,0) to use transform.forward.")]
    public Vector3 forwardOverride = Vector3.zero;

    public Transform AnchorTransform => transform;

    public Vector3 Forward
    {
        get
        {
            if (forwardOverride != Vector3.zero)
                return (AnchorTransform.rotation * forwardOverride.normalized);
            return AnchorTransform.forward;
        }
    }

    public Collider AnchorCollider => GetComponent<Collider>();
}

[DisallowMultipleComponent]
public class PlaceableTag : MonoBehaviour
{
    [Tooltip("Semantic class, e.g., Mug, Bear, Lamp.")]
    public string subjectClass = "Generic";

    public Transform SubjectTransform => transform;
}
