using UnityEngine;
using System.Collections.Generic;
using Game.Data;

namespace Game.Systems
{
    public class MagicSystem : MonoBehaviour
    {
        [Header("System References")]
        public List<MagicTemplate> availableTemplates = new List<MagicTemplate>();

        private void Start()
        {
            // 실제 프로젝트에서는 ScriptableObject 에셋을 Inspector에 끌어다 할당해야 하지만,
            // 테스트를 위해 각 마법 스크립트에서 템플릿을 생성하여 등록합니다.
            if (availableTemplates.Count == 0)
            {
                availableTemplates.Add(AquaArrow.CreateTemplate());
                availableTemplates.Add(Fireball.CreateTemplate());
                availableTemplates.Add(StoneEdge.CreateTemplate());
            }

            Debug.Log($"[MagicSystem] 마법 템플릿 로드 완료. 총 {availableTemplates.Count}개");
        }

        public void CastSpellFromWand(MagicTemplate magic, float similarity, Vector3 spawnPosition, Quaternion spawnRotation, Vector3 wandPosition = default)
        {
            if (magic == null) return;

            // 1. 해당 속성의 마법 프리팹을 찾거나, 매칭되는 컴포넌트를 가진 빈 게임오브젝트를 생성합니다.
            // (이 예제에서는 스크립트 이름과 클래스를 매핑하여 AddComponent로 동적 생성합니다)
            GameObject spellObj = new GameObject($"Spell_{magic.magicName}");
            spellObj.transform.position = spawnPosition;
            spellObj.transform.rotation = spawnRotation;

            IMagicSpell spellComponent = null;

            if (magic.spellType != null)
            {
                // --- spellType 기반 자동 디스패치 ---
                // 새 마법을 추가할 때 MagicSystem을 수정하지 않아도 됩니다.
                // 실제 시전 전, Earth 마법은 만든 위치를 조정합니다.
                if (magic.element == MagicElement.Earth)
                {
                    spellObj.transform.position = new Vector3(spawnPosition.x, 0, spawnPosition.z);
                    spellObj.transform.rotation = Quaternion.identity;
                }

                spellComponent = (IMagicSpell)spellObj.AddComponent(magic.spellType);
            }
            else
            {
                // --- Fallback: spellType이 없을 경우 (기존 이름 기반 분기 유지) ---
                // 이 분기는 Inspector에서 직접 MagicTemplate에 spellType을
                // 할당하지 못한 경우를 대비하는 호환성 코드입니다.
                if (magic.magicName == "아쿠아 애로우" || (magic.element == MagicElement.Water && magic.type == MagicType.Projectile))
                {
                    spellComponent = spellObj.AddComponent<AquaArrow>();
                }
                else if (magic.magicName == "파이어볼" || (magic.element == MagicElement.Fire && magic.type == MagicType.AreaOfEffect))
                {
                    spellComponent = spellObj.AddComponent<Fireball>();
                }
                else if (magic.magicName == "스톤엣지" || (magic.element == MagicElement.Earth && magic.type == MagicType.AreaOfEffect))
                {
                    spellObj.transform.position = new Vector3(spawnPosition.x, 0, spawnPosition.z);
                    spellObj.transform.rotation = Quaternion.identity;
                    spellComponent = spellObj.AddComponent<StoneEdge>();
                }
                else
                {
                    Debug.LogWarning($"[MagicSystem] '{magic.magicName}'에 해당하는 마법 스크립트를 찾을 수 없습니다. MagicTemplate.spellType을 설정하세요.");
                    Destroy(spellObj);
                    return;
                }
            }

            // 2. 초기화 (유사도에 비례한 위력 설정)
            spellComponent.Initialize(similarity);

            Debug.Log($"🎇 [MagicSystem] 완드에서 {magic.magicName} 발사! (유사도: {similarity * 100:F1}%)");
            
            // 시전 알림용 간단한 UI 플로팅 (옵션)
            // 텍스트는 항상 완드 끝 위치(wandPosition)에 표시. wandPosition이 미지정이면 spawnPosition 사용
            Vector3 textPos = (wandPosition != default) ? wandPosition : spawnPosition;
            ShowFloatingText(textPos, $"{magic.magicName}", magic.magicColor);
        }

        public void ShowNotification(string message)
        {
            Debug.Log($"[Notification] {message}");
            if (Camera.main != null)
            {
                ShowFloatingText(Camera.main.transform.position + Camera.main.transform.forward * 1.5f, message, Color.white);
            }
        }

        private void ShowFloatingText(Vector3 pos, string text, Color color)
        {
            GameObject txtObj = new GameObject("CastText");
            txtObj.transform.position = pos + Vector3.up * 0.5f;
            
            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.text = text;
            tm.color = color;
            tm.characterSize = 0.02f;
            tm.fontSize = 50;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            
            // 항상 카메라를 바라보게 하는 임시 스크립트
            var look = txtObj.AddComponent<BillboardText>();
            
            Destroy(txtObj, 1.5f);
        }
    }
}