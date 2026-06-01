using UnityEngine;
using System.Collections.Generic;
using Game.Data;
using Game.Systems;

namespace Game.Systems
{
    public class MagicMenuUI : MonoBehaviour
    {
        public MagicSystem magicSystem;
        public Game.Equipment.Scroll scroll;

        private GameObject menuRoot;
        private List<GameObject> menuItems = new List<GameObject>();
        private int selectedIndex = 0;
        private bool isInitialized = false;

        public void InitializeMenu()
        {
            if (magicSystem == null || scroll == null) return;
            if (isInitialized) return;

            // 메뉴 루트 오브젝트 생성 (스크롤의 약간 위쪽 허공)
            menuRoot = new GameObject("MagicSelectionPopup");
            menuRoot.transform.SetParent(scroll.transform);
            menuRoot.transform.localPosition = new Vector3(0, 0.4f, 0); 
            menuRoot.transform.localRotation = Quaternion.identity;

            // 마법 종류만큼 메뉴 항목 생성
            for (int i = 0; i < magicSystem.availableTemplates.Count; i++)
            {
                var template = magicSystem.availableTemplates[i];
                GameObject itemObj = CreateMenuItem(template, i);
                menuItems.Add(itemObj);
            }

            UpdateHighlight();
            menuRoot.SetActive(false); // 처음엔 숨김
            isInitialized = true;
            Debug.Log($"[MagicMenuUI] 마법 메뉴 UI 생성 완료. 총 {menuItems.Count}개");
        }

        private GameObject CreateMenuItem(MagicTemplate template, int index)
        {
            GameObject itemRoot = new GameObject($"Item_{template.magicName}");
            itemRoot.transform.SetParent(menuRoot.transform);
            itemRoot.transform.localPosition = new Vector3(index * 0.3f, 0, 0); // 가로로 나열 (우측으로 30cm 간격)
            itemRoot.transform.localRotation = Quaternion.identity;

            // 1. 텍스트 이름
            GameObject textObj = new GameObject("Text_Name");
            textObj.transform.SetParent(itemRoot.transform);
            textObj.transform.localPosition = new Vector3(0, -0.06f, 0); // 이름은 아랫줄
            textObj.transform.localRotation = Quaternion.identity;
            
            TextMesh textMesh = textObj.AddComponent<TextMesh>();
            textMesh.text = template.magicName;
            textMesh.characterSize = 0.015f;
            textMesh.fontSize = 60;
            textMesh.anchor = TextAnchor.MiddleCenter; // 중앙 정렬
            textMesh.alignment = TextAlignment.Center;

            // 2. 미니어처 가이드라인 (아이콘 역할)
            GameObject iconObj = new GameObject("Icon_Guideline");
            iconObj.transform.SetParent(itemRoot.transform);
            iconObj.transform.localPosition = new Vector3(0, 0.08f, 0); // 아이콘은 윗줄
            iconObj.transform.localRotation = Quaternion.identity;
            
            foreach (var stroke in template.strokes)
            {
                LineRenderer lr = CreateMiniLineRenderer(iconObj.transform, template.magicColor);
                lr.positionCount = stroke.points.Count;
                for (int p = 0; p < stroke.points.Count; p++)
                {
                    // 템플릿의 원래 크기를 아주 작게(0.04배) 축소하여 아이콘 크기로 만듦
                    lr.SetPosition(p, stroke.points[p] * 0.04f);
                }
            }

            return itemRoot;
        }

        private LineRenderer CreateMiniLineRenderer(Transform parent, Color color)
        {
            GameObject lineObj = new GameObject("MiniLine");
            lineObj.transform.SetParent(parent);
            lineObj.transform.localPosition = Vector3.zero;
            lineObj.transform.localRotation = Quaternion.identity;
            
            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.startWidth = 0.004f;
            lr.endWidth = 0.004f;
            
            Material mat = new Material(Shader.Find("Hidden/Internal-Colored"));
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetInt("_ZWrite", 0);
            lr.material = mat;
            
            lr.startColor = color;
            lr.endColor = color;
            lr.useWorldSpace = false;
            
            return lr;
        }

        public void MoveSelection(int dir)
        {
            if (!IsActive) return;
            selectedIndex += dir;
            if (selectedIndex < 0) selectedIndex = menuItems.Count - 1;
            if (selectedIndex >= menuItems.Count) selectedIndex = 0;
            UpdateHighlight();
        }

        public void ConfirmSelection()
        {
            if (!IsActive || magicSystem.availableTemplates.Count == 0) return;
            var template = magicSystem.availableTemplates[selectedIndex];
            scroll.SelectMagic(template); // 확정 시 스크롤에 마법 장전 & 가이드라인 표시
            HideMenu();
        }

        private void UpdateHighlight()
        {
            // 메뉴 루트의 위치를 이동시켜 선택된 항목이 0(스크롤 중앙)에 오도록 슬라이드 애니메이션 효과 적용
            if (menuRoot != null)
            {
                // 부드러운 슬라이딩을 원한다면 Update()에서 Lerp 처리를 해야 하지만, 여기서는 즉시 이동시킴
                menuRoot.transform.localPosition = new Vector3(-selectedIndex * 0.3f, 0.4f, 0);
            }

            for (int i = 0; i < menuItems.Count; i++)
            {
                var textMesh = menuItems[i].GetComponentInChildren<TextMesh>();
                if (i == selectedIndex)
                {
                    textMesh.color = Color.yellow; // 선택됨
                    textMesh.fontStyle = FontStyle.Bold;
                    menuItems[i].transform.localScale = Vector3.one * 1.5f; // 선택된 항목 강조 (가운데)
                }
                else
                {
                    textMesh.color = new Color(0.8f, 0.8f, 0.8f, 0.5f); // 비선택 (약간 어둡게)
                    textMesh.fontStyle = FontStyle.Normal;
                    menuItems[i].transform.localScale = Vector3.one * 0.8f; // 양옆 항목 축소
                }
            }
        }

        public void ToggleMenu()
        {
            if (menuRoot == null && !isInitialized) InitializeMenu();
            if (menuRoot != null)
            {
                menuRoot.SetActive(!menuRoot.activeSelf);
            }
        }

        public void HideMenu()
        {
            if (menuRoot != null) menuRoot.SetActive(false);
        }
        
        public bool IsActive => menuRoot != null && menuRoot.activeSelf;
    }
}
