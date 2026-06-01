namespace Game.Systems
{
    /// <summary>
    /// 마법 시스템이 데미지를 전달하기 위한 인터페이스.
    /// 전투/캐릭터 팀이 Enemy, Dummy 등의 클래스에 구현해야 합니다.
    ///
    /// [협업 가이드]
    /// 적/타깃 오브젝트에 이 인터페이스만 구현하면 마법 데미지가 자동으로 연동됩니다.
    /// MagicSystem 코드 수정 없이 새 적을 추가할 수 있습니다.
    ///
    /// 예시:
    /// <code>
    /// public class Enemy : MonoBehaviour, IDamageable
    /// {
    ///     public int hp = 100;
    ///     public void TakeDamage(int damage)     { hp -= damage; }
    ///     public void TakeTrueDamage(int damage) { hp -= damage; } // 방어력 무시
    /// }
    /// </code>
    /// </summary>
    public interface IDamageable
    {
        /// <summary>일반 데미지 (방어력 적용)</summary>
        void TakeDamage(int damage);

        /// <summary>방어력 무시 데미지 (워터제트 등에 사용)</summary>
        void TakeTrueDamage(int damage);
    }
}
