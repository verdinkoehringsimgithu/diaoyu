// ABYSSAL — Deep-Sea Atmosphere Shaders for Unity 6 URP
// Tiny helper: lazy bobbing / drifting / spinning for jellyfish and props.
using UnityEngine;

namespace Abyssal
{
    [AddComponentMenu("Abyssal/Drift")]
    public sealed class AbyssalDrift : MonoBehaviour
    {
        public float bobAmplitude = 0.25f;
        public float bobSpeed = 0.5f;
        public Vector3 driftVelocity = new Vector3(0.03f, 0f, 0.02f);
        public float spinSpeed = 4f;           // degrees per second
        [Tooltip("Distance after which the object wraps back to its start (0 = never).")]
        public float wrapDistance = 0f;

        Vector3 m_Start;
        float m_Phase;

        void Start()
        {
            m_Start = transform.position;
            m_Phase = Random.value * 10f;
        }

        void Update()
        {
            float t = Time.time + m_Phase;
            Vector3 drift = driftVelocity * Time.time;
            if (wrapDistance > 0f && driftVelocity.sqrMagnitude > 1e-8f)
                drift = driftVelocity.normalized * Mathf.Repeat(drift.magnitude, wrapDistance);
            transform.position = m_Start + drift + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobAmplitude);
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
