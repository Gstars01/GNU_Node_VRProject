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
        public static float GetImpactRadius() => 2f;

        /// <summary>
        /// 스톤엣지의 MagicTemplate을 생성합니다 (마법진: 지그재그 W)
        /// </summary>
        public static MagicTemplate CreateTemplate()
        {
            float d = 1f;
            MagicTemplate t = ScriptableObject.CreateInstance<MagicTemplate>();
            t.magicName  = "스톤엣지";
            t.element    = MagicElement.Earth;
            t.type       = MagicType.AreaOfEffect;
            t.magicColor = new Color(0.6f, 0.4f, 0.2f);

            // 획1: W 모양 (지그재그)
            Stroke s1 = new Stroke();
            s1.points.Add(new Vector3(-1.5f,  1f, d));
            s1.points.Add(new Vector3(-0.5f, -1f, d));
            s1.points.Add(new Vector3( 0f,    1f, d));
            s1.points.Add(new Vector3( 0.5f, -1f, d));
            s1.points.Add(new Vector3( 1.5f,  1f, d));
            t.strokes.Add(s1);

            return t;
        }

        private int currentDamage;
        private int currentRadius;

        public void Initialize(float similarity)
        {
            float m = Mathf.Clamp01(similarity);
            currentDamage  = Mathf.RoundToInt(baseDamage * m);
            currentRadius  = Mathf.RoundToInt(baseRadius * m);
            float lifetime = baseLifetime * m;

            // 지면에 돌기둥 여러 개 솟아나는 연출
            for (int i = 0; i < 6; i++)
            {
                Vector2 randomCircle = Random.insideUnitCircle * (currentRadius * 0.8f);
                Vector3 localPos = new Vector3(randomCircle.x, 0f, randomCircle.y);

                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.transform.SetParent(transform);
                pillar.transform.localPosition = localPos;

                float w = Random.Range(0.4f, 0.8f);
                float h = Random.Range(1.5f, 3.0f);
                // 기둥의 아랫면이 y=0에 오도록 중심을 높이의 절반 위로 올림
                pillar.transform.localPosition += new Vector3(0, h * 0.5f, 0);
                pillar.transform.localScale = new Vector3(w, h, w);
                pillar.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);

                Renderer r = pillar.GetComponent<Renderer>();
                MaterialUtils.ApplyColor(r, new Color(0.5f, 0.4f, 0.3f));
                
                Destroy(pillar.GetComponent<Collider>());
            }

            // 전체 충돌 영역
            SphereCollider col = gameObject.AddComponent<SphereCollider>();
            col.radius = currentRadius;
            col.isTrigger = true;

            Destroy(gameObject, lifetime);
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
