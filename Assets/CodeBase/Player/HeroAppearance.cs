using Assets.HeroEditor.Common.Scripts.CharacterScripts;
using CodeBase.StaticData.Hero;
using CodeBase.Weapon;
using CodeBase.Weapon.ArrowWeapon;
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
        // Puts the bow where the HeroEditor bow stance draws it: over the body and the face, under the drawing hand.
        private const int BowFrontShift = 245;

        private Character _character;
        private BowPose _bowPose;
        private bool _hasSword;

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

        public void SetSwordVisible(bool visible)
        {
            _hasSword = visible;
            _character.PrimaryMeleeWeaponRenderer.enabled = visible;
            if (_bowPose != null)
                _bowPose.DrawHandFree = !visible;
        }

        /// <summary>Animates the bow in the left hand from the shots of <paramref name="attack"/>.</summary>
        public void AnimateBow(ArrowAttack attack)
        {
            SpriteRenderer riser = _character.BowRenderers.Find(r => r.gameObject.activeInHierarchy && r.name == "Riser");
            if (riser == null) return;

            Transform bow = riser.transform.parent;
            SpriteRenderer upper = bow.Find("Limb[1]").GetComponent<SpriteRenderer>();
            SpriteRenderer lower = bow.Find("Limb[2]").GetComponent<SpriteRenderer>();
            Transform drawHand = GetComponentInChildren<WeaponHolder>().transform;

            _bowPose = gameObject.AddComponent<BowPose>();
            _bowPose.DrawHandFree = !_hasSword;
            _bowPose.Construct(attack, new BowRig
            {
                BowArm = bow.parent.parent.parent,
                BowForearm = bow.parent.parent,
                BowHand = bow.parent,
                Bow = bow,
                DrawArm = drawHand.parent.parent,
                DrawForearm = drawHand.parent,
                DrawHand = drawHand,
                UpperLimb = upper.transform,
                LowerLimb = lower.transform,
                UpperTip = LimbTip(upper, bow),
                LowerTip = LimbTip(lower, bow),
                Body = GetComponentInChildren<WeaponAnimator>().transform,
                LineMaterial = riser.sharedMaterial,
                Arrow = attack.ArrowSprite,
                StringOrder = riser.sortingOrder + 1,
                ArrowOrder = riser.sortingOrder + 2,
                StringWidth = 0.035f,
                StringColor = new Color(0.96f, 0.89f, 0.81f),
                PullLength = 0.45f,
                ArrowLength = 2.1f,
                LimbBend = 10f,
                BowSprites = bow.parent.GetComponentsInChildren<SpriteRenderer>(true),
                FrontOrderShift = BowFrontShift,
            });
        }

        // The string is tied to the end of the limb: the middle of the sprite outline farthest from the grip.
        private static Vector2 LimbTip(SpriteRenderer limb, Transform grip)
        {
            const float tipSize = 0.15f;
            Vector2 gripPoint = limb.transform.InverseTransformPoint(grip.position);
            var flip = new Vector2(limb.flipX ? -1f : 1f, limb.flipY ? -1f : 1f);
            Vector2[] outline = limb.sprite.vertices;

            float farthest = 0f;
            foreach (Vector2 point in outline)
                farthest = Mathf.Max(farthest, Vector2.Distance(point * flip, gripPoint));

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (Vector2 point in outline)
            {
                if (Vector2.Distance(point * flip, gripPoint) < farthest - tipSize) continue;
                min = Vector2.Min(min, point * flip);
                max = Vector2.Max(max, point * flip);
            }
            return (min + max) * 0.5f;
        }
    }
}
