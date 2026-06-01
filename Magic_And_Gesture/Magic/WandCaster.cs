using UnityEngine;
using Game.Data;
using Game.Equipment;

namespace Game.Systems
{
    // 발사 방향 �??�택??(?�래??밖에 ?�언?�야 Header ?�러 ????
    public enum FireAxis { Forward, Up, Right }

    [RequireComponent(typeof(Wand))]
    public class WandCaster : MonoBehaviour
    {
        [Header("Aiming Graphics")]
        public LineRenderer trajectoryLine;
        public GameObject aoeMarkerPrefab;

        [Header("Fire Direction")]
        [Tooltip("?�드 기둥??Y�?방향(?�로)?�면 Up, Z�?방향?�면 Forward�??�택?�세??")]
        public FireAxis fireAxis = FireAxis.Up;

        [Header("Magic UI")]
        [Tooltip("?�드 ?�에 마법 ?�시??3D ?�브?�트 (Sprite ?�는 Cube ??. ?�전 ???�성?�되�?마법 ?�상?�로 변?�니??")]
        public GameObject magicIndicator;
        public Renderer magicIndicatorRenderer;

        private GameObject currentAoeMarker;
        private Wand wand;
        private MagicSystem magicSystem;

        private void Start()
        {
            wand = GetComponent<Wand>();
            magicSystem = FindAnyObjectByType<MagicSystem>();

            // ?�벤??구독
            wand.OnWandActivated += FireMagic;
            wand.OnMagicLoaded += ShowMagicIndicator;
            wand.OnMagicCleared += HideMagicIndicator;

            // Trajectory Line ?�동 ?�성 (미할????
            if (trajectoryLine == null)
            {
                trajectoryLine = gameObject.AddComponent<LineRenderer>();
                trajectoryLine.startWidth = 0.02f;
                trajectoryLine.endWidth   = 0.02f;
                trajectoryLine.positionCount = 2;
                trajectoryLine.material = new Material(Shader.Find("Sprites/Default"));
                trajectoryLine.startColor = new Color(1f, 1f, 1f, 0.5f);
                trajectoryLine.endColor   = new Color(1f, 1f, 1f, 0.1f);
                trajectoryLine.enabled = false;
            }

            // AoE 마커 ?�동 ?�성 (미할????
            if (aoeMarkerPrefab == null && currentAoeMarker == null)
            {
                currentAoeMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                currentAoeMarker.name = "AoE_Marker";
                currentAoeMarker.transform.localScale = new Vector3(4f, 0.05f, 4f);
                Destroy(currentAoeMarker.GetComponent<Collider>());
                Renderer mr = currentAoeMarker.GetComponent<Renderer>();
                Material mat = new Material(Shader.Find("Sprites/Default"));
                mat.color = new Color(1f, 0.3f, 0f, 0.3f);
                mr.material = mat;
                currentAoeMarker.SetActive(false);
            }
            else if (aoeMarkerPrefab != null)
            {
                currentAoeMarker = Instantiate(aoeMarkerPrefab);
                currentAoeMarker.SetActive(false);
            }

            // ?�디케?�터 초기 ?��?
            if (magicIndicator != null) magicIndicator.SetActive(false);
        }

        private void OnDestroy()
        {
            if (wand != null)
            {
                wand.OnWandActivated -= FireMagic;
                wand.OnMagicLoaded -= ShowMagicIndicator;
                wand.OnMagicCleared -= HideMagicIndicator;
            }
        }

        private void Update()
        {
            UpdateAimingGraphics();
        }

        private Vector3 GetFireDirection()
        {
            switch (fireAxis)
            {
                case FireAxis.Up:    return wand.firePoint.up;
                case FireAxis.Right: return wand.firePoint.right;
                default:             return wand.firePoint.forward;
            }
        }

