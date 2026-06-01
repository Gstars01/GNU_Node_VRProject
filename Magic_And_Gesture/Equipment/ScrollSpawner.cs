using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace Game.Equipment
{
    public class ScrollSpawner : MonoBehaviour
    {
        [Header("Settings")]
        public GameObject scrollPrefab;

        private GameObject currentSpawned;
        private GameObject trackedEmptyScroll;

        private void Start()
        {
            if (scrollPrefab != null)
            {
                SpawnNext();
            }
            else
            {
                Debug.LogWarning("[ScrollSpawner] Scroll Prefab이 할당되지 않았습니다.");
            }
        }

        private void SpawnNext()
        {
            // 새 스크롤 생성 (현재 스포너의 위치/회전과 동일하게, 자식으로 배치)
            currentSpawned = Instantiate(scrollPrefab, transform.position, transform.rotation, transform);
            
            // 바닥으로 떨어지지 않게 고정
            Rigidbody rb = currentSpawned.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            // 누군가 잡는 이벤트를 감지
            XRGrabInteractable interactable = currentSpawned.GetComponent<XRGrabInteractable>();
            if (interactable != null)
            {
                interactable.selectEntered.AddListener(OnGrabbed);
            }
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            // 잡는 순간 리스너 해제 (더 이상 스포너가 관리하지 않음)
            XRGrabInteractable interactable = currentSpawned.GetComponent<XRGrabInteractable>();
            if (interactable != null)
            {
                interactable.selectEntered.RemoveListener(OnGrabbed);
            }

            // 1. 이전에 꺼냈던 빈 스크롤이 아직 월드에 존재하는지 확인
            if (trackedEmptyScroll != null)
            {
                Scroll previousScroll = trackedEmptyScroll.GetComponent<Scroll>();
                // 마법이 장전되지 않은 상태(빈 스크롤)라면 삭제
                if (previousScroll != null && previousScroll.memorizedMagic == null)
                {
                    Debug.Log("[ScrollSpawner] 이전 빈 스크롤을 삭제합니다.");
                    Destroy(trackedEmptyScroll);
                }
            }

            // 2. 방금 잡은 스크롤을 새로운 추적 대상으로 갱신
            trackedEmptyScroll = currentSpawned;

            // 3. 스크롤을 스포너(허리)에서 분리
            currentSpawned.transform.SetParent(null);
            
            // 4. 스포너에 다음 빈 스크롤 리필
            SpawnNext();
        }
    }
}
