using UnityEngine;
using Game.Data;
using Game.Equipment;

namespace Game.Systems
{
    // 諛쒖궗 諛⑺뼢 占??占쏀깮??(?占쎈옒??諛뽰뿉 ?占쎌뼵?占쎌빞 Header ?占쎈윭 ????
    public enum FireAxis { Forward, Up, Right }

    [RequireComponent(typeof(Wand))]
    public class WandCaster : MonoBehaviour
    {
        [Header("Aiming Graphics")]
        public LineRenderer trajectoryLine;
        public GameObject aoeMarkerPrefab;

        [Header("Fire Direction")]
        [Tooltip("?占쎈뱶 湲곕뫁??Y占?諛⑺뼢(?占쎈줈)?占쎈㈃ Up, Z占?諛⑺뼢?占쎈㈃ Forward占??占쏀깮?占쎌꽭??")]
        public FireAxis fireAxis = FireAxis.Up;

        [Header("Magic UI")]
        [Tooltip("?占쎈뱶 ?占쎌뿉 留덈쾿 ?占쎌떆??3D ?占쎈툕?占쏀듃 (Sprite ?占쎈뒗 Cube ??. ?占쎌쟾 ???占쎌꽦?占쎈릺占?留덈쾿 ?占쎌긽?占쎈줈 蹂?占쎈땲??")]
        public GameObject magicIndicator;
        public Renderer magicIndicatorRenderer;

        private GameObject flatAoeMarker;
        private GameObject sphereAoeMarker;
        private Wand wand;
        private MagicSystem magicSystem;

        private void Start()
        {
            wand = GetComponent<Wand>();
            magicSystem = FindAnyObjectByType<MagicSystem>();

            // ?占쎈깽??援щ룆
            wand.OnWandActivated += FireMagic;
            wand.OnMagicLoaded += ShowMagicIndicator;
            wand.OnMagicCleared += HideMagicIndicator;

            // Trajectory Line ?占쎈룞 ?占쎌꽦 (誘명븷????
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

            // AoE 留덉빱 ?占쎈룞 ?占쎌꽦 (誘명븷????
            if (aoeMarkerPrefab == null && flatAoeMarker == null)
            {
                flatAoeMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                flatAoeMarker.name = "AoE_Marker_Flat";
                flatAoeMarker.transform.localScale = new Vector3(4f, 0.05f, 4f);
                Destroy(flatAoeMarker.GetComponent<Collider>());
                Renderer mr = flatAoeMarker.GetComponent<Renderer>();
                Material mat = new Material(Shader.Find("Sprites/Default"));
                mat.color = new Color(1f, 0.3f, 0f, 0.3f);
                mr.material = mat;
                flatAoeMarker.SetActive(false);
            }
            else if (aoeMarkerPrefab != null)
            {
                flatAoeMarker = Instantiate(aoeMarkerPrefab);
                flatAoeMarker.SetActive(false);
            }

            // ?占쎈뵒耳?占쏀꽣 珥덇린 ?占쏙옙?
            // 2. sphereAoeMarker (3D Sphere - 파이어볼용) 자동 생성
            sphereAoeMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphereAoeMarker.name = "AoE_Marker_Sphere";
            Destroy(sphereAoeMarker.GetComponent<Collider>());
            Renderer mrSphere = sphereAoeMarker.GetComponent<Renderer>();
            Material matSphere = new Material(Shader.Find("Sprites/Default"));
            matSphere.color = new Color(1f, 0.3f, 0f, 0.3f);
            mrSphere.material = matSphere;
            sphereAoeMarker.SetActive(false);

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

            // ?占쎌씠罹먯뒪?? 留덈쾿 沅ㅻ룄媛 異⑸룎?占쎈뒗 吏???占쎌깋
            RaycastHit hit;
            bool hasHit = Physics.Raycast(origin, direction, out hit, 50f);
            Vector3 endPoint = hasHit ? hit.point : origin + direction * 50f;

            // ??沅ㅻ룄???占쎌떆 (紐⑤뱺 留덈쾿 怨듯넻)
            if (trajectoryLine != null)
            {
                trajectoryLine.enabled = true;
                trajectoryLine.startColor = new Color(magicColor.r, magicColor.g, magicColor.b, 0.6f);
                trajectoryLine.endColor   = new Color(magicColor.r, magicColor.g, magicColor.b, 0.15f);
                trajectoryLine.SetPosition(0, origin);
                trajectoryLine.SetPosition(1, endPoint);
            }

            // ??異⑸룎硫댁뿉 踰붿쐞 留덉빱 ?占쎌떆
            if (flatAoeMarker != null || sphereAoeMarker != null)
            {
                if (hasHit)
                {
                    // 留덈쾿占?異⑸룎 踰붿쐞 諛섍꼍
                    float impactRadius = GetImpactRadiusByElement(wand.loadedMagic.element);
                    float markerDiameter = impactRadius * 2f;

                    bool isFire = wand.loadedMagic.element == MagicElement.Fire;
                    if (isFire)
                    {
                        if (flatAoeMarker != null) flatAoeMarker.SetActive(false);
                        if (sphereAoeMarker != null) sphereAoeMarker.SetActive(true);
                    }
                    else
                    {
                        if (sphereAoeMarker != null) sphereAoeMarker.SetActive(false);
                        if (flatAoeMarker != null) flatAoeMarker.SetActive(true);
                    }

                    GameObject targetMarker = isFire ? sphereAoeMarker : flatAoeMarker;
                    // Earth(장판형): 바닥 기준 수평 마커
                    if (isFire)
                    {
                        if (targetMarker != null)
                        {
                            targetMarker.transform.position = hit.point;
                            targetMarker.transform.rotation = Quaternion.identity;
                        }
                    }
                    else if (wand.loadedMagic.element == MagicElement.Earth)
                    {
                        Vector3 markerPos;
                        // 바닥을 직접 조준한 경우 (법선이 위를 향함)
                        if (hit.normal.y > 0.7f)
                        {
                            markerPos = hit.point + Vector3.up * 0.03f;
                        }
                        else
                        {
                            // 객체 측면/상단을 조준한 경우: 객체의 바닥 기준
                            Collider hitCol = hit.collider;
                            float baseY = hitCol != null ? hitCol.bounds.min.y : hit.point.y;
                            markerPos = new Vector3(hit.point.x, baseY + 0.03f, hit.point.z);
                        }
                        if (targetMarker != null)
                        {
                            targetMarker.transform.position = markerPos;
                            targetMarker.transform.rotation = Quaternion.identity;
                        }
                    }
                    else
                    {
                        if (targetMarker != null)
                        {
                            targetMarker.transform.position = hit.point + hit.normal * 0.02f;
                            targetMarker.transform.rotation =
                                Quaternion.LookRotation(hit.normal) * Quaternion.Euler(90, 0, 0);
                        }
                    }
                    if (!isFire && targetMarker != null)
                    {
                        targetMarker.transform.localScale = new Vector3(markerDiameter, 0.05f, markerDiameter);
                    }

                    // 留덈쾿 ?占쎌긽 ?占쎌슜
                    Renderer mr = targetMarker != null ? targetMarker.GetComponent<Renderer>() : null;
                    if (mr != null)
                    {
                        mr.material.color = new Color(magicColor.r, magicColor.g, magicColor.b, 0.3f);
                    }
                }
                else
                {
                    if (flatAoeMarker != null) flatAoeMarker.SetActive(false);
                    if (sphereAoeMarker != null) sphereAoeMarker.SetActive(false);
                }
            }
        }

