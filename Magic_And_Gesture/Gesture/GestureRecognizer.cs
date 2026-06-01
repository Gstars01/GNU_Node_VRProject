using UnityEngine;
using System.Collections.Generic;
using Game.Data;

namespace Game.Systems
{
    /// <summary>
    /// 사용자가 그린 궤적과 정답 템플릿 간의 유사도를 측정하는 하이브리드 알고리즘
    /// 위치(Tracing), 모양(Shape), 길이(Length) 종합 평가 및 다중 획(Multi-Stroke) 지원
    /// </summary>
    public class GestureRecognizer : MonoBehaviour
    {
        [Header("Recognizer Settings")]
        public int numResamplePoints = 64; 
        // 오차 허용 범위를 대폭 줄여서 더 정교하게 그려야만 높은 점수가 나오도록 수정
        public float maxTolerableTracingDistance = 1.5f; 
        public float maxTolerableShapeDistance = 0.35f;

        public float CalculateSimilarity(List<Stroke> drawnStrokes, List<Stroke> templateStrokes)
        {
            if (drawnStrokes == null || drawnStrokes.Count == 0 || templateStrokes == null || templateStrokes.Count == 0)
                return 0f;

            float drawnLength = GetTotalPathLength(drawnStrokes);
            float templateLength = GetTotalPathLength(templateStrokes);

            if (drawnLength < 0.001f || templateLength < 0.001f) return 0f;

            List<Vector3> resampledDrawn = ResampleStrokesToCloud(drawnStrokes, drawnLength, numResamplePoints);
            List<Vector3> resampledTemplate = ResampleStrokesToCloud(templateStrokes, templateLength, numResamplePoints);

            float tracingError = CalculateSymmetricDistance(resampledDrawn, resampledTemplate);
            float tracingSimilarity = Mathf.Clamp01(1f - (tracingError / maxTolerableTracingDistance));

            List<Vector3> normalizedDrawn = NormalizeShape(resampledDrawn);
            List<Vector3> normalizedTemplate = NormalizeShape(resampledTemplate);
            float shapeError = CalculateSymmetricDistance(normalizedDrawn, normalizedTemplate);
            float shapeSimilarity = Mathf.Clamp01(1f - (shapeError / maxTolerableShapeDistance));

            float lengthRatio = drawnLength / templateLength;
            float lengthPenalty = 1.0f;
            if (lengthRatio < 0.7f) // 너무 작게/짧게 그린 경우 감점
            {
                lengthPenalty = Mathf.Clamp01(lengthRatio / 0.7f);
            }

            // 위치 점수(30%)와 모양 점수(70%)를 합산하여 최종 점수 산출
            float finalSimilarity = (tracingSimilarity * 0.3f + shapeSimilarity * 0.7f) * lengthPenalty;

            Debug.Log($"[GestureRecognizer] 세부 점수 - 위치: {tracingSimilarity*100:F1}% | 모양: {shapeSimilarity*100:F1}% | 길이 페널티: {lengthPenalty*100:F1}% | 최종: {finalSimilarity*100:F1}%");

            return finalSimilarity;
        }

        private List<Vector3> ResampleStrokesToCloud(List<Stroke> strokes, float totalLength, int totalPoints)
        {
            List<Vector3> cloud = new List<Vector3>();

            foreach (var stroke in strokes)
            {
                if (stroke.points.Count < 2)
                {
                    if (stroke.points.Count == 1) cloud.Add(stroke.points[0]);
                    continue;
                }

                float strokeLength = PathLength(stroke.points);
                int pointsForStroke = Mathf.Max(2, Mathf.RoundToInt((strokeLength / totalLength) * totalPoints));
                
                List<Vector3> resampled = Resample(stroke.points, pointsForStroke);
                cloud.AddRange(resampled);
            }

            return cloud;
        }

