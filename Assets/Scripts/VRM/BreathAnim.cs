using UnityEngine;

public class BreathAnim: MonoBehaviour
{
    [Header("Position Animation")]
    [Tooltip("Enable subtle position movements (e.g., up-down for breathing).")]
    public bool enablePosition = true;

    [Tooltip("Overall strength multiplier for position animation.")]
    [Range(0f, 1f)]
    public float positionStrength = 0.5f;

    [Tooltip("Amplitude for each axis (x, y, z). For breathing, increase y.")]
    public Vector3 positionAmplitude = new Vector3(0f, 0.01f, 0f);

    [Tooltip("Frequency of the oscillation (speed of movement).")]
    public float positionFrequency = 1f;

    [Header("Rotation Animation")]
    [Tooltip("Enable subtle rotations (e.g., slight tilting).")]
    public bool enableRotation = true;

    [Tooltip("Overall strength multiplier for rotation animation.")]
    [Range(0f, 1f)]
    public float rotationStrength = 0.5f;

    [Tooltip("Amplitude for each axis (pitch, yaw, roll in degrees).")]
    public Vector3 rotationAmplitude = new Vector3(1f, 0f, 0f);

    [Tooltip("Frequency of the oscillation (speed of rotation).")]
    public float rotationFrequency = 1f;

    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;

    void Start()
    {
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;
    }

    void Update()
    {
        float time = Time.time;

        if (enablePosition)
        {
            Vector3 posOffset = new Vector3(
                Mathf.Sin(time * positionFrequency) * positionAmplitude.x,
                Mathf.Sin(time * positionFrequency) * positionAmplitude.y,
                Mathf.Sin(time * positionFrequency) * positionAmplitude.z
            ) * positionStrength;

            transform.localPosition = originalLocalPosition + posOffset;
        }

        if (enableRotation)
        {
            Vector3 rotOffset = new Vector3(
                Mathf.Sin(time * rotationFrequency) * rotationAmplitude.x,
                Mathf.Sin(time * rotationFrequency) * rotationAmplitude.y,
                Mathf.Sin(time * rotationFrequency) * rotationAmplitude.z
            ) * rotationStrength;

            transform.localRotation = originalLocalRotation * Quaternion.Euler(rotOffset);
        }
    }
}