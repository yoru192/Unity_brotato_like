using CodeBase.Logic;
using CodeBase.Weapon.ArrowWeapon;
using UnityEngine;

namespace CodeBase.Player
{
    /// <summary>
    /// Bow shot drawn over the hero's own animation: the bow arm aims at the target, the other hand pulls the string,
    /// and on <see cref="ArrowAttack.Shot"/> the string snaps back. Only a visual, the shot timing belongs to
    /// <see cref="ArrowAttack"/>. Runs after the Animator, so the running and idle clips keep playing underneath.
    /// </summary>
    public class BowPose : MonoBehaviour
    {
        private const float BlendSpeed = 9f;
        private const float HoldAfterShot = 0.22f;
        private const float PullLength = 0.45f;
        private const float LimbBend = 10f;
        private const float ArrowLength = 2.1f;
        private const float TurnDeadzone = 0.15f;

        /// <summary>
        /// A rotation written over the animation. If nothing overwrote our value since the last frame, the clip does
        /// not animate this part and its own rest rotation is used, so the offsets never pile up.
        /// </summary>
        private struct Bone
        {
            private readonly Transform _transform;
            private Quaternion _rest;
            private Quaternion _written;

            public Bone(Transform transform)
            {
                _transform = transform;
                _rest = _written = transform.localRotation;
            }

            public void Sample()
            {
                Quaternion current = _transform.localRotation;
                if (!current.Equals(_written))
                    _rest = current;
                _transform.localRotation = _rest;
                _written = _transform.localRotation;
            }

            public void Blend(float degrees, float weight)
            {
                _transform.localRotation = Quaternion.Slerp(_rest, Quaternion.Euler(0f, 0f, degrees), weight);
                _written = _transform.localRotation;
            }
        }

        private BowRig _rig;
        private ArrowAttack _attack;
        private IHealth _health;
        private Bone _bowArm, _bowForearm, _bow, _drawArm, _drawForearm, _upperLimb, _lowerLimb;
        private LineRenderer _string;
        private SpriteRenderer _arrow;
        private Vector2 _aim = Vector2.right;
        private float _weight;
        private float _sinceShot = float.MaxValue;
        private Vector3 _bodyScale;
        private bool _inFront;

        /// <summary>False when the drawing hand holds a sword: moving it would move the sword's hit area.</summary>
        public bool DrawHandFree { get; set; } = true;