        private float CalculateSymmetricDistance(List<Vector3> pts1, List<Vector3> pts2)
        {
            float totalError = 0f;
            if (pts1.Count == 0 || pts2.Count == 0) return float.MaxValue;

            for (int i = 0; i < pts1.Count; i++)
            {
                float minDist = float.MaxValue;
                for (int j = 0; j < pts2.Count; j++)
                {
                    float dist = Vector3.Distance(pts1[i], pts2[j]);
                    if (dist < minDist) minDist = dist;
                }
                totalError += minDist;
            }

            for (int i = 0; i < pts2.Count; i++)
            {
                float minDist = float.MaxValue;
                for (int j = 0; j < pts1.Count; j++)
                {
                    float dist = Vector3.Distance(pts2[i], pts1[j]);
                    if (dist < minDist) minDist = dist;
                }
                totalError += minDist;
            }

            return totalError / (pts1.Count + pts2.Count);
        }

        private List<Vector3> NormalizeShape(List<Vector3> points)
        {
            List<Vector3> normalized = new List<Vector3>();
            if (points.Count == 0) return normalized;

            Vector3 centroid = Vector3.zero;
            foreach (var p in points) centroid += p;
            centroid /= points.Count;

            float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;

            foreach (var p in points)
            {
                Vector3 translated = p - centroid;
                if (translated.x < minX) minX = translated.x;
                if (translated.y < minY) minY = translated.y;
                if (translated.z < minZ) minZ = translated.z;
                
                if (translated.x > maxX) maxX = translated.x;
                if (translated.y > maxY) maxY = translated.y;
                if (translated.z > maxZ) maxZ = translated.z;
            }

            float width = maxX - minX;
            float height = maxY - minY;
            float depth = maxZ - minZ;

            if (width < 0.001f) width = 0.001f;
            if (height < 0.001f) height = 0.001f;
            if (depth < 0.001f) depth = 0.001f;

            foreach (var p in points)
            {
                Vector3 translated = p - centroid;
                Vector3 scaled = new Vector3(
                    translated.x / width,
                    translated.y / height,
                    translated.z / depth
                );
                normalized.Add(scaled);
            }

            return normalized;
        }

        private List<Vector3> Resample(List<Vector3> points, int n)
        {
            List<Vector3> resampledPoints = new List<Vector3>();
            resampledPoints.Add(points[0]);

            float intervalLength = PathLength(points) / (n - 1);
            float distanceCovered = 0f;

            List<Vector3> srcPts = new List<Vector3>(points);

            for (int i = 1; i < srcPts.Count; i++)
            {
                float d = Vector3.Distance(srcPts[i - 1], srcPts[i]);
                if ((distanceCovered + d) >= intervalLength)
                {
                    float qx = srcPts[i - 1].x + ((intervalLength - distanceCovered) / d) * (srcPts[i].x - srcPts[i - 1].x);
                    float qy = srcPts[i - 1].y + ((intervalLength - distanceCovered) / d) * (srcPts[i].y - srcPts[i - 1].y);
                    float qz = srcPts[i - 1].z + ((intervalLength - distanceCovered) / d) * (srcPts[i].z - srcPts[i - 1].z);
                    Vector3 q = new Vector3(qx, qy, qz);
                    
                    resampledPoints.Add(q);
                    srcPts.Insert(i, q);
                    distanceCovered = 0f;
                }
                else
                {
                    distanceCovered += d;
                }
            }

            if (resampledPoints.Count == n - 1)
            {
                resampledPoints.Add(srcPts[srcPts.Count - 1]);
            }

            return resampledPoints;
        }

        private float GetTotalPathLength(List<Stroke> strokes)
        {
            float length = 0f;
            foreach (var s in strokes) length += PathLength(s.points);
            return length;
        }

        private float PathLength(List<Vector3> points)
        {
            float d = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                d += Vector3.Distance(points[i - 1], points[i]);
            }
            return d;
        }
    }
}
