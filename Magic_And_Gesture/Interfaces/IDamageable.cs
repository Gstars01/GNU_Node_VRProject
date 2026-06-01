namespace Game.Systems
{
    /// <summary>
    /// 마법 시스템이 데미지를 전달하기 위한 인터페이스.
    /// 전투/캐릭터 팀이 Enemy, Dummy 등의 클래스에 구현해야 합니다.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>일반 데미지 (방어력 적용)</summary>
        void TakeDamage(int damage);

        /// <summary>방어력 무시 데미지 (워터제트 등에 사용)</summary>
        void TakeTrueDamage(int damage);
    }
}
