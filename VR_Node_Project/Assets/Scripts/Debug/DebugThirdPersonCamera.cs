using UnityEngine;

/// <summary>
/// [디버그 전용] VR 1인칭 ↔ 3인칭 카메라 전환.
/// 사용 후 이 스크립트 파일과 씬의 DebugCamera 오브젝트를 삭제하면 됩니다.
/// 
/// 사용법:
/// 1. 씬에 빈 오브젝트 생성 → 이 스크립트 추가
/// 2. vrCamera에 XR Origin의 Main Camera 할당
/// 3. 실행 중 키보드 V키를 누르면 3인칭 ↔ 1인칭 전환
/// </summary>
public class DebugThirdPersonCamera : MonoBehaviour
{
    [Header("References")]
    [Tooltip("XR Origin의 메인 카메라")]
    public Camera vrCamera;

    [Header("Third Person Settings")]
    [Tooltip("VR 카메라 뒤쪽으로 얼마나 떨어질지")]
    public float distance = 2.0f;
    [Tooltip("VR 카메라 위로 얼마나 올릴지")]
    public float height = 1.0f;
    [Tooltip("카메라가 부드럽게 따라가는 속도")]
    public float followSpeed = 8f;

    private Camera debugCamera;
    private bool isThirdPerson = false;

    private void Start()
    {
        // 디버그용 카메라 자동 생성
        GameObject camObj = new GameObject("[DEBUG] ThirdPersonCamera");
        debugCamera = camObj.AddComponent<Camera>();
        debugCamera.depth = 10; // VR 카메라보다 위에 그리도록
        debugCamera.fieldOfView = 70f;
        debugCamera.enabled = false; // 시작 시 비활성화

        // AudioListener 중복 방지
        AudioListener listener = camObj.GetComponent<AudioListener>();
        if (listener != null) Destroy(listener);

        Debug.Log("[DEBUG] 3인칭 카메라 시스템 준비 완료. 키보드 V키를 눌러 전환하세요.");
    }

    private void Update()
    {
        // 키보드 V키로 토글
        if (Input.GetKeyDown(KeyCode.V))
        {
            ToggleCamera();
        }

        // 3인칭 모드일 때 카메라 추적
        if (isThirdPerson && vrCamera != null && debugCamera != null)
        {
            // VR 카메라의 수평 방향만 사용 (고개 숙임/올림 무시)
            Vector3 forward = vrCamera.transform.forward;
            forward.y = 0;
            forward.Normalize();
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;

            // 뒤쪽 위에서 바라보는 위치 계산
            Vector3 targetPos = vrCamera.transform.position - forward * distance + Vector3.up * height;
            debugCamera.transform.position = Vector3.Lerp(debugCamera.transform.position, targetPos, Time.deltaTime * followSpeed);
            debugCamera.transform.LookAt(vrCamera.transform.position + Vector3.up * 0.2f);
        }
    }

    private void ToggleCamera()
    {
        isThirdPerson = !isThirdPerson;

        if (debugCamera != null)
        {
            debugCamera.enabled = isThirdPerson;
        }

        Debug.Log($"[DEBUG] 카메라 모드: {(isThirdPerson ? "3인칭 (디버그)" : "1인칭 (VR)")}");
    }

    private void OnDestroy()
    {
        // 정리
        if (debugCamera != null)
        {
            Destroy(debugCamera.gameObject);
        }
    }
}
