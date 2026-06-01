using UnityEngine;

namespace Game.Systems
{
    /// <summary>
    /// 3D 텍스트 오브젝트가 항상 메인 카메라를 향하도록 회전시키는 컴포넌트.
    /// MagicSystem의 ShowFloatingText()에서 동적으로 추가됩니다.
    /// </summary>
    public class BillboardText : MonoBehaviour
    {
        private Transform camTransform;

        private void Start()
        {
            if (Camera.main != null) camTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (camTransform != null)
            {
                transform.rotation = Quaternion.LookRotation(transform.position - camTransform.position);
            }
        }
    }
}
