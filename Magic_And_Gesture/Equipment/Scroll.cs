using UnityEngine;
using System.Collections.Generic;
using Game.Data;
using Game.Systems;
using UnityEngine.InputSystem;

namespace Game.Equipment
{
    public class Scroll : MonoBehaviour
    {
        public enum ScrollState { Inventory, InHand, FixedInAir, Memorized }
        public enum Axis { X, Y, Z }

        [Header("Status")]
        public ScrollState currentState = ScrollState.Inventory;
        public MagicTemplate memorizedMagic;
        public float currentSimilarity = 0f;
        public MagicTemplate targetMagic; // ?�레?�어가 ?�라 그릴 목표 마법

        [Header("Drawing Settings")]
        public Transform drawSurface; // 붓이 ?�는 ?�크�??�면 기�???(Local Space 계산??
        public float minPointDistance = 0.005f;
        [Tooltip("?�크�??�면???�께 방향 �?(Plane?� Y, Quad??보통 모델?� Z)")]
        public Axis depthAxis = Axis.Z;
        public float depthOffset = -0.001f;
        [Tooltip("가?�드?�인 ?�기 조절 (?�플�?좌표�??�크�??�기??맞춤)")]
        public float guidelineScale = 0.2f;
        public Vector2 drawingBounds = new Vector2(0.5f, 0.5f); // ?�크�??�곽???�한 (?�스?�터?�서 종이 ?�기??맞게 조절?�세??
        
        [Header("References")]
        public LineRenderer lineRendererPrefab;
        public PlayerEquipment equipmentManager;
        public GestureRecognizer recognizer;
        public MagicSystem magicSystem;
        public Renderer scrollRenderer; // ?�상??바�? ?�제 ?�크�?모델???�더??        
        [Header("Model Swap (Optional)")]
        [Tooltip("?�화지가 ?�쳐�??�크�?모델")]
        public GameObject openScrollModel;
        [Tooltip("?�돌 말린 ?�크�?모델")]
        public GameObject rolledScrollModel;

        [Header("Menu Input Settings (Both Hands)")]
        public InputActionReference leftToggleButton;
        public InputActionReference rightToggleButton;
        public InputActionReference leftNavigateStick;
        public InputActionReference rightNavigateStick;
        public InputActionReference leftConfirmButton; 
        public InputActionReference rightConfirmButton; 
        
        private MagicMenuUI magicMenu;
        private bool isStickReset = true; // ?�틱 ?�속 ?�력 방�???
        private List<Stroke> currentStrokes = new List<Stroke>();
        private Stroke activeStroke;
        private List<LineRenderer> activeLines = new List<LineRenderer>();
        private List<LineRenderer> guidelineLines = new List<LineRenderer>();
        
        private UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable grabInteractable;

        private void Awake()
        {
            grabInteractable = GetComponent<UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable>();
            if (grabInteractable != null)
            {
                // ?�스?�터 ?�정??관계없???�러 방�?�??�해 코드?�서 ?�니??
                grabInteractable.throwOnDetach = false;
            }
        }

        private void Start()
        {
            if (recognizer == null) recognizer = FindAnyObjectByType<GestureRecognizer>();
            if (magicSystem == null) magicSystem = FindAnyObjectByType<MagicSystem>();
            if (equipmentManager == null) equipmentManager = FindAnyObjectByType<PlayerEquipment>();
            if (drawSurface == null) drawSurface = transform;
            if (scrollRenderer == null) scrollRenderer = GetComponentInChildren<Renderer>();
            
            // MagicMenuUI ?�적 ?�성
            magicMenu = gameObject.AddComponent<MagicMenuUI>();
            magicMenu.magicSystem = magicSystem;
            magicMenu.scroll = this;
            magicMenu.InitializeMenu();
            
            UpdateScrollModelVisibility();
        }

        private void OnEnable()
        {
            if (leftToggleButton != null) leftToggleButton.action.Enable();
            if (rightToggleButton != null) rightToggleButton.action.Enable();
            if (leftNavigateStick != null) leftNavigateStick.action.Enable();
            if (rightNavigateStick != null) rightNavigateStick.action.Enable();
            if (leftConfirmButton != null) leftConfirmButton.action.Enable();
            if (rightConfirmButton != null) rightConfirmButton.action.Enable();
            
            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.AddListener(OnSelectEntered);
                grabInteractable.selectExited.AddListener(OnSelectExited);
            }
        }

