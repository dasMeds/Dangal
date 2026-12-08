using UnityEngine;
using Dangal.Core;

namespace Dangal.Cards
{
    [CreateAssetMenu(fileName = "DiskarteCard", menuName = "Dangal/Data/Diskarte Card")]
    public class DiskarteCardDefinition : ScriptableObject
    {
        public DiskarteType Type;
        public string CardName;
        public int Initiative;
        public DiskarteCategory Category;
        [TextArea(2, 4)]
        public string EffectDescription;
        public Sprite ArtworkSprite;
    }

    [CreateAssetMenu(fileName = "CommanderCard", menuName = "Dangal/Data/Commander Card")]
    public class CommanderDefinition : ScriptableObject
    {
        public CommanderType Type;
        public string CommanderName;
        public string RoleFocus;
        [TextArea(2, 3)]
        public string PassiveDescription;
        public string SignatureCardName;
        public int SignatureInitiative;
        [TextArea(2, 4)]
        public string SignatureDescription;
        public Sprite ArtworkSprite;
    }

    [CreateAssetMenu(fileName = "WeatherCard", menuName = "Dangal/Data/Weather Card")]
    public class WeatherCardDefinition : ScriptableObject
    {
        public WeatherType Type;
        public string WeatherName;
        public string Subtitle;
        [TextArea(2, 3)]
        public string TerrainModifiersText;
        [TextArea(2, 3)]
        public string CombatUnitEffectsText;
        public Sprite ArtworkSprite;
    }
}