        public void Construct(ArrowAttack attack, BowRig rig)
        {
            Unsubscribe();
            _attack = attack;
            _rig = rig;
            _health = GetComponent<IHealth>();
            _bodyScale = rig.Body.localScale;

            _bowArm = new Bone(rig.BowArm);
            _bowForearm = new Bone(rig.BowForearm);
            _bow = new Bone(rig.Bow);
            _drawArm = new Bone(rig.DrawArm);
            _drawForearm = new Bone(rig.DrawForearm);
            _upperLimb = new Bone(rig.UpperLimb);
            _lowerLimb = new Bone(rig.LowerLimb);

            CreateString();
            CreateArrow();
            _attack.Shot += OnShot;
        }

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_attack != null)
                _attack.Shot -= OnShot;
        }

        private void OnShot(Vector2 direction)
        {
            _aim = direction;
            _sinceShot = 0f;
            _weight = 1f;
        }

        private void LateUpdate()
        {
            if (_attack == null) return;

            bool alive = _health == null || _health.Current > 0f;
            float draw = alive ? _attack.DrawProgress : 0f;
            _sinceShot += Time.deltaTime;
            if (draw > 0f)
                _aim = _attack.AimDirection;

            bool active = alive && (draw > 0f || _sinceShot < HoldAfterShot);
            _weight = Mathf.MoveTowards(_weight, active ? 1f : 0f, Time.deltaTime * BlendSpeed);

            _bowArm.Sample();
            _bowForearm.Sample();
            _bow.Sample();
            if (DrawHandFree)
            {
                _drawArm.Sample();
                _drawForearm.Sample();
            }
            _upperLimb.Sample();
            _lowerLimb.Sample();

            TurnBody(active);
            if (_weight > 0f)
                AimBow();

            float pull = PullAmount(draw, _sinceShot);
            // The string pulls the limb tips back, toward the hero.
            _upperLimb.Blend(LimbBend * pull, _weight);
            _lowerLimb.Blend(-LimbBend * pull, _weight);
            SetInFront(_weight > 0f);
            DrawString(pull, draw);
        }

        // An archer runs away from the target most of the time, so the body turns to it for the shot. With a sword in
        // hand the body keeps its side, because the sword hits where the hand is.
        private void TurnBody(bool active)
        {
            float heroSide = Mathf.Sign(transform.lossyScale.x);
            bool behind = active && DrawHandFree && _aim.x * heroSide < -TurnDeadzone;
            _rig.Body.localScale = behind ? new Vector3(-_bodyScale.x, _bodyScale.y, _bodyScale.z) : _bodyScale;
        }

        private void SetInFront(bool inFront)
        {
            if (_inFront == inFront) return;
            _inFront = inFront;
            int shift = inFront ? _rig.FrontOrderShift : -_rig.FrontOrderShift;
            foreach (SpriteRenderer part in _rig.BowSprites)
                part.sortingOrder += shift;
            _string.sortingOrder += shift;
            _arrow.sortingOrder += shift;
        }

        private void AimBow()
        {
            _bowArm.Blend(AngleTo(_rig.BowArm.parent, _aim) - Angle(_rig.BowForearm.localPosition), _weight);
            _bowForearm.Blend(AngleTo(_rig.BowForearm.parent, _aim) - Angle(_rig.BowHand.localPosition), _weight);
            _bow.Blend(AngleTo(_rig.Bow.parent, _aim), _weight);
        }

        private void DrawString(float pull, float draw)
        {
            Vector3 upper = _rig.UpperLimb.TransformPoint(_rig.UpperTip);
            Vector3 lower = _rig.LowerLimb.TransformPoint(_rig.LowerTip);
            Vector3 nock = (upper + lower) * 0.5f - _rig.Bow.TransformVector(new Vector3(PullLength * pull, 0f));

            if (DrawHandFree && _weight > 0f)
            {
                // After the release the hand stays back for a moment instead of following the string.
                float reach = Mathf.Max(pull, _sinceShot < HoldAfterShot ? 1.15f : 0f);
                ReachWithDrawHand((upper + lower) * 0.5f - _rig.Bow.TransformVector(new Vector3(PullLength * reach, 0f)));
            }

            _string.SetPosition(0, upper);
            _string.SetPosition(1, nock);
            _string.SetPosition(2, lower);

            _arrow.enabled = draw > 0f && _arrow.sprite != null;
            if (!_arrow.enabled) return;
            // Local to the bow, which shoots along +X, so it is right on a mirrored hero too.
            float tail = _arrow.sprite.bounds.min.x * _arrow.transform.localScale.x;
            _arrow.transform.localPosition = _rig.Bow.InverseTransformPoint(nock) - new Vector3(tail, 0f);
        }

        private void ReachWithDrawHand(Vector3 target)
        {
            Vector2 toTarget = _rig.DrawArm.parent.InverseTransformPoint(target) - _rig.DrawArm.localPosition;
            Vector2 forearm = _rig.DrawForearm.localPosition;
            Vector2 hand = _rig.DrawHand.localPosition;
            SolveElbow(toTarget, forearm.magnitude, hand.magnitude, out float upperDeg, out float lowerDeg);

            _drawArm.Blend(upperDeg - Angle(forearm), _weight);
            _drawForearm.Blend(lowerDeg - upperDeg + Angle(forearm) - Angle(hand), _weight);
        }

        // ---------- Pure helpers (covered by BowPoseTests) ----------

        /// <summary>How far the string is pulled: eased while drawing, a short overshoot past rest after the release.</summary>
        public static float PullAmount(float draw, float sinceShot)
        {
            if (draw > 0f)
                return 1f - (1f - draw) * (1f - draw);
            const float ringing = 0.2f;
            if (sinceShot >= ringing) return 0f;
            float fade = 1f - sinceShot / ringing;
            return -0.18f * fade * Mathf.Cos(sinceShot * 70f);
        }

        /// <summary>
        /// Two-bone reach: directions (degrees) of both bones so that their end lands on <paramref name="target"/>,
        /// elbow down. A target out of reach is approached in a straight line.
        /// </summary>
        public static void SolveElbow(Vector2 target, float upper, float lower, out float upperDeg, out float lowerDeg)
        {
            float distance = Mathf.Clamp(target.magnitude, Mathf.Abs(upper - lower) + 0.001f, upper + lower - 0.001f);
            float cos = (upper * upper + distance * distance - lower * lower) / (2f * upper * distance);
            upperDeg = Angle(target) - Mathf.Acos(Mathf.Clamp(cos, -1f, 1f)) * Mathf.Rad2Deg;

            float rad = upperDeg * Mathf.Deg2Rad;
            Vector2 elbow = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * upper;
            lowerDeg = Angle(target.normalized * distance - elbow);
        }

        private static float Angle(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // Through the parent's space, so it is also right when the hero is mirrored.
        private static float AngleTo(Transform parent, Vector2 worldDirection) =>
            Angle(parent.InverseTransformVector(worldDirection));

        // ---------- Parts that the hero sprites do not have ----------

        private void CreateString()
        {
            _string = new GameObject("BowString").AddComponent<LineRenderer>();
            _string.transform.SetParent(_rig.Bow, false);
            _string.sharedMaterial = _rig.LineMaterial;
            _string.useWorldSpace = true;
            _string.positionCount = 3;
            _string.startWidth = _string.endWidth = 0.035f;
            _string.startColor = _string.endColor = new Color(0.96f, 0.89f, 0.81f);
            _string.sortingOrder = _rig.StringOrder;
        }

        private void CreateArrow()
        {
            _arrow = new GameObject("NockedArrow").AddComponent<SpriteRenderer>();
            _arrow.sprite = _rig.Arrow;
            _arrow.sharedMaterial = _rig.LineMaterial;
            _arrow.sortingOrder = _rig.StringOrder + 1;
            _arrow.enabled = false;
            _arrow.transform.SetParent(_rig.Bow, false);
            if (_rig.Arrow != null)
                _arrow.transform.localScale = Vector3.one * (ArrowLength / _rig.Arrow.bounds.size.x);
        }
    }
}