        private void UpdateAimingGraphics()
        {
            if (!wand.isHeldInHand || wand.loadedMagic == null)
            {
                HideAimingGraphics();
                return;
            }

            Vector3 origin    = wand.firePoint.position;
            Vector3 direction = GetFireDirection();
            Color magicColor  = wand.loadedMagic.magicColor;

            // ?�이캐스?? 마법 궤도가 충돌?�는 지???�색
            RaycastHit hit;
            bool hasHit = Physics.Raycast(origin, direction, out hit, 50f);
            Vector3 endPoint = hasHit ? hit.point : origin + direction * 50f;

            // ??궤도???�시 (모든 마법 공통)
            if (trajectoryLine != null)
            {
                trajectoryLine.enabled = true;
                trajectoryLine.startColor = new Color(magicColor.r, magicColor.g, magicColor.b, 0.6f);
                trajectoryLine.endColor   = new Color(magicColor.r, magicColor.g, magicColor.b, 0.15f);
                trajectoryLine.SetPosition(0, origin);
                trajectoryLine.SetPosition(1, endPoint);
            }

            // ??충돌면에 범위 마커 ?�시
            if (currentAoeMarker != null)
            {
                if (hasHit)
                {
                    // 마법�?충돌 범위 반경
                    float impactRadius = GetImpactRadiusByElement(wand.loadedMagic.element);
                    float markerDiameter = impactRadius * 2f;

                    currentAoeMarker.SetActive(true);
                    currentAoeMarker.transform.position = hit.point + hit.normal * 0.02f; // ?�면?�서 ?�짝 ?��?
                    currentAoeMarker.transform.rotation =
                        Quaternion.LookRotation(hit.normal) * Quaternion.Euler(90, 0, 0);
                    currentAoeMarker.transform.localScale = new Vector3(markerDiameter, 0.05f, markerDiameter);

                    // 마법 ?�상 ?�용
                    Renderer mr = currentAoeMarker.GetComponent<Renderer>();
                    if (mr != null)
                    {
                        mr.material.color = new Color(magicColor.r, magicColor.g, magicColor.b, 0.3f);
                    }
                }
                else
                {
                    currentAoeMarker.SetActive(false);
                }
            }
        }

        /// <summary>
        /// 마법 ?�성�??�격 범위 반경??반환?�니??
        /// </summary>
        private float GetImpactRadiusByElement(MagicElement element)
        {
            switch (element)
            {
                case MagicElement.Water: return AquaArrow.GetImpactRadius();
                case MagicElement.Fire:  return Fireball.GetImpactRadius();
                case MagicElement.Earth: return StoneEdge.GetImpactRadius();
                default:                 return 0.3f;
            }
        }

        private void HideAimingGraphics()
        {
            if (trajectoryLine != null) trajectoryLine.enabled = false;
            if (currentAoeMarker != null) currentAoeMarker.SetActive(false);
        }

        // 마법 ?�전 ?? ?�디케?�터 ?�브?�트�?켜고 마법 ?�상?�로 변�?        private void ShowMagicIndicator(MagicTemplate magic)
        {
            if (magicIndicator != null)
            {
                magicIndicator.SetActive(true);
                if (magicIndicatorRenderer != null)
                {
                    magicIndicatorRenderer.material.color = magic.magicColor;
                }
            }
        }

        // 마법 ?�용 ?? ?�디케?�터 ?��?
        private void HideMagicIndicator()
        {
            if (magicIndicator != null) magicIndicator.SetActive(false);
        }

        public void FireMagic()
        {
            if (wand.loadedMagic == null)
            {
                Debug.LogWarning("[WandCaster] ?�전??마법???�습?�다.");
                return;
            }

            Debug.Log($"[WandCaster] {wand.loadedMagic.magicName} 발사!");

            // Start()?�서 �?찾았??경우�??�비한 ?�탐??            if (magicSystem == null) magicSystem = FindAnyObjectByType<MagicSystem>();

            if (magicSystem != null)
            {
                Vector3    fireDir  = GetFireDirection();
                Vector3    spawnPos = wand.firePoint.position + fireDir * 0.5f; // ?�드 ??0.5m ?�에???�성
                Quaternion spawnRot = Quaternion.LookRotation(fireDir);

                // Earth 마법?� ?�드가 가리키??지면에??직접 발동
                if (wand.loadedMagic.element == MagicElement.Earth)
                {
                    RaycastHit hit;
                    if (Physics.Raycast(wand.firePoint.position, fireDir, out hit, 50f))
                    {
                        spawnPos = hit.point;
                    }
                    spawnRot = Quaternion.identity;
                }

                magicSystem.CastSpellFromWand(wand.loadedMagic, wand.loadedSimilarity, spawnPos, spawnRot);
            }
            else
            {
                Debug.LogError("[WandCaster] MagicSystem??찾을 ???�습?�다! ?�에 MagicSystem ?�크립트가 ?�는지 ?�인?�세??");
            }

            // 발사 ??초기??            wand.ClearLoadedMagic();
            HideAimingGraphics();
            HideMagicIndicator();
        }
    }
}
