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
        /// 아쿠아 애로우의 MagicTemplate을 생성합니다 (마법진: 세로선 ↑ + 화살촉 V)
        /// </summary>
        public static MagicTemplate CreateTemplate()
        {
            float d = 1f;
            MagicTemplate t = ScriptableObject.CreateInstance<MagicTemplate>();
            t.magicName  = "아쿠아 애로우";
            t.element    = MagicElement.Water;
            t.type       = MagicType.Projectile;
            t.magicColor = new Color(0.2f, 0.6f, 1f);

            // 획1: 세로선
            Stroke s1 = new Stroke();
            s1.points.Add(new Vector3(0f, -2f, d));
            s1.points.Add(new Vector3(0f,  2f, d));
            t.strokes.Add(s1);

            // 획2: 화살촉
            Stroke s2 = new Stroke();
            s2.points.Add(new Vector3(-0.7f, 1.3f, d));
            s2.points.Add(new Vector3( 0f,   2f,   d));
            s2.points.Add(new Vector3( 0.7f, 1.3f, d));
            t.strokes.Add(s2);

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

            // 투사체 비주얼: 파란 캡슐
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.transform.SetParent(transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            visual.transform.localScale    = new Vector3(0.15f, 0.6f, 0.15f);
            Renderer r = visual.GetComponent<Renderer>();
            MaterialUtils.ApplyColor(r, new Color(0.2f, 0.6f, 1f));
            Destroy(visual.GetComponent<Collider>());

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
