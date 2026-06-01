using UnityEngine;
using Game.Data;
using System.Collections.Generic;

namespace Game.Systems
{
    /// <summary>
    /// 기본마법3 - 스톤엣지 (Earth)
    /// 데미지: 5 / 타겟팅: 범위 / 형태: 지면 범위즉발
    /// </summary>
    public class StoneEdge : MonoBehaviour, IMagicSpell
    {
        [Header("Stats")]
        public int   baseDamage   = 5;
        public int   baseRadius   = 2;
        public float baseLifetime = 5f;    // Destroy 타이머에 float 필요
        public float stunDuration = 3f;

        /// <summary>에이밍 시 지면에 표시할 범위 반경 (m)</summary>
        public static float GetImpactRadius() => 0.5f;

        /// <summary>
        /// 스톤엣지의 MagicTemplate을 생성합니다 (마법진: 정사각형)
        /// </summary>
        public static MagicTemplate CreateTemplate()
        {
            float d = 1f;
            MagicTemplate t = ScriptableObject.CreateInstance<MagicTemplate>();
            t.magicName  = "스톤엣지";
            t.element    = MagicElement.Earth;
            t.type       = MagicType.AreaOfEffect;
            t.magicColor = new Color(0.6f, 0.4f, 0.2f);

            // 획1: 정사각형
            Stroke s1 = new Stroke();
            s1.points.Add(new Vector3(-1.2f,  1.2f, d));  // 좌측 상단
            s1.points.Add(new Vector3( 1.2f,  1.2f, d));  // 우측 상단
            s1.points.Add(new Vector3( 1.2f, -1.2f, d));  // 우측 하단
            s1.points.Add(new Vector3(-1.2f, -1.2f, d));  // 좌측 하단
            s1.points.Add(new Vector3(-1.2f,  1.2f, d));  // 좌측 상단 (루프 닫기)
            t.strokes.Add(s1);

            // 이 마법을 시전할 컴포넌트 타입 등록 (MagicSystem 하드코딩 제거용)
            t.spellType = typeof(StoneEdge);

            return t;
        }

        private int currentDamage;
        private int currentRadius;
        private List<ConeData> coneDataList = new List<ConeData>();

        private struct ConeData
        {
            public Transform tr;
            public Vector3 targetPos;
            public float delay;
            public float duration;
        }

        public void Initialize(float similarity)
        {
            float m = Mathf.Clamp01(similarity);
            currentDamage  = Mathf.RoundToInt(baseDamage * m);
            currentRadius  = Mathf.RoundToInt(baseRadius * m);
            float lifetime = baseLifetime * m;

            // 범위 내 여러 원뿔이 바닥에서 각기 다른 각도로 솟아오르는 연출
            int coneCount = 8;
            for (int i = 0; i < coneCount; i++)
            {
                // 범위 내 랜덤 위치
                Vector2 randomCircle = Random.insideUnitCircle * (currentRadius * 0.8f * 0.3f);
                Vector3 basePos = new Vector3(randomCircle.x, 0f, randomCircle.y);

                // 원뿔 생성
                GameObject cone = new GameObject($"StoneCone_{i}");
                cone.transform.SetParent(transform);

                // Mesh 기반 원뿔 생성
                MeshFilter mf = cone.AddComponent<MeshFilter>();
                MeshRenderer mr = cone.AddComponent<MeshRenderer>();
                mf.mesh = CreateConeMesh(12);

                MaterialUtils.ApplyColor(mr, new Color(0.6f, 0.4f, 0.2f));

                // 크기: 밑면 넓고 높이 큰 원뿔
                float coneRadius = Random.Range(0.15f, 0.25f);
                float coneHeight = Random.Range(0.6f, 1.2f);
                cone.transform.localScale = new Vector3(coneRadius, coneHeight, coneRadius);

                // 각도: 수직에서 약간 기울어진 방향
                float tiltX = Random.Range(-25f, 25f);
                float tiltZ = Random.Range(-25f, 25f);
                float rotY  = Random.Range(0f, 360f);
                cone.transform.localRotation = Quaternion.Euler(tiltX, rotY, tiltZ);

                // 시작: 원뿔 전체가 지면(y=0) 아래에 완전히 숨겨짐
                Vector3 hiddenPos = basePos + new Vector3(0, -coneHeight * 1.3f, 0);
                cone.transform.localPosition = hiddenPos;

                // 도착: 밑면 절반이 땅속에 박히고 윗부분이 크게 솟아오름
                Vector3 targetPos = basePos + new Vector3(0, -coneHeight * 0.4f, 0);

                coneDataList.Add(new ConeData
                {
                    tr = cone.transform,
                    targetPos = targetPos,
                    delay = i * 0.06f,
                    duration = 0.2f
                });
            }

            // 솟아오르기 애니메이션 시작
            StartCoroutine(RiseAnimation());

            // 전체 충돌 영역
            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.radius = currentRadius * 0.3f;
            col.isTrigger = true;

            Destroy(gameObject, lifetime);
        }

