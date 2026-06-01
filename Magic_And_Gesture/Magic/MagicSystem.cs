using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Game.Data;

namespace Game.Systems
{
    [RequireComponent(typeof(GestureRecognizer))]
    public class MagicSystem : MonoBehaviour
    {
        [Header("Templates Database")]
        public List<MagicTemplate> availableTemplates = new List<MagicTemplate>();

        [Header("UI References")]
        private UnityEngine.UI.Text castNotificationText;

        private void Start()
        {
            CreateNotificationUI();
            InitializeDefaultTemplates(); 
            Debug.Log("[MagicSystem] 초기???�료.");
        }

        private void CreateNotificationUI()
        {
            GameObject canvasObj = new GameObject("MagicCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            // VR ?�환???�해 ?�면 ??��?�기(Overlay)?�서 3D 공간(WorldSpace) 방식?�로 변�?            canvas.renderMode = RenderMode.WorldSpace;
            
            // VR ?�경??맞게 캔버???��??�과 ?�치 조정
            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1000, 500);
            canvasObj.transform.localScale = new Vector3(0.0015f, 0.0015f, 0.0015f);
            
            // ?�레?�어 ?�야(Main Camera) ?�에 고정?�도�?처리
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                canvasObj.transform.SetParent(mainCam.transform);
                canvasObj.transform.localPosition = new Vector3(0f, 0f, 1.2f); // ?�앞 1.2m
                canvasObj.transform.localRotation = Quaternion.identity;
            }
            else
            {
                canvasObj.transform.position = new Vector3(0f, 1.5f, 1.5f);
            }
            
            // ?�전 ?�림 ?�스??UI ?�성
            GameObject castNotiObj = new GameObject("CastNotificationText");
            castNotiObj.transform.SetParent(canvasObj.transform, false);
            castNotificationText = castNotiObj.AddComponent<UnityEngine.UI.Text>();
            castNotificationText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            castNotificationText.color = new Color(0f, 1f, 1f, 1f); // �?��??Cyan)
            castNotificationText.fontSize = 48;
            castNotificationText.alignment = TextAnchor.MiddleCenter;
            castNotificationText.text = ""; 
            
            RectTransform notiRect = castNotiObj.GetComponent<RectTransform>();
            notiRect.anchorMin = new Vector2(0, 0);
            notiRect.anchorMax = new Vector2(1, 1);
            notiRect.pivot = new Vector2(0.5f, 0.5f);
            notiRect.anchoredPosition = Vector2.zero;
            notiRect.sizeDelta = Vector2.zero;
        }

        public void ShowNotification(string message, float duration = 2.0f)
        {
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(ShowNotificationRoutine(message, duration));
            }
        }

        private IEnumerator ShowNotificationRoutine(string message, float duration)
        {
            if (castNotificationText == null) yield break;
            
            castNotificationText.text = message;
            yield return new WaitForSeconds(duration);
            
            // ?�른 메시지가 ??��?��? ?�았???�만 ?�스?��? 지?�
            if (castNotificationText.text == message)
            {
                castNotificationText.text = "";
            }
        }

        private void InitializeDefaultTemplates()
        {
            // �?마법 ?�래?��? ?�신???�플릿을 ?�성 (마법�??�태, ?�성, ?�상 ??
            availableTemplates.Add(AquaArrow.CreateTemplate());
            availableTemplates.Add(Fireball.CreateTemplate());
            availableTemplates.Add(StoneEdge.CreateTemplate());
            
            Debug.Log($"[MagicSystem] 기본 ?�플�?로드 ?�료. �?{availableTemplates.Count}�?);
        }

        public void CastSpellFromWand(MagicTemplate magic, float similarity, Vector3 spawnPosition, Quaternion spawnRotation)
        {
            if (magic == null) return;

            Debug.Log($"[MagicSystem] 마법 ?�성 - ?�름: {magic.magicName}, ?�성: {magic.element}, similarity: {similarity}, ?�치: {spawnPosition}");

            ShowNotification($"{magic.magicName} ?�전!");

            GameObject spellObj = new GameObject($"Spell_{magic.magicName}");
            spellObj.transform.position = spawnPosition;
            spellObj.transform.rotation = spawnRotation;

            IMagicSpell spell;
            switch (magic.element)
            {
                case MagicElement.Water:
                    spell = spellObj.AddComponent<AquaArrow>();
                    break;
                case MagicElement.Fire:
                    spell = spellObj.AddComponent<Fireball>();
                    break;
                case MagicElement.Earth:
                    spell = spellObj.AddComponent<StoneEdge>();
                    break;
                default:
                    Debug.LogError($"[MagicSystem] ?????�는 ?�성: {magic.element}");
                    Destroy(spellObj);
                    return;
            }

            spell.Initialize(similarity);
        }
    }
}