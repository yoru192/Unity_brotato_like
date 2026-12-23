using Assets.HeroEditor.Common.Scripts.CharacterScripts;
using CodeBase.StaticData.Hero;
using UnityEngine;

namespace CodeBase.Player
{
    /// <summary>
    /// Dresses the shared player prefab as the chosen hero. The animator stance (WeaponType) stays Melee1H:
    /// sword damage comes from the events of the Slash clip, which only plays in that stance, and an archer
    /// can buy a sword in the shop.
    /// </summary>
    public class HeroAppearance : MonoBehaviour
    {
        private Character _character;

        public void Apply(HeroLook look)
        {
            _character = GetComponent<Character>();
            _character.Armor = look.armor;
            _character.Bow = look.bow;
            _character.Helmet = look.helmet;
            // With ShowHelmet on, the hair is masked by the helmet and disappears when there is none.
            _character.ShowHelmet = look.helmet != null;
            _character.Hair = look.hair;
            _character.Shield = null;
            _character.Initialize();
            _character.HairRenderer.color = look.hairColor;

            // Initialize shows the bow only in the bow stance.
            foreach (SpriteRenderer part in _character.BowRenderers)
                part.enabled = true;
            SetSwordVisible(false);
        }

        public void SetSwordVisible(bool visible) =>
            _character.PrimaryMeleeWeaponRenderer.enabled = visible;
    }
}
