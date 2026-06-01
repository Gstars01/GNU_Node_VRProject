using UnityEngine;

namespace Game.Equipment
{
    public class PlayerEquipment : MonoBehaviour
    {
        [Header("References")]
        public Transform headCamera; // 메인 카메라 (VR HMD)

        [Header("Slots")]
        public Transform leftWaistSlot;
        public Transform rightWaistSlot;
        public Transform backSlot;
        public Transform brushSlot; // 붓 전용 슬롯 (오른쪽 앞배)

        [Header("Offsets")]
        public Vector3 waistOffset = new Vector3(0.2f, -0.6f, 0f); // 머리 기준 허리 위치 (x는 좌우 폭)
        public Vector3 backOffset = new Vector3(0f, -0.3f, -0.2f); // 머리 기준 등 위치
        public Vector3 brushOffset = new Vector3(0.15f, -0.6f, 0.15f); // 붓 위치 (허리보다 앞쪽, 중앙에 가깝게)

        private void Awake()
        {
            // 참조가 하나도 없는 인스턴스는 무시 (중복 인스턴스 방지)
            if (headCamera == null && backSlot == null && brushSlot == null)
            {
                Debug.LogWarning($"[PlayerEquipment] 참조가 비어있는 인스턴스 → 컴포넌트 제거 ({gameObject.name})");
                Destroy(this);
                return;
            }
            
            Debug.Log($"[PlayerEquipment] Awake() 정상 실행! headCamera={headCamera != null}, backSlot={backSlot != null}, brushSlot={brushSlot != null}");
        }

        private System.Collections.IEnumerator Start()
        {
            // XR Interaction Toolkit이 완전히 초기화될 때까지 대기
            // (XRI가 Awake/OnEnable에서 Rigidbody 상태를 관리하므로 그 이후에 실행해야 함)
            yield return null; // 1프레임 대기
            yield return null; // 안전을 위해 2프레임 대기

            // 씬에서 Wand와 Brush를 자동으로 찾아 슬롯에 장착
            Wand wand = FindAnyObjectByType<Wand>();
            Brush brush = FindAnyObjectByType<Brush>();

            SnapToSlot(wand, backSlot, "Wand → backSlot");
            SnapToSlot(brush, brushSlot, "Brush → brushSlot");
        }

        private void SnapToSlot(MonoBehaviour equipment, Transform slot, string label)
        {
            if (equipment == null || slot == null)
            {
                if (equipment == null) Debug.LogWarning($"[PlayerEquipment] {label}: 장비를 찾을 수 없습니다!");
                if (slot == null) Debug.LogWarning($"[PlayerEquipment] {label}: 슬롯이 없습니다!");
                return;
            }

            // XRGrabInteractable의 throwOnDetach를 끄고 장착
            var grabInteractable = equipment.GetComponent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
            if (grabInteractable != null)
            {
                grabInteractable.throwOnDetach = false;
            }

            equipment.transform.SetParent(slot);
            equipment.transform.localPosition = Vector3.zero;
            equipment.transform.localRotation = Quaternion.identity;

            Rigidbody rb = equipment.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }

            Debug.Log($"[PlayerEquipment] ✅ {label} 장착 완료 (pos={slot.position})");
        }

        private void Update()
        {
            if (headCamera == null) return;

            // 허리 및 등 슬롯 위치 업데이트 (플레이어의 머리를 기준으로 몸통 위치 추정)
            // 카메라의 수평 회전(Yaw)만 가져와서 몸의 방향으로 삼습니다.
            Vector3 forward = headCamera.forward;
            forward.y = 0;
            forward.Normalize();
            if (forward.sqrMagnitude < 0.01f)
            {
                // 완전히 아래를 볼 때는 카메라의 up 벡터가 등 뒤를 향하므로 반대로 뒤집어야 정면이 됩니다.
                if (headCamera.forward.y < 0)
                    forward = -headCamera.up;
                else
                    forward = headCamera.up; // 위를 볼 때는 up 벡터가 정면을 향함
                
                forward.y = 0;
                forward.Normalize();
            }
            Quaternion bodyRotation = Quaternion.LookRotation(forward);

            // 좌/우 허리 슬롯 위치 갱신
            if (leftWaistSlot != null)
            {
                leftWaistSlot.position = headCamera.position + bodyRotation * new Vector3(-waistOffset.x, waistOffset.y, waistOffset.z);
                leftWaistSlot.rotation = bodyRotation;
            }

            if (rightWaistSlot != null)
            {
                rightWaistSlot.position = headCamera.position + bodyRotation * new Vector3(waistOffset.x, waistOffset.y, waistOffset.z);
                rightWaistSlot.rotation = bodyRotation;
            }

            // 등 슬롯 위치 갱신
            if (backSlot != null)
            {
                backSlot.position = headCamera.position + bodyRotation * backOffset;
                backSlot.rotation = bodyRotation;
            }

            // 붓 슬롯 위치 갱신
            if (brushSlot != null)
            {
                brushSlot.position = headCamera.position + bodyRotation * brushOffset;
                brushSlot.rotation = bodyRotation;
            }
        }
    }
}
