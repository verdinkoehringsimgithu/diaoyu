using UnityEngine;

namespace CinematicPond
{
    /// <summary>通用漂浮/旋转：荷叶、莲花、漂流莲花灯、灯笼摆动等。挂在对应节点上。</summary>
    public class PondBobber : MonoBehaviour
    {
        public float bobAmplitude = 0.015f;
        public float bobSpeed = 1.6f;
        public float swayAmplitude = 0.035f;
        public float swaySpeed = 0.55f;
        public float spinSpeed = 0f;
        public float orbitRadius = 0f;
        public float orbitSpeed = 0f;
        public float phase;

        Vector3 _basePos;
        Quaternion _baseRot;
        Vector3 _center;

        void Awake()
        {
            _basePos = transform.localPosition;
            _baseRot = transform.localRotation;
            _center = transform.parent != null ? transform.parent.TransformPoint(Vector3.zero) : Vector3.zero;
            if (phase == 0f) phase = Random.value * 6.28f;
        }

        void Update()
        {
            float t = Time.time;
            Vector3 p = _basePos;
            p.y += Mathf.Sin(t * bobSpeed + phase) * bobAmplitude;
            if (orbitRadius > 0f)
            {
                float a = phase + t * orbitSpeed;
                p.x += Mathf.Sin(a) * orbitRadius;
                p.z += Mathf.Cos(a) * orbitRadius;
            }
            else if (swayAmplitude > 0f)
            {
                p.x += Mathf.Sin(t * swaySpeed + phase) * swayAmplitude;
            }
            transform.localPosition = p;
            if (spinSpeed != 0f) transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        }
    }
}