        private System.Collections.IEnumerator RiseAnimation()
        {
            foreach (var data in coneDataList)
            {
                StartCoroutine(RiseSingleCone(data));
                yield return new WaitForSeconds(data.delay > 0 ? data.delay : 0.01f);
            }
        }

        private System.Collections.IEnumerator RiseSingleCone(ConeData data)
        {
            if (data.tr == null) yield break;

            Vector3 startPos = data.tr.localPosition;
            float elapsed = 0f;

            while (elapsed < data.duration)
            {
                if (data.tr == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / data.duration);
                // EaseOut 커브로 처음엔 빠르게, 끝에 감속하며 멈추는 느낌
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                data.tr.localPosition = Vector3.Lerp(startPos, data.targetPos, eased);
                yield return null;
            }

            if (data.tr != null)
                data.tr.localPosition = data.targetPos;
        }

        /// <summary>
        /// 코드로 원뿔(Cone) 메시를 생성합니다.
        /// 밑면 반지름 1, 높이 1 기준. Scale로 실제 크기를 조절합니다.
        /// </summary>
        private Mesh CreateConeMesh(int segments)
        {
            Mesh mesh = new Mesh();

            // 꼭짓점: 밑면 원 + 중심 + 꼭대기
            Vector3[] vertices = new Vector3[segments + 2];
            int[] triangles = new int[segments * 6]; // 옆면 + 밑면

            // 꼭대기 (뾰족한 끝)
            vertices[0] = new Vector3(0f, 1f, 0f);
            // 밑면 중심
            vertices[segments + 1] = Vector3.zero;

            float angleStep = 360f / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = Mathf.Deg2Rad * (i * angleStep);
                vertices[i + 1] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            }

            // 옆면 삼각형 (꼭대기 → 밑면 i → 밑면 i+1)
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                triangles[i * 3]     = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = next + 1;
            }

            // 밑면 삼각형 (밑면 중심 → 밑면 i+1 → 밑면 i) (뒤집어서 아래를 보게)
            int offset = segments * 3;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                triangles[offset + i * 3]     = segments + 1;
                triangles[offset + i * 3 + 1] = next + 1;
                triangles[offset + i * 3 + 2] = i + 1;
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            return mesh;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.CompareTag("MainCamera")) return;
            // 장비 무시
            if (other.GetComponentInParent<Game.Equipment.Wand>() != null) return;
            if (other.GetComponentInParent<Game.Equipment.Scroll>() != null) return;
            if (other.GetComponentInParent<Game.Equipment.Brush>() != null) return;

            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                target.TakeDamage(currentDamage);
                Debug.Log($"[StoneEdge] {other.name}에게 {currentDamage} 데미지! (반경 {currentRadius}m)");
            }
        }
    }
}
