using UnityEngine;
using Game.Data;

namespace Game.Systems
{
    /// <summary>
    /// 기본마법2 - 파이어볼 (Fire)
    /// 데미지: 8 / 타겟팅: 범위 / 형태: 불덩어리(투사체)
    /// </summary>
    public class Fireball : MonoBehaviour, IMagicSpell
    {
        [Header("Stats")]
        public int   baseDamage   = 8;
        public float baseSpeed    = 6f;    // 이동 계산에 float 필요
        public float baseRadius   = 0.5f;  // 기존 1f에서 0.5배(0.5m)로 감소
        public float baseLifetime = 3f;    // Destroy 타이머에 float 필요

        /// <summary>에이밍 시 충돌점에 표시할 폭발 범위 반경 (m)</summary>
        public static float GetImpactRadius() => 0.5f; // 기존 1.0f에서 0.5f로 감소

        /// <summary>
        /// 파이어볼의 MagicTemplate을 생성합니다 (마법진: 원형 ○)
        /// </summary>
        public static MagicTemplate CreateTemplate()
        {
            float d = 1f;
            MagicTemplate t = ScriptableObject.CreateInstance<MagicTemplate>();
            t.magicName  = "파이어볼";
            t.element    = MagicElement.Fire;
            t.type       = MagicType.AreaOfEffect;
            t.magicColor = new Color(1f, 0.3f, 0f);

            // 획1: 원형
            Stroke s1 = new Stroke();
            for (int i = 0; i <= 24; i++)
            {
                float angle = i * Mathf.PI * 2f / 24;
                s1.points.Add(new Vector3(Mathf.Cos(angle) * 2f, Mathf.Sin(angle) * 2f, d));
            }
            t.strokes.Add(s1);

            // 이 마법을 시전할 컴포넌트 타입 등록 (MagicSystem 하드코딩 제거용)
            t.spellType = typeof(Fireball);

            return t;
        }

        private int   currentDamage;
        private float currentSpeed;
        private float currentRadius; // float로 변경
        private bool  exploded = false;

        public void Initialize(float similarity)
        {
            float m = Mathf.Clamp01(similarity);
            currentDamage   = Mathf.RoundToInt(baseDamage * m);
            currentSpeed    = baseSpeed * m;
            currentRadius   = baseRadius * m; // float 연산 유지
            float lifetime  = baseLifetime * m;

            // 불 덩어리 비주얼: 빨간-주황 구체
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            visual.transform.SetParent(transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale    = Vector3.one * 0.2f;
            Renderer r = visual.GetComponent<Renderer>();
            MaterialUtils.ApplyColor(r, new Color(1f, 0.3f, 0f));
            Destroy(visual.GetComponent<Collider>());

            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.radius    = 0.15f;
            col.isTrigger = true;
            col.enabled   = false;
            Invoke(nameof(EnableCollider), 0.1f);

            Rigidbody rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity  = false;

            Destroy(gameObject, lifetime);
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
            if (exploded) return;
            exploded = true;
            Explode();
        }

        private void Explode()
        {
            // 폭발 범위 내 대상 검색
            Collider[] hits = Physics.OverlapSphere(transform.position, currentRadius);
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Player") || hit.CompareTag("MainCamera")) continue;
                IDamageable target = hit.GetComponentInParent<IDamageable>();
                target?.TakeDamage(currentDamage);
            }
            Debug.Log($"[Fireball] 반경 {currentRadius}m 폭발! 데미지: {currentDamage}");

            // 폭발 이펙트 비주얼
            GameObject fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fx.transform.position = transform.position;
            Destroy(fx.GetComponent<Collider>());
            Renderer r = fx.GetComponent<Renderer>();
            MaterialUtils.ApplyColor(r, new Color(1f, 0.5f, 0f, 0.7f));
            fx.transform.localScale = Vector3.one * currentRadius * 2f;
            Destroy(fx, 0.3f);

            Destroy(gameObject);
        }

        private void EnableCollider()
        {
            var col = GetComponent<SphereCollider>();
            if (col != null) col.enabled = true;
        }
    }
}
