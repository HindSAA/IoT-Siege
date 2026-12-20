using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight idle motion for the Member 4 visual demo. This is presentation only;
/// authoritative movement and match events remain owned by the game code.
/// </summary>
[DisallowMultipleComponent]
public sealed class Member4VisualMotion : MonoBehaviour
{
    [Header("Body motion")]
    [Min(0f)] public float hoverAmplitude;
    [Min(0.01f)] public float hoverFrequency = 1f;
    [Min(0f)] public float patrolDistance;
    [Min(0.01f)] public float patrolFrequency = 0.5f;
    public float yawSpeed;
    [Min(0f)] public float yawSweepDegrees;
    [Min(0.01f)] public float yawSweepFrequency = 0.5f;
    [Min(0f)] public float rollSweepDegrees;
    [Min(0.01f)] public float rollSweepFrequency = 0.5f;

    [Header("Breathing scale")]
    [Range(0f, 0.12f)] public float pulseScale;
    [Min(0.01f)] public float pulseFrequency = 0.5f;

    [Header("Moving detail parts")]
    public string spinChildNameContains;
    [Min(0f)] public float spinDegreesPerSecond;

    private readonly List<Transform> spinningParts = new List<Transform>();
    private readonly List<float> spinDirections = new List<float>();
    private Vector3 restingPosition;
    private Vector3 restingScale;
    private Quaternion restingRotation;
    private float phase;

    private void Awake()
    {
        restingPosition = transform.localPosition;
        restingScale = transform.localScale;
        restingRotation = transform.localRotation;
        phase = Mathf.Abs(GetInstanceID() % 997) / 997f * Mathf.PI * 2f;

        if (string.IsNullOrEmpty(spinChildNameContains) || spinDegreesPerSecond <= 0f) return;
        foreach (var child in GetComponentsInChildren<Transform>(true))
        {
            if (child == transform || child.name.IndexOf(spinChildNameContains, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
            spinningParts.Add(child);
            spinDirections.Add(spinningParts.Count % 2 == 0 ? -1f : 1f);
        }
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        var time = Time.time;
        var wave = time + phase;

        var position = restingPosition;
        position.x += Mathf.Sin(wave * patrolFrequency) * patrolDistance;
        position.y += Mathf.Sin(wave * hoverFrequency) * hoverAmplitude;
        transform.localPosition = position;

        var yaw = time * yawSpeed + Mathf.Sin(wave * yawSweepFrequency) * yawSweepDegrees;
        var roll = Mathf.Sin(wave * rollSweepFrequency) * rollSweepDegrees;
        transform.localRotation = restingRotation * Quaternion.Euler(0f, yaw, roll);

        var pulse = 1f + Mathf.Sin(wave * pulseFrequency) * pulseScale;
        transform.localScale = restingScale * pulse;

        for (var i = 0; i < spinningParts.Count; i++)
            spinningParts[i].Rotate(Vector3.up, spinDegreesPerSecond * spinDirections[i] * Time.deltaTime, Space.Self);
    }
}
