using System;
using System.Collections.Generic;
using UnityEngine;

namespace QingLan.Mocap
{
    /// <summary>
    /// 驱动拆包的多节骨骼鱼竿（路亚纺车竿 joint1..10 / 台钓手竿 Joint_1..21）产生真实受力弧度弯弓，
    /// 同时驱动纺车轮摇柄旋转、线杯出线环开合，以及穿过各导环到鱼漂的动态鱼线。
    /// </summary>
    public class MocapRodBender : MonoBehaviour
    {
        [Header("骨骼与挂点")]
        public Transform[] joints;
        public Transform[] lineGuides;
        public Transform tipNode;
        public Transform reelHandle;
        public Transform reelBail;
        public Transform reelLineOrigin;

        [Header("受力与动态参数")]
        [Range(0f, 1.5f)] public float bendAmount = 0.08f;
        [Range(0f, 35f)] public float maxPerJointAngle = 7.5f;
        public float reelCrankSpeed = 0f;
        public bool bailOpen = false;
        public Transform lineTarget;
        [Range(0f, 1f)] public float lineSlack = 0.35f;

        [Header("鱼线渲染")]
        public LineRenderer lineRenderer;
        public int externalLineSegments = 14;

        Quaternion[] restRotations;
        Quaternion bailRestRot;
        Quaternion handleRestRot;
        float crankAngle;
        bool initialized;

        public Vector3 TipWorldPosition
        {
            get
            {
                if (tipNode != null) return tipNode.position;
                if (joints != null && joints.Length > 0 && joints[joints.Length - 1] != null)
                    return joints[joints.Length - 1].position;
                return transform.position + transform.forward * 2.1f;
            }
        }

        void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (initialized) return;

            if (joints == null || joints.Length == 0)
                AutoDiscoverHierarchy();

            if (joints != null && joints.Length > 0)
            {
                restRotations = new Quaternion[joints.Length];
                for (int i = 0; i < joints.Length; i++)
                {
                    if (joints[i] != null)
                        restRotations[i] = joints[i].localRotation;
                }
            }

            if (reelBail != null) bailRestRot = reelBail.localRotation;
            if (reelHandle != null) handleRestRot = reelHandle.localRotation;
            initialized = true;
        }

