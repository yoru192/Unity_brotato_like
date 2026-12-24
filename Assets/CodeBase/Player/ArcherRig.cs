using CodeBase.Weapon.ArrowWeapon;
using UnityEngine;

namespace CodeBase.Player
{
    /// <summary>
    /// Parts of Talon's Duskward puppet for <see cref="BowPose"/>. The bow stays in the front hand; a sword bought in
    /// the shop appears in the other hand only for the swing (the Slash clip shows it).
    /// </summary>
    public sealed class ArcherRig : MonoBehaviour
    {
        // Length of the Slash clip: the clip owns the drawing hand for that long.
        private const float SwingDuration = 0.6f;

        [SerializeField] private Transform _body;
        [SerializeField] private Transform _bowArm, _bowForearm, _bowHand, _bow;
        [SerializeField] private Transform _drawArm, _drawForearm, _drawHand;
        [Tooltip("Where the string is tied: empty objects under the bow.")]
        [SerializeField] private Transform _upperTip, _lowerTip;
        [Tooltip("Where arrows fly from: the middle of the string at rest.")]
        [SerializeField] private Transform _muzzle;
        [SerializeField] private Sprite _arrow;
        [SerializeField] private int _stringOrder = 65;
        [SerializeField] private int _arrowOrder = 80;
        [SerializeField] private float _stringWidth = 0.04f;
        [SerializeField] private Color _stringColor = new Color(0.102f, 0.024f, 0.071f);
        [SerializeField] private float _pullLength = 1.9f;

        private BowPose _pose;
        private float _swingLeft;

        public void AnimateBow(GameObject hero, ArrowAttack attack)
        {
            if (attack == null) return;

            attack.GetComponent<ProjectileLauncher>().Muzzle = _muzzle;
            _pose = hero.AddComponent<BowPose>();
            _pose.Construct(attack, new BowRig
            {
                Body = _body,
                BowArm = _bowArm,
                BowForearm = _bowForearm,
                BowHand = _bowHand,
                Bow = _bow,
                DrawArm = _drawArm,
                DrawForearm = _drawForearm,
                DrawHand = _drawHand,
                UpperLimb = _upperTip,
                LowerLimb = _lowerTip,
                LineMaterial = _bow.GetComponent<SpriteRenderer>().sharedMaterial,
                Arrow = _arrow,
                ArrowLength = _arrow.bounds.size.x,
                PullLength = _pullLength,
                StringOrder = _stringOrder,
                ArrowOrder = _arrowOrder,
                StringWidth = _stringWidth,
                StringColor = _stringColor,
                BowSprites = System.Array.Empty<SpriteRenderer>(),
            });
        }

        public void OnSwing()
        {
            _swingLeft = SwingDuration;
            if (_pose != null) _pose.DrawHandFree = false;
        }

        private void Update()
        {
            if (_swingLeft <= 0f) return;
            _swingLeft -= Time.deltaTime;
            if (_swingLeft <= 0f && _pose != null) _pose.DrawHandFree = true;
        }
    }
}
