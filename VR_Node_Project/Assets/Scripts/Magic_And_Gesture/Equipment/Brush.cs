using UnityEngine;

namespace Game.Equipment
{
    public class Brush : MonoBehaviour
    {
        [Header("References")]
        public Transform brushTip; // 붓끝 위치
        
        private Scroll currentScroll;
        private System.Collections.Generic.HashSet<Collider> activeColliders = new System.Collections.Generic.HashSet<Collider>();

        private PlayerEquipment equipmentManager;
        private UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable grabInteractable;
        
        private bool isHeldInHand = false;

        private void Awake()
        {
            grabInteractable = GetComponent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
            if (grabInteractable != null)
            {
                grabInteractable.throwOnDetach = false;
            }
        }

        private void Start()
        {
            equipmentManager = FindAnyObjectByType<PlayerEquipment>();
        }

        private void OnEnable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.selectExited.AddListener(OnSelectExited);
                grabInteractable.selectEntered.AddListener(OnSelectEntered);
            }
        }

        private void OnDisable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.selectExited.RemoveListener(OnSelectExited);
                grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
            }
        }

        private void OnSelectEntered(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
        {
            isHeldInHand = true;
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false;
        }

        private void OnSelectExited(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs args)
        {
            isHeldInHand = false;
            StartCoroutine(ReleaseRoutine());
        }

        private System.Collections.IEnumerator ReleaseRoutine()
        {
            yield return new WaitForEndOfFrame();

            if (equipmentManager == null) equipmentManager = FindAnyObjectByType<PlayerEquipment>();

            Rigidbody rb = GetComponent<Rigidbody>();

            // 붓 슬롯 근처(30cm)에서만 스냅
            if (equipmentManager != null && equipmentManager.brushSlot != null)
            {
                float dist = Vector3.Distance(transform.position, equipmentManager.brushSlot.position);
                if (dist < 0.3f)
                {
                    transform.SetParent(equipmentManager.brushSlot);
                    transform.localPosition = Vector3.zero;
                    transform.localRotation = Quaternion.identity;
                    if (rb != null) rb.isKinematic = true;
                    Debug.Log($"[Brush] 붓 슬롯 스냅 성공! (거리: {dist:F2}m)");
                    yield break;
                }
            }

            // 슬롯 범위 밖이면 떨어뜨림
            transform.SetParent(null);
            if (rb != null) rb.isKinematic = false;
        }

        private void Update()
        {
            // VR 기기의 주사율(프레임)에 맞춰 부드럽게 점을 찍기 위해 Update에서 처리합니다.
            // 물리 엔진(FixedUpdate)의 타이밍 불일치로 인한 삐죽 튀어나오는 현상을 방지합니다.
            if (isHeldInHand && currentScroll != null && activeColliders.Count > 0)
            {
                currentScroll.AddPoint(brushTip.position);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            Scroll scroll = other.GetComponentInParent<Scroll>();
            if (scroll != null && scroll.currentState == Scroll.ScrollState.FixedInAir)
            {
                activeColliders.Add(other);
                if (currentScroll == null)
                {
                    currentScroll = scroll;
                    currentScroll.StartDrawing();
                }
            }
        }

        private void OnTriggerExit(Collider other)
        {
            Scroll scroll = other.GetComponentInParent<Scroll>();
            if (scroll != null)
            {
                activeColliders.Remove(other);
                
                // 모든 콜라이더에서 완전히 빠져나왔을 때만 종료
                if (activeColliders.Count == 0 && scroll == currentScroll)
                {
                    currentScroll.EndDrawing();
                    currentScroll = null;
                }
            }
        }
    }
}
