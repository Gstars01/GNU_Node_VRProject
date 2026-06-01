using UnityEngine;
using Game.Data;

namespace Game.Systems
{
    /// <summary>
    /// 기본마법1 - 아쿠아 애로우 (Water)
    /// 데미지: 15 / 타겟팅: 단일 / 형태: 직사 투사체
    /// </summary>
    public class AquaArrow : MonoBehaviour, IMagicSpell
    {
        [Header("Stats")]
        public int   baseDamage   = 15;
        public float baseSpeed    = 25f;   // 이동 계산에 float 필요
        public float baseLifetime = 4f;    // Destroy 타이머에 float 필요

        /// <summary>에이밍 시 충돌점에 표시할 범위 반경 (m)</summary>
        public static float GetImpactRadius() => 0.3f;

        /// <summary>
        /// 아쿠아 애로우의 MagicTemplate을 생성합니다 (마법진: 정삼각형)
        /// </summary>
        public static MagicTemplate CreateTemplate()
        {
            float d = 1f;
            MagicTemplate t = ScriptableObject.CreateInstance<MagicTemplate>();
            t.magicName  = "아쿠아 애로우";
            t.element    = MagicElement.Water;
            t.type       = MagicType.Projectile;
            t.magicColor = new Color(0.2f, 0.6f, 1f);

            // 획1: 정삼각형
            Stroke s1 = new Stroke();
            s1.points.Add(new Vector3(0f, 1.5f, d));       // 상단 꼭짓점
            s1.points.Add(new Vector3(1.3f, -0.75f, d));   // 우측 하단
            s1.points.Add(new Vector3(-1.3f, -0.75f, d));  // 좌측 하단
            s1.points.Add(new Vector3(0f, 1.5f, d));       // 상단 꼭짓점 (제자리로 돌아옴)
            t.strokes.Add(s1);

            // 이 마법을 시전할 컴포넌트 타입 등록 (MagicSystem 하드코딩 제거용)
            t.spellType = typeof(AquaArrow);

            return t;
        }

        private int   currentDamage;
        private float currentSpeed;

        public void Initialize(float similarity)
        {
            float m = Mathf.Clamp01(similarity);
            currentDamage   = Mathf.RoundToInt(baseDamage * m);
            currentSpeed    = baseSpeed * m;
            float lifetime  = baseLifetime * m;

            // 투사체 비주얼: 화살 (Arrow)
            GameObject visual = new GameObject("AquaArrowVisual");
            visual.transform.SetParent(transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;

            Color waterColor = new Color(0.2f, 0.6f, 1f);

            // 1. 화살대 (Shaft) - 얇고 긴 실린더
            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(shaft.GetComponent<Collider>());
            shaft.transform.SetParent(visual.transform);
            shaft.transform.localPosition = new Vector3(0f, 0f, -0.1f);
            shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // 수평으로 눕히기
            shaft.transform.localScale = new Vector3(0.003f, 0.25f, 0.003f); // 극도로 얇은 두께 (3mm)
            MaterialUtils.ApplyColor(shaft.GetComponent<Renderer>(), waterColor);

            // 2. 화살촉 (Head) - 더 날카로운 원뿔
            GameObject head = new GameObject("ArrowHead");
            head.transform.SetParent(visual.transform);
            head.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            head.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // 앞을 향하도록 눕히기
            head.transform.localScale = new Vector3(0.02f, 0.15f, 0.02f); // 화살대 비례에 맞춰 더욱 슬림하고 선명하게
            
            MeshFilter mf = head.AddComponent<MeshFilter>();
            MeshRenderer mr = head.AddComponent<MeshRenderer>();
            mf.mesh = CreateConeMesh(12);
            MaterialUtils.ApplyColor(mr, waterColor);

            // 3. 화살 깃 (Fletching) - 깃털 2개 (십자 형태)
            GameObject wing1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(wing1.GetComponent<Collider>());
            wing1.transform.SetParent(visual.transform);
            wing1.transform.localPosition = new Vector3(0f, 0f, -0.32f);
            wing1.transform.localRotation = Quaternion.identity;
            wing1.transform.localScale = new Vector3(0.005f, 0.06f, 0.08f);
            MaterialUtils.ApplyColor(wing1.GetComponent<Renderer>(), waterColor);

            GameObject wing2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(wing2.GetComponent<Collider>());
            wing2.transform.SetParent(visual.transform);
            wing2.transform.localPosition = new Vector3(0f, 0f, -0.32f);
            wing2.transform.localRotation = Quaternion.identity;
            wing2.transform.localScale = new Vector3(0.06f, 0.005f, 0.08f);
            MaterialUtils.ApplyColor(wing2.GetComponent<Renderer>(), waterColor);

            // 디버그: 생성된 투사체 내부의 모든 MeshFilter 성분 로그 출력
            MeshFilter[] allMfs = GetComponentsInChildren<MeshFilter>(true);
            foreach (var mfObj in allMfs)
            {
                Debug.Log($"[AquaArrow Render Debug] GameObject: {mfObj.name}, Mesh: {mfObj.sharedMesh?.name}");
            }

            // 콜라이더 생성 직후 완드/플레이어와의 충돌 방지를 위해 잠시 비활성화
            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.radius    = 0.2f;
            col.isTrigger = true;
            col.enabled   = false;
            Invoke(nameof(EnableCollider), 0.1f);

            // Rigidbody (Kinematic 이동)
            Rigidbody rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity  = false;

            Destroy(gameObject, lifetime);
        }

        /// <summary>
        /// 코드로 원뿔(Cone) 메시를 생성합니다.
        /// </summary>
        private Mesh CreateConeMesh(int segments)
        {
            Mesh mesh = new Mesh();

            Vector3[] vertices = new Vector3[segments + 2];
            int[] triangles = new int[segments * 6];

            vertices[0] = new Vector3(0f, 1f, 0f);
            vertices[segments + 1] = Vector3.zero;

            float angleStep = 360f / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = Mathf.Deg2Rad * (i * angleStep);
                vertices[i + 1] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            }

            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                triangles[i * 3]     = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = next + 1;
            }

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

        private void Update()
        {
            transform.Translate(Vector3.forward * currentSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.CompareTag("MainCamera")) return;
            // 장비 및 플레이어 무시
            if (other.GetComponentInParent<Game.Equipment.Wand>() != null) return;
            if (other.GetComponentInParent<Game.Equipment.Scroll>() != null) return;
            if (other.GetComponentInParent<Game.Equipment.Brush>() != null) return;

            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                target.TakeDamage(currentDamage);
                Debug.Log($"[AquaArrow] {other.name}에게 {currentDamage} 데미지!");
            }
            Destroy(gameObject);
        }

        private void EnableCollider()
        {
            var col = GetComponent<SphereCollider>();
            if (col != null) col.enabled = true;
        }
    }
}
