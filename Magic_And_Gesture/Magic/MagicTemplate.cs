using UnityEngine;
using System.Collections.Generic;

namespace Game.Data
{
    public enum MagicTier { Star1, Star2, Star3 }
    public enum MagicType { Projectile, AreaOfEffect, Utility }

    /// <summary>
    /// 마법 ?�성 ?�거??
    /// Fire, Water, Earth: 기본 마법
    /// Air: 조합 ?�용 ?�성 (?�독 ?�전 불�?)
    /// </summary>
    public enum MagicElement { Fire, Water, Earth, Air, None }

    [System.Serializable]
    public class Stroke
    {
        public List<Vector3> points = new List<Vector3>();
    }

    [CreateAssetMenu(fileName = "NewMagicTemplate", menuName = "Magic/Gesture Template")]
    public class MagicTemplate : ScriptableObject
    {
        public string magicName;
        public MagicTier tier = MagicTier.Star1;
        public MagicType type = MagicType.Projectile;
        public MagicElement element = MagicElement.None;
        public Color magicColor = Color.white;

        public GameObject magicPrefab;
        public List<Stroke> strokes = new List<Stroke>();
    }
}