        [ContextMenu("自动识别鱼竿骨骼与导环")]
        public void AutoDiscoverHierarchy()
        {
            var foundJoints = new List<Transform>();
            var all = GetComponentsInChildren<Transform>(true);

            // 按 joint1..jointN 或 Joint_1..Joint_N 顺序收集
            for (int idx = 1; idx <= 32; idx++)
            {
                string n1 = "joint" + idx;
                string n2 = "Joint_" + idx;
                Transform match = null;
                foreach (var t in all)
                {
                    if (string.Equals(t.name, n1, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(t.name, n2, StringComparison.OrdinalIgnoreCase))
                    {
                        match = t;
                        break;
                    }
                }
                if (match != null) foundJoints.Add(match);
            }
            joints = foundJoints.ToArray();

            // 查找导环（优先绑定在骨骼上的 Ring8..Ring1..Ring，否则使用 RopeLoop/loop1..9）
            var rings = new List<Transform>();
            for (int r = 8; r >= 1; r--)
            {
                Transform ring = FindChildExact(all, "Ring" + r);
                if (ring != null) rings.Add(ring);
            }
            Transform tipRing = FindChildExact(all, "Ring");
            if (tipRing != null) rings.Add(tipRing);

            if (rings.Count < 2)
            {
                rings.Clear();
                for (int l = 1; l <= 12; l++)
                {
                    Transform lp = FindChildExact(all, "loop" + l);
                    if (lp != null) rings.Add(lp);
                }
            }
            lineGuides = rings.ToArray();

            if (tipRing != null)
                tipNode = tipRing;
            else if (joints.Length > 0)
                tipNode = joints[joints.Length - 1];
            else if (lineGuides.Length > 0)
                tipNode = lineGuides[lineGuides.Length - 1];

            if (reelHandle == null) reelHandle = FindChildExact(all, "Handle");
            if (reelBail == null) reelBail = FindChildExact(all, "Bail");
            if (reelLineOrigin == null) reelLineOrigin = FindChildExact(all, "RopeAttachPoint");
        }

        static Transform FindChildExact(Transform[] all, string target)
        {
            foreach (var t in all)
                if (t.name == target) return t;
            return null;
        }

        void LateUpdate()
        {
            InitializeIfNeeded();
            ApplyRodBend();
            ApplyReelMotion();
            UpdateFishingLine();
        }

        void ApplyRodBend()
        {
            if (joints == null || joints.Length == 0 || restRotations == null) return;

            // 先恢复初始姿态以便精确计算世界空间受力方向
            for (int i = 0; i < joints.Length; i++)
            {
                if (joints[i] != null)
                    joints[i].localRotation = restRotations[i];
            }

            float load = Mathf.Clamp(bendAmount, 0f, 1.5f);
            if (load <= 0.0005f) return;

            int n = joints.Length;
            // 竿稍柔性递增：前段硬挺，中前段呈抛物线渐进弯曲
            float perJointScale = (n > 12) ? 0.48f : 1.0f;

            for (int i = 1; i < n; i++)
            {
                Transform j = joints[i];
                if (j == null) continue;

                float ratio = (float)i / (n - 1);
                float flexWeight = Mathf.Pow(ratio, 1.55f);

                Vector3 pullDirWorld = Vector3.down;
                if (lineTarget != null)
                {
                    Vector3 toTarget = lineTarget.position - j.position;
                    if (toTarget.sqrMagnitude > 0.001f)
                        pullDirWorld = Vector3.Lerp(Vector3.down, toTarget.normalized, 0.82f).normalized;
                }

                // 当前竿节切向（指向下一节或竿尖）
                Vector3 segDir;
                if (i + 1 < n && joints[i + 1] != null)
                    segDir = (joints[i + 1].position - j.position).normalized;
                else
                    segDir = (j.position - joints[i - 1].position).normalized;

                if (segDir.sqrMagnitude < 0.0001f) continue;

                Vector3 bendAxisWorld = Vector3.Cross(segDir, pullDirWorld);
                float sinAngle = bendAxisWorld.magnitude;
                if (sinAngle < 0.001f) continue;

                bendAxisWorld /= sinAngle;
                float angleDeg = load * maxPerJointAngle * perJointScale * flexWeight;
                j.rotation = Quaternion.AngleAxis(angleDeg, bendAxisWorld) * j.rotation;
            }
        }

        void ApplyReelMotion()
        {
            if (reelHandle != null)
            {
                if (Mathf.Abs(reelCrankSpeed) > 0.01f)
                    crankAngle = (crankAngle + reelCrankSpeed * 360f * Time.deltaTime) % 360f;
                reelHandle.localRotation = handleRestRot * Quaternion.Euler(crankAngle, 0f, 0f);
            }

            if (reelBail != null)
            {
                float targetBail = bailOpen ? -78f : 0f;
                Quaternion desired = bailRestRot * Quaternion.Euler(targetBail, 0f, 0f);
                reelBail.localRotation = Quaternion.Slerp(reelBail.localRotation, desired, Time.deltaTime * 14f);
            }
        }

        void UpdateFishingLine()
        {
            if (lineRenderer == null || lineTarget == null)
            {
                if (lineRenderer != null) lineRenderer.enabled = false;
                return;
            }

            lineRenderer.enabled = true;
            int guideCount = (lineGuides != null) ? lineGuides.Length : 0;
            bool hasOrigin = reelLineOrigin != null;
            int prefixCount = (hasOrigin ? 1 : 0) + guideCount;

            Vector3 tipPos = TipWorldPosition;
            if (prefixCount == 0) prefixCount = 1; // 至少从竿尖出发

            int extSegs = Mathf.Max(4, externalLineSegments);
            int totalPts = prefixCount + extSegs;
            if (lineRenderer.positionCount != totalPts)
                lineRenderer.positionCount = totalPts;

            int writeIdx = 0;
            if (hasOrigin)
                lineRenderer.SetPosition(writeIdx++, reelLineOrigin.position);

            if (guideCount > 0)
            {
                for (int i = 0; i < guideCount; i++)
                {
                    Vector3 gp = lineGuides[i] != null ? lineGuides[i].position : tipPos;
                    lineRenderer.SetPosition(writeIdx++, gp);
                    tipPos = gp;
                }
            }
            else if (!hasOrigin)
            {
                lineRenderer.SetPosition(writeIdx++, tipPos);
            }

            Vector3 endPos = lineTarget.position;
            float dist = Vector3.Distance(tipPos, endPos);
            float sag = Mathf.Clamp(dist * 0.09f * lineSlack, 0f, 0.55f);

            for (int k = 1; k <= extSegs; k++)
            {
                float f = (float)k / extSegs;
                Vector3 pt = Vector3.Lerp(tipPos, endPos, f) - Vector3.up * (sag * Mathf.Sin(Mathf.PI * f));
                lineRenderer.SetPosition(writeIdx++, pt);
            }
        }
    }
}