        /// <summary>
        /// 마법 원소별 충격 범위 반경을 반환합니다.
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
            if (flatAoeMarker != null) flatAoeMarker.SetActive(false);
            if (sphereAoeMarker != null) sphereAoeMarker.SetActive(false);
        }

        // 마법 장전 시 인디케이터 활성화 및 색상 변경
        private void ShowMagicIndicator(MagicTemplate magic)
        {
            if (magicIndicator != null)
            {
                magicIndicator.SetActive(true);
                if (magicIndicatorRenderer != null)
                {
                    magicIndicatorRenderer.material.color = magic.magicColor;
                }
            }

            // 완드 자체의 Renderer 색상도 매직 속성 색상으로 변경 (비주얼 피드백 극대화)
            Renderer[] wandRenderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in wandRenderers)
            {
                if (r.gameObject == magicIndicator || r.gameObject == flatAoeMarker || r.gameObject == sphereAoeMarker || r is LineRenderer) continue;
                r.material.color = magic.magicColor;
            }
        }

        // 마법 사용 시 인디케이터 비활성화 및 완드 본래 색상(하얀색) 복원
        private void HideMagicIndicator()
        {
            if (magicIndicator != null) magicIndicator.SetActive(false);
            if (magicIndicatorRenderer != null)
            {
                magicIndicatorRenderer.material.color = Color.white;
            }

            // 완드 자체의 Renderer 색상을 원래의 하얀색(Color.white)으로 깨끗이 복원
            Renderer[] wandRenderers = GetComponentsInChildren<Renderer>(true);
            foreach (var r in wandRenderers)
            {
                if (r.gameObject == magicIndicator || r.gameObject == flatAoeMarker || r.gameObject == sphereAoeMarker || r is LineRenderer) continue;
                r.material.color = Color.white;
            }
        }

        public void FireMagic()
        {
            if (wand.loadedMagic == null)
            {
                return;
            }

            if (magicSystem != null)
            {
                Vector3    fireDir  = GetFireDirection();
                Vector3    wandPos  = wand.firePoint.position; // 완드 끝 위치 (텍스트 표시용)
                Vector3    spawnPos = wandPos + fireDir * 0.5f; // 마법 오브젝트 생성 위치
                Quaternion spawnRot = Quaternion.LookRotation(fireDir);

                // Earth 마법은 완드가 가리킨 지점(바닥)에서 직접 소환
                if (wand.loadedMagic.element == MagicElement.Earth)
                {
                    RaycastHit hit;
                    if (Physics.Raycast(wand.firePoint.position, fireDir, out hit, 50f))
                    {
                        spawnPos = hit.point;
                    }
                    spawnRot = Quaternion.identity;
                }

                // wandPos를 전달하여 마법 이름 텍스트가 항상 완드 끝에 표시되도록 함
                magicSystem.CastSpellFromWand(wand.loadedMagic, wand.loadedSimilarity, spawnPos, spawnRot, wandPos);
            }

            wand.ClearLoadedMagic();
            HideAimingGraphics();
            HideMagicIndicator();
        }
    }
}
