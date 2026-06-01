using UnityEngine;
using Game.Equipment;
using Game.Systems;

/// <summary>
/// [선택사항] 게임 시작 시 추가 초기화가 필요한 경우 사용.
/// PlayerEquipment가 자체적으로 장비 장착을 처리하므로, 이 스크립트는 
/// XR Input Action 활성화 등 추가 작업이 필요할 때만 씬에 추가하세요.
/// 
/// ▶ 씬에 추가하지 않아도 기본 기능은 정상 작동합니다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameInitializer : MonoBehaviour
{
    private void Awake()
    {
        Debug.Log("[GameInitializer] ===== 추가 초기화 시작 =====");

        // XR Input Action 강제 활성화
        Wand wand = FindAnyObjectByType<Wand>();
        if (wand != null)
        {
            if (wand.rightTriggerAction != null && wand.rightTriggerAction.action != null)
                wand.rightTriggerAction.action.Enable();
            if (wand.leftTriggerAction != null && wand.leftTriggerAction.action != null)
                wand.leftTriggerAction.action.Enable();
            Debug.Log("[GameInitializer] ✅ 트리거 액션 활성화 완료");
        }

        Debug.Log("[GameInitializer] ===== 추가 초기화 완료 =====");
    }
}
