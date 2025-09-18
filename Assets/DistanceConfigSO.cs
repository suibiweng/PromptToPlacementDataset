using UnityEngine;

[System.Serializable]
public class DistanceConfig
{
    [Header("Absolute threshold (meters)")]
    public float adjacentMeters = 0.05f; // touching/virtually touching

    [Header("Relative thresholds (fractions of reference size)")]
    [Tooltip("Very close if distance <= veryCloseFrac * refSize")] public float veryCloseFrac = 0.10f;
    [Tooltip("Near if distance <= nearFrac * refSize")]       public float nearFrac      = 0.25f;
    [Tooltip("Far if distance >= farFrac * refSize")]         public float farFrac       = 0.60f;

    [Header("Axis intensity cutoffs (fraction of refSize along axis)")]
    public float slightAxisFrac = 0.12f;
    public float strongAxisFrac = 0.35f;

    [Header("Default reference size if no anchor provided (meters)")]
    public float defaultRefSize = 2.0f;

    public static DistanceConfig Default()
    {
        return new DistanceConfig();
    }
}

[CreateAssetMenu(fileName = "DistanceConfig", menuName = "Spatial/Distance Config", order = 0)]
public class DistanceConfigSO : ScriptableObject
{
    public float adjacentMeters = 0.05f;
    public float veryCloseFrac  = 0.10f;
    public float nearFrac       = 0.25f;
    public float farFrac        = 0.60f;
    public float slightAxisFrac = 0.12f;
    public float strongAxisFrac = 0.35f;
    public float defaultRefSize = 2.0f;

    public DistanceConfig ToRuntime()
    {
        return new DistanceConfig
        {
            adjacentMeters = adjacentMeters,
            veryCloseFrac  = veryCloseFrac,
            nearFrac       = nearFrac,
            farFrac        = farFrac,
            slightAxisFrac = slightAxisFrac,
            strongAxisFrac = strongAxisFrac,
            defaultRefSize = defaultRefSize
        };
    }
}
