using UnityEngine;

namespace PixelSoul.UI.GameHud
{
    /// <summary>
    /// 正式像素 HUD 图标与装饰纹章只读资产，运行时严禁修改字段。
    /// </summary>
    [CreateAssetMenu(fileName = "GameHudAssets", menuName = "PixelSoul/UI/Game HUD Assets")]
    public sealed class GameHudAssets : ScriptableObject
    {
        [SerializeField] private Texture2D straightSwordIcon;
        [SerializeField] private Texture2D greatswordIcon;
        [SerializeField] private Texture2D woodenShieldIcon;
        [SerializeField] private Texture2D flaskFullIcon;
        [SerializeField] private Texture2D flaskEmptyIcon;
        [SerializeField] private Texture2D slotFrame;
        [SerializeField] private Texture2D diamondCrest;
        [SerializeField] private Texture2D soulFireCrest;

        public Texture2D StraightSwordIcon => straightSwordIcon;
        public Texture2D GreatswordIcon => greatswordIcon;
        public Texture2D WoodenShieldIcon => woodenShieldIcon;
        public Texture2D FlaskFullIcon => flaskFullIcon;
        public Texture2D FlaskEmptyIcon => flaskEmptyIcon;
        public Texture2D SlotFrame => slotFrame;
        public Texture2D DiamondCrest => diamondCrest;
        public Texture2D SoulFireCrest => soulFireCrest;
    }
}