        private void OnDisable()
        {
            if (leftToggleButton != null) leftToggleButton.action.Disable();
            if (rightToggleButton != null) rightToggleButton.action.Disable();
            if (leftNavigateStick != null) leftNavigateStick.action.Disable();
            if (rightNavigateStick != null) rightNavigateStick.action.Disable();
            if (leftConfirmButton != null) leftConfirmButton.action.Disable();
            if (rightConfirmButton != null) rightConfirmButton.action.Disable();
            
            if (grabInteractable != null)
            {
                grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
                grabInteractable.selectExited.RemoveListener(OnSelectExited);
            }
        }
        
        private void OnSelectEntered(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
        {
            Grab();
        }

        private void OnSelectExited(UnityEngine.XR.Interaction.Toolkit.SelectExitEventArgs args)
        {
            Release();
        }

        private void Update()
        {
            if (currentState != ScrollState.InHand && currentState != ScrollState.FixedInAir) return;

            // 1. 메뉴 ?��? 버튼 ?�인 (?�손 �??�나?�도 ?�르�??�동)
            bool togglePressed = false;
            if (leftToggleButton != null && leftToggleButton.action.WasPressedThisFrame()) togglePressed = true;
            if (rightToggleButton != null && rightToggleButton.action.WasPressedThisFrame()) togglePressed = true;
            
            if (togglePressed && magicMenu != null)
            {
                magicMenu.ToggleMenu();
            }

            // 2. 메뉴가 ?�려?�을 ???�비게이??처리
            if (magicMenu != null && magicMenu.IsActive)
            {
                Vector2 stickValue = Vector2.zero;
                
                // ?�손/?�른???�틱 �??�나?�도 ?�력???�어?�면 �?값을 ?�용
                if (leftNavigateStick != null && leftNavigateStick.action.ReadValue<Vector2>().magnitude > 0.1f)
                    stickValue = leftNavigateStick.action.ReadValue<Vector2>();
                else if (rightNavigateStick != null && rightNavigateStick.action.ReadValue<Vector2>().magnitude > 0.1f)
                    stickValue = rightNavigateStick.action.ReadValue<Vector2>();

                // ?�른쪽으�??�동
                if (stickValue.x > 0.5f && isStickReset)
                {
                    magicMenu.MoveSelection(1);
                    isStickReset = false;
                }
                // ?�쪽?�로 ?�동
                else if (stickValue.x < -0.5f && isStickReset)
                {
                    magicMenu.MoveSelection(-1);
                    isStickReset = false;
                }
                // ?�손 모두 중립 구역?�로 ?�면 리셋
                else if (Mathf.Abs(stickValue.x) < 0.2f && Mathf.Abs(stickValue.y) < 0.2f)
                {
                    isStickReset = true;
                }

                // 메뉴 ?�정 버튼 (?�손 �??�나?�도 ?�르�??�정)
                bool confirmPressed = false;
                if (leftConfirmButton != null && leftConfirmButton.action.WasPressedThisFrame()) confirmPressed = true;
                if (rightConfirmButton != null && rightConfirmButton.action.WasPressedThisFrame()) confirmPressed = true;

                if (confirmPressed)
                {
                    magicMenu.ConfirmSelection();
                }
            }
        }

        // --- Interaction Methods ---
        
        // VR ?�으�??�크롤을 ?�았?????�출 (XR Grab Interactable??Select Entered ?�벤?�에 ?�결)
        public void Grab()
        {
            currentState = ScrollState.InHand;
            
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = false; // ?�을 ?�는 물리가 켜져????(XR???�동 처리?�기????
            
            // XR Interaction Toolkit??Transform 부�??�식 관계�? ?�체?�으�?처리?��?�?
            // ?�기???�동?�로 SetParent�??�출?��? ?�습?�다.
            
            // (?�았?�고 ?�서 그렸???�용??초기?�하지 ?�습?�다)
            
            UpdateScrollModelVisibility();
        }

        // VR ?�에???�크롤을 ?�았?????�출 (XR Grab Interactable??Select Exited ?�벤?�에 ?�결)
        public void Release()
        {
            try
            {
                Debug.Log("[Scroll] Release() ?�출??);

                // Start()?�서 �?찾았??경우�??�비한 ?�탐??                if (equipmentManager == null) equipmentManager = FindAnyObjectByType<PlayerEquipment>();

                Transform targetSlot = null;
                
                // 마법???�전???�태(�??�크롤이 ?�님)?�서�??�른�??�리???�냅 가??                if (memorizedMagic != null && equipmentManager != null && equipmentManager.rightWaistSlot != null)
                {
                    float distRight = Vector3.Distance(transform.position, equipmentManager.rightWaistSlot.position);
                    Debug.Log($"[Scroll] ?�에???�음! ?�크롤과 ?�른�??�리 ?�롯??거리: {distRight}m");
                    
                    float snapThreshold = 0.3f; // 30cm ?�내�??�냅

                    if (distRight < snapThreshold)
                    {
                        Debug.Log("[Scroll] ?�른�??�리???�냅 ?�공!");
                        targetSlot = equipmentManager.rightWaistSlot;
                    }
                    else
                    {
                        Debug.Log("[Scroll] ?�른�??�리 ?�냅 ?�패. 거리가 ?�무 멉니??");
                    }
                }
                else
                {
                    Debug.Log($"[Scroll] ?�납 불�? ?�태: 마법?�전?��?({memorizedMagic != null})");
                }

                // XRI ?�스?�의 LateUpdate ?�러�??�회?�기 ?�해 ?�레???�에??처리
                StartCoroutine(ReleaseRoutine(targetSlot));
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Scroll] Release ?�러 발생: " + e.Message + "\n" + e.StackTrace);
            }
        }

        private System.Collections.IEnumerator ReleaseRoutine(Transform slot)
        {
            // XRI가 관??Throw)??주거??부모�? ?�돌리는 ?��? 처리가 ?�전???�날 ?�까지 1?�레???��?            yield return new WaitForEndOfFrame();
            
            // ?�루마리�??�에???�거???�리???�으�?마법 ?�택 UI�?무조�??�음
            if (magicMenu != null)
            {
                magicMenu.HideMenu();
            }
            
            Rigidbody rb = GetComponent<Rigidbody>();
            
            if (slot != null)
            {
                // ?�벤?�리(?�리)???�냅
                currentState = ScrollState.Inventory;
                transform.SetParent(slot);
                transform.localPosition = Vector3.zero;
                // ?�크�??�통???��? ?�선(?�면) 방향???�하?�록 로컬 Y�?기�??�로 90???�전
                transform.localRotation = Quaternion.Euler(0, 90, 0);
                
                if (rb != null)
                {
                    rb.isKinematic = true;
                }
                
                // 마법???�전??채로 ?�리???�을 ???�어???��?�? ?�기??memorizedMagic??지?�면 ???�니??
                ClearDrawing();
                ClearGuideline();
            }
            else
            {
                // ?�공??고정
                transform.SetParent(null); // XRI??Retain Transform Parent 기능??강제�??�전 부�??�리)�??�돌리는 것을 방�?

                // 마법???�전???�태(Memorized)?�면 ?�태�??��??�고, �??�루마리???�만 FixedInAir�?변�?                if (memorizedMagic == null)
                {
                    currentState = ScrollState.FixedInAir;
                    if (rb != null) rb.isKinematic = true; // �??�루마리???�공??고정
                }
                else
                {
                    if (rb != null) rb.isKinematic = false; // 말려?�는 ?�태(마법 ?�전)�?중력 ?�용?�어 ?�어�?                }
            }
            
            UpdateScrollModelVisibility(); 
        }

        public void UpdateScrollModelVisibility()
        {
            try
            {
                // 마법???�록?�어 ?��? ?�고, 공중??고정???�태???�만 ?�쳐집니??
                // 마법???�전?�어 ?�거??Memorized) ?�리/?�에 ?�으�?말려?�습?�다.
                bool isOpen = (currentState == ScrollState.FixedInAir && memorizedMagic == null);
                
                if (openScrollModel != null)
                {
                    openScrollModel.SetActive(true); // ?�브?�트????�� 켜둠 (Interaction ?��?)
                    Renderer[] renderers = openScrollModel.GetComponentsInChildren<Renderer>(true);
                    foreach (var r in renderers) r.enabled = isOpen;
                }
                
                if (rolledScrollModel != null)
                {
                    rolledScrollModel.SetActive(true); // ?�브?�트????�� 켜둠 (Interaction ?��?)
                    Renderer[] renderers = rolledScrollModel.GetComponentsInChildren<Renderer>(true);
                    foreach (var r in renderers) r.enabled = !isOpen;
                }
                
                // 가?�드?�인 ?�들???�크롤이 ?�쳐???�을 ?�만 보이?�록 ?�정
                foreach (var line in guidelineLines)
                {
                    if (line != null) line.gameObject.SetActive(isOpen);
                }
                
                // ?�면??그린 ???�서)?�도 ?�크롤이 ?�쳐???�을 ?�만 보이?�록 ?�정
                foreach (var line in activeLines)
                {
                    if (line != null) line.gameObject.SetActive(isOpen);
                }

                // ?�상 ?�상복구 로직?� (마법 ?�전 ?�태가 ?�닐 ?�만 ?�색?�로 복구)
                if (currentState != ScrollState.Memorized && scrollRenderer != null)
                {
                    scrollRenderer.material.color = Color.white;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Scroll] UpdateScrollModelVisibility ?�러 발생: " + e.Message);
            }
        }

        // --- Magic Selection & Guideline ---

        // UI 버튼 ?�릭 ?�벤?�에 ?�결?�기 ?�한 ?�덱??기반 ?�택 ?�수
        public void SelectMagic(int index)
        {
            if (magicSystem == null) magicSystem = FindAnyObjectByType<MagicSystem>();
            if (magicSystem != null && index >= 0 && index < magicSystem.availableTemplates.Count)
            {
                SelectMagic(magicSystem.availableTemplates[index]);
            }
        }

        public void SelectMagicByName(string magicName)
        {
            if (magicSystem == null) magicSystem = FindAnyObjectByType<MagicSystem>();
            if (magicSystem != null)
            {
                var magic = magicSystem.availableTemplates.Find(m => m.magicName == magicName);
                if (magic != null) SelectMagic(magic);
            }
        }

        public void SelectMagic(MagicTemplate magic)
        {
            targetMagic = magic;
            memorizedMagic = null; // ?�로??마법???�택?�면 ?�전??마법??초기?�하???�시 ?�쳐지�???            ClearDrawing(); // ?�로??마법???�택?�면 기존 ?�서??지?�
            DrawGuideline(); // 가?�드?�인 ?�시
            
            // ?�루마리가 말려?�는 ?�태?�서 마법??골랐???? 가?�드?�인??즉시 ?�?�나?��? ?�게 ?��? 처리
            UpdateScrollModelVisibility();
            Debug.Log($"[Scroll] 마법 ?�택?? {magic.magicName}");
            
            // VR ?�면???�림 ?�시
            if (magicSystem != null)
            {
                magicSystem.ShowNotification($"[{magic.magicName}] 마법 ?�택");
            }
        }

        private void DrawGuideline()
        {
            ClearGuideline();
            if (targetMagic == null) return;

            foreach (var stroke in targetMagic.strokes)
            {
                LineRenderer gLine = CreateLineRenderer(Color.gray, 0.005f); // ?�색???��? 가?�드?�인
                gLine.positionCount = stroke.points.Count;

                for (int i = 0; i < stroke.points.Count; i++)
                {
                    // ?�플�?좌표�?축소(guidelineScale)?�여 ?�크롤에 맞춤
                    Vector3 pt = stroke.points[i] * guidelineScale;
                    
                    // ?�께 �?depthAxis) ?�용 (?�간 ?�쪽??그려?�서 ?��? ?�보???�래???�게 ??
                    if (depthAxis == Axis.Z) pt.z = depthOffset * 2f;
                    else if (depthAxis == Axis.Y) pt.y = depthOffset * 2f;
                    else if (depthAxis == Axis.X) pt.x = depthOffset * 2f;

                    gLine.SetPosition(i, pt);
                }
                guidelineLines.Add(gLine);
            }
        }

        public void ClearGuideline()
        {
            foreach (var line in guidelineLines)
            {
                if (line != null) Destroy(line.gameObject);
            }
            guidelineLines.Clear();
        }

        private LineRenderer CreateLineRenderer(Color color, float width)
        {
            LineRenderer newLine;
            if (lineRendererPrefab != null)
            {
                newLine = Instantiate(lineRendererPrefab, drawSurface);
            }
            else
            {
                GameObject lineObj = new GameObject("StrokeLine");
                lineObj.transform.SetParent(drawSurface);
                newLine = lineObj.AddComponent<LineRenderer>();
                
                newLine.numCapVertices = 5;
                newLine.numCornerVertices = 5;
                
                Material mat = new Material(Shader.Find("Hidden/Internal-Colored"));
                mat.hideFlags = HideFlags.HideAndDontSave;
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                mat.SetInt("_ZWrite", 0);
                newLine.material = mat;
            }

            newLine.startWidth = width;
            newLine.endWidth = width;
            newLine.startColor = color;
            newLine.endColor = color;

            newLine.transform.localPosition = Vector3.zero;
            newLine.transform.localRotation = Quaternion.identity;
            newLine.useWorldSpace = false;
            
            return newLine;
        }

        // --- Drawing Methods ---

        // 붓끝(Trigger)???�아??그려지�??�작?????�출
        public void StartDrawing()
        {
            if (currentState != ScrollState.FixedInAir) return; // 공중??고정???�태?�서�?그리�?가??            if (memorizedMagic != null) return; // ?��? 마법???�?�되???�으�?그리지 ?�음
            if (targetMagic == null) return; // ?�택??마법(가?�드?�인)???�으�?그리지 ?�음

            activeStroke = new Stroke();
            currentStrokes.Add(activeStroke);

            LineRenderer newLine = CreateLineRenderer(Color.black, 0.01f);
            newLine.positionCount = 0;
            activeLines.Add(newLine);
        }

        // 붓끝???�크�??�면???�동????�??�레???�출
        public void AddPoint(Vector3 worldPos)
        {
            if (activeStroke == null || activeLines.Count == 0) return;

            // ?�드 좌표�??�크�?drawSurface) 기�? 로컬 좌표�?변??            Vector3 localPos = drawSurface.InverseTransformPoint(worldPos);

            // 지?�된 ?�께 �?depthAxis)??기�??�로 ?�면???�이 ?�라붙게 만듦
            if (depthAxis == Axis.Z) localPos.z = depthOffset;
            else if (depthAxis == Axis.Y) localPos.y = depthOffset;
            else if (depthAxis == Axis.X) localPos.x = depthOffset;

            // ?�크�??�역 밖으�??��?�?그리지 ?�음 (바깥 ?�져?�옴 방�?)
            if (Mathf.Abs(localPos.x) > drawingBounds.x || Mathf.Abs(localPos.y) > drawingBounds.y) return;

            if (activeStroke.points.Count > 0)
            {
                float dist = Vector3.Distance(activeStroke.points[activeStroke.points.Count - 1], localPos);
                if (dist < minPointDistance) return;
            }

            activeStroke.points.Add(localPos);

            LineRenderer currentLine = activeLines[activeLines.Count - 1];
            currentLine.positionCount = activeStroke.points.Count;
            currentLine.SetPosition(currentLine.positionCount - 1, localPos);
        }

        // 붓끝???�크롤에???�어졌을 ???�출
        public void EndDrawing()
        {
            if (activeStroke != null && activeStroke.points.Count > 0)
            {
                Debug.Log($"[Scroll] ???�나 그리�??�료. �???개수: {activeStroke.points.Count}");
            }
            activeStroke = null;
        }

        // ?�레?�어가 ?�정 버튼???�르거나 그리�?종료 ?�언 ???�출?�여 마법 ?�독
        public void TryMemorize()
        {
            // ?�시 Start() ??�?찾았?�면 ?�시 ?�번 찾아봅니??
            if (magicSystem == null) magicSystem = FindAnyObjectByType<MagicSystem>();
            if (recognizer == null) recognizer = FindAnyObjectByType<GestureRecognizer>();

            // 그래???�다�??��??�게 ?�실???�러 메시지�??�웁?�다.
            if (magicSystem == null || recognizer == null)
            {
                Debug.LogError("?�� [?�류] ??Scene)??MagicSystem.cs ?�크립트가 ?�습?�다! �??�브?�트(GameManager)�?만들�?MagicSystem ?�크립트�?�?추�???주세??");
                return;
            }

            if (currentStrokes.Count == 0 || memorizedMagic != null) return;
            
            if (targetMagic == null)
            {
                Debug.Log("[Scroll] ?�택??마법???�습?�다.");
                ClearDrawing();
                return;
            }

            // 1. ?��?가 그린 ?? ?��??�을 ?�본(1.0)?�로 복원?�고 깊이(Z�??? ?�차�??�전???�면?�로 ?�착?�킴
            List<Stroke> scaledStrokes = new List<Stroke>();
            float invScale = 1f / guidelineScale;
            foreach (var stroke in currentStrokes)
            {
                Stroke scaledStroke = new Stroke();
                foreach (var pt in stroke.points)
                {
                    Vector3 flatPt = pt * invScale;
                    if (depthAxis == Axis.Z) flatPt.z = 0;
                    else if (depthAxis == Axis.Y) flatPt.y = 0;
                    else if (depthAxis == Axis.X) flatPt.x = 0;
                    scaledStroke.points.Add(flatPt);
                }
                scaledStrokes.Add(scaledStroke);
            }

            // 2. 가?�드?�인(?�답) ?? 마찬가지�?깊이 ?�차�??�면?�로 ?�착?�킴 (?�확??2D 비교�??�함)
            List<Stroke> flatTargetStrokes = new List<Stroke>();
            foreach (var stroke in targetMagic.strokes)
            {
                Stroke flatStroke = new Stroke();
                foreach (var pt in stroke.points)
                {
                    Vector3 flatPt = pt;
                    if (depthAxis == Axis.Z) flatPt.z = 0;
                    else if (depthAxis == Axis.Y) flatPt.y = 0;
                    else if (depthAxis == Axis.X) flatPt.x = 0;
                    flatStroke.points.Add(flatPt);
                }
                flatTargetStrokes.Add(flatStroke);
            }

            // ?�택??가?�드?�인 마법과만 ?�사?��? 비교??            float sim = recognizer.CalculateSimilarity(scaledStrokes, flatTargetStrokes);
            
            if (sim >= 0.5f)
            {
                memorizedMagic = targetMagic;
                currentSimilarity = sim;
                currentState = ScrollState.Memorized;
                Debug.Log($"[Scroll] 마법 기억 ?�료: {targetMagic.magicName} (?�사??{sim * 100:F1}%)");
                
                // VR ?�면??마법 기억 ?�료 ?�림 ?�시
                if (magicSystem != null)
                {
                    magicSystem.ShowNotification($"[{targetMagic.magicName}] 마법 기억 ?�료!");
                }
                
                // ?�각???�드�?(?? ?�크�??�상 변�?
                if (scrollRenderer != null)
                {
                    scrollRenderer.material.color = targetMagic.magicColor;
                }

                // ?�루마리 모델 교체 기�? (UpdateScrollModelVisibility가 ?�태??맞게 ?�아??처리??
                UpdateScrollModelVisibility();
                
                // 마법???�정?�었?��?�??�면??그려�?것들?� ?�기거나 지?�
                ClearDrawing();
                ClearGuideline();
            }
            else
            {
                Debug.Log($"[Scroll] ?�독 ?�패. ?�사?? {sim * 100:F1}%");
                ClearDrawing(); // ?�패?�면 그린 ?�만 지?�고 가?�드?�인?� ?�둠
            }
        }

        public void ClearDrawing()
        {
            currentStrokes.Clear();
            foreach (var line in activeLines)
            {
                if (line != null) Destroy(line.gameObject);
            }
            activeLines.Clear();
            activeStroke = null;
            // 마법??기억???�태?�서???�사?��? 보존 (ClearDrawing?� 기억 ?�공 ?�에???�출?��?�?
            if (memorizedMagic == null) currentSimilarity = 0f;
        }

        public void ConsumeMagic()
        {
            // ?�크롤이 마법??빼앗기면 ?�무�??�하�??�멸?�니??
            Destroy(gameObject);
        }
    }
}
