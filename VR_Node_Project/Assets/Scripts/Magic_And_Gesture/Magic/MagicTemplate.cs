using UnityEngine;
using System.Collections.Generic;

namespace Game.Data
{
    public enum MagicTier { Star1, Star2, Star3 }
    public enum MagicType { Projectile, AreaOfEffect, Utility }

    /// <summary>
    /// 마법 속성 열거형.
    /// Fire, Water, Earth: 기본 마법
    /// Air: 조합 전용 속성 (단독 시전 불가)
    /// </summary>
    public enum MagicElement { Fire, Water, Earth, Air, None }

    [System.Serializable]
    public class Stroke
    {
        public List<Vector3> points = new List<Vector3>();
    }

    [CreateAssetMenu(fileName = "NewMagicTemplate", menuName = "Magic/Magic Template")]
    public class MagicTemplate : ScriptableObject
    {
        public string magicName;
        public MagicTier tier = MagicTier.Star1;
        public MagicType type = MagicType.Projectile;
        public MagicElement element = MagicElement.None;
        public Color magicColor = Color.white;

        public GameObject magicPrefab;
        public List<Stroke> strokes = new List<Stroke>();

        /// <summary>
        /// [런타임 전용] 이 마법을 시전할 MonoBehaviour 컴포넌트 타입.
        /// CreateTemplate()에서 설정됩니다. Inspector에는 표시되지 않습니다.
        /// 새 마법 추가 시 MagicSystem을 수정하지 않아도 됩니다.
        /// </summary>
        [System.NonSerialized]
        public System.Type spellType;
    }
}
