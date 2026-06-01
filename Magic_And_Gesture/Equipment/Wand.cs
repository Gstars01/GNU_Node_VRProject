using UnityEngine;
using Game.Data;
using Game.Systems;

namespace Game.Equipment
{
    public class Wand : MonoBehaviour
    {
        [Header("Status")]
        public MagicTemplate loadedMagic;
        public float loadedSimilarity;
        public bool isHeldInHand = false;

        [Header("References")]
        public Transform firePoint; // 마법 발사 ?�치 (막�?�???
        [Tooltip("?�른??검지 ?�리�?버튼")]
        public UnityEngine.InputSystem.InputActionReference rightTriggerAction;
        [Tooltip("?�손 검지 ?�리�?버튼")]
        public UnityEngine.InputSystem.InputActionReference leftTriggerAction;
        private PlayerEquipment equipmentManager;
        private UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable grabInteractable;


        // 발사 ?�호�??�달???�벤??        public event System.Action OnWandActivated;
        // 마법 ?�전 ??UI ?�데?�트�??�한 ?�벤??        public event System.Action<MagicTemplate> OnMagicLoaded;
        public event System.Action OnMagicCleared;

        private void Awake()
        {
            // Wand 컴포?�트가 ?�식 ?�브?�트???�을 경우�??�비해 InParent�?찾습?�다.
            grabInteractable = GetComponentInParent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
            if (grabInteractable != null)
            {
                grabInteractable.throwOnDetach = false;
            }
            else
            {
                Debug.LogWarning("[Wand] XRGrabInteractable 컴포?�트�?찾을 ???�습?�다! ?�드 ?�크립트가 ?�바�??�브?�트??붙어?�는지 ?�인?�세??");
            }
        }

        private void Start()
        {
            equipmentManager = FindAnyObjectByType<PlayerEquipment>();
            if (firePoint == null) firePoint = transform; // 지???�되???�으�??�기 ?�신
        }

        private void OnEnable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.AddListener(OnSelectEntered);
                grabInteractable.selectExited.AddListener(OnSelectExited);
                grabInteractable.activated.AddListener(OnActivated);
            }

            // ?�리�??�션 ?�성??            if (rightTriggerAction != null && rightTriggerAction.action != null) rightTriggerAction.action.Enable();
            if (leftTriggerAction != null && leftTriggerAction.action != null) leftTriggerAction.action.Enable();
        }

        private void OnDisable()
        {
            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
                grabInteractable.selectExited.RemoveListener(OnSelectExited);
                grabInteractable.activated.RemoveListener(OnActivated);
            }
            // 주의: ?�리�??�션?� XR ?�스???�체가 공유?��?�?Disable ?�면 ???�니??
        }

        private void OnSelectEntered(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
        {
            isHeldInHand = true;
            // Rigidbody ?�태??XRGrabInteractable???�동 ?�???�네마틱 ????맞게 ?�동 관리합?�다.
        }

        private void OnSelectExited(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs args)
        {
            isHeldInHand = false;
            StartCoroutine(ReleaseRoutine());
        }

        private void OnActivated(UnityEngine.XR.Interaction.Toolkit.ActivateEventArgs args)
        {
            Debug.Log($"[Wand] OnActivated ?�벤??발생! loadedMagic={(loadedMagic != null ? loadedMagic.magicName : "?�음")}");
            OnWandActivated?.Invoke();
        }

        private void Update()
        {
            // ?�드�??�고 ?�을 ???�손 �??�느 쪽이???�리거�? ?�르�?발사
            if (!isHeldInHand) return;

            // XR ?�스?�이 공유 ?�션??비활?�화?????�으므�??�용 직전??강제 ?�성??            if (rightTriggerAction != null && rightTriggerAction.action != null && !rightTriggerAction.action.enabled)
                rightTriggerAction.action.Enable();
            if (leftTriggerAction != null && leftTriggerAction.action != null && !leftTriggerAction.action.enabled)
                leftTriggerAction.action.Enable();

            bool fired = false;
            if (rightTriggerAction != null && rightTriggerAction.action != null && rightTriggerAction.action.WasPressedThisFrame())
                fired = true;
            if (leftTriggerAction != null && leftTriggerAction.action != null && leftTriggerAction.action.WasPressedThisFrame())
                fired = true;

            if (fired)
            {
                Debug.Log($"[Wand] ?�리�?버튼 감�?! loadedMagic={(loadedMagic != null ? loadedMagic.magicName : "?�음")}");
                OnWandActivated?.Invoke();
            }
        }

        private System.Collections.IEnumerator ReleaseRoutine()
        {
            yield return new WaitForEndOfFrame();

            if (equipmentManager == null) equipmentManager = FindAnyObjectByType<PlayerEquipment>();

            Rigidbody rb = GetComponent<Rigidbody>();

            // ???�롯 근처(50cm)?�서�??�냅
            if (equipmentManager != null && equipmentManager.backSlot != null)
            {
                float dist = Vector3.Distance(transform.position, equipmentManager.backSlot.position);
                if (dist < 0.5f)
                {
                    transform.SetParent(equipmentManager.backSlot);
                    transform.localPosition = Vector3.zero;
                    transform.localRotation = Quaternion.identity;
                    if (rb != null) rb.isKinematic = true;
                    Debug.Log($"[Wand] ???�롯 ?�냅 ?�공! (거리: {dist:F2}m)");
                    yield break;
                }
            }

            // ?�롯 범위 밖이�??�어?�림
            transform.SetParent(null);
            if (rb != null) rb.isKinematic = false;
        }



        // ?��??�서 마법 초기?�용 (?�벤?�는 ?�언???�래?�에?�만 Invoke 가??
        public void ClearLoadedMagic()
        {
            loadedMagic = null;
            loadedSimilarity = 0f;
            OnMagicCleared?.Invoke();
        }

        // ?�드 ??Sphere Trigger)???�른 물체???�았????        private void OnTriggerEnter(Collider other)
        {
            // ?�크롤의 ?�떤 ?�식 콜라?�더???�아??부모의 Scroll 컴포?�트�?찾도�?InParent ?�용
            Scroll scroll = other.GetComponentInParent<Scroll>();
            if (scroll != null && scroll.memorizedMagic != null)
            {
                // ?�크롤에 ?�?�된 마법???�드???�전
                loadedMagic = scroll.memorizedMagic;
                loadedSimilarity = scroll.currentSimilarity;
                
                Debug.Log($"[Wand] {loadedMagic.magicName} ?�전 ?�료!");
                
                // ?�전 ???�크롤�? 마법???�모(?�괴)??                scroll.ConsumeMagic();
                
                // UI ?�데?�트 ?�벤??발생 (?�상 변�??�??WandCaster가 UI�??�시)
                OnMagicLoaded?.Invoke(loadedMagic);
            }
        }
    }
}
