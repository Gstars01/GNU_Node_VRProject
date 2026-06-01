using UnityEngine;
using Game.Systems;

public class DummyTarget : MonoBehaviour, IDamageable
{
    public int hp = 100;

    public void TakeDamage(int damage)
    {
        hp -= damage;
        Debug.Log($"💥 [더미 피격] {gameObject.name}이 {damage}의 데미지를 받았습니다. (남은 HP: {hp})");
    }

    public void TakeTrueDamage(int damage)
    {
        hp -= damage;
        Debug.Log($"🛡️ [더미 관통 피격] {gameObject.name}이 방어력을 무시하고 {damage}의 고정 데미지를 받았습니다. (남은 HP: {hp})");
    }
}
