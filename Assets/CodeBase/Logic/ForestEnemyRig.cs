using CodeBase.Enemy;
using CodeBase.StaticData.Enemy;
using UnityEngine;

namespace Duskward
{
    // A visual puppet. The original controller owns every hit, projectile and warning.
    public sealed class ForestEnemyRig : MonoBehaviour
    {
        public EnemyTypeId kind;
        public Transform body, head, left, right, prop, extra, rearLeft, rearRight, jawLeft, jawRight;
        public Transform[] feet;
        private EnemyAttack _melee;
        private EnemyKamikadzeAttack _bomb;
        private EnemyChargerAttack _boar;
        private EnemyRangerAttack _bat;
        private EnemyHealer _ghost;
        private EnemyCasterAttack _mage;
        private EnemyShield _shield;
        private EnemyHealth _health;
        private BossBrain _boss;
        private EnemyDeath _death;
        private Transform _owner;
        private Vector3 _last, _scale, _rest, _propRest, _propScale, _headScale, _extraScale;
        private Quaternion _upright;
        private float _eggs;
        private BossBrain.AttackKind _attack;
        private float _time, _step, _move, _action, _shot, _fall;
        private bool _dead;

        public static void Attach(GameObject enemy, ForestEnemyRig prefab, Vector3 scale)
        {
            var gfx = enemy.GetComponentInChildren<EnemyGFX>();
            foreach (var part in gfx.GetComponentsInChildren<SpriteRenderer>(true))
                part.forceRenderingOff = true;
            foreach (var part in gfx.GetComponentsInChildren<ParticleSystemRenderer>(true))
                part.forceRenderingOff = true;
            foreach (var old in gfx.GetComponentsInChildren<Animator>(true))
                old.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var rig = Instantiate(prefab, gfx.transform, false);
            rig.Bind(enemy, scale);
            enemy.AddComponent<HealthBarAnchor>().Attach(gfx, rig.transform, scale.y);
        }

        private void Bind(GameObject enemy, Vector3 scale)
        {
            _owner = enemy.transform;
            // Some prefabs turn the old art around (Y 180), which would show the puppet from behind.
            _upright = Quaternion.Inverse(transform.parent.localRotation);
            _scale = new Vector3(1 / scale.x, 1 / scale.y, 1);
            _rest = body.localPosition;
            if (prop) { _propRest = prop.localPosition; _propScale = prop.localScale; }
            if (head) _headScale = head.localScale;
            if (extra) _extraScale = extra.localScale;
            _shield = enemy.GetComponent<EnemyShield>();
            _health = enemy.GetComponent<EnemyHealth>();
            _boss = enemy.GetComponent<BossBrain>();
            _melee = enemy.GetComponent<EnemyAttack>();
            _bomb = enemy.GetComponent<EnemyKamikadzeAttack>();
            _boar = enemy.GetComponent<EnemyChargerAttack>();
            _bat = enemy.GetComponent<EnemyRangerAttack>();
            _ghost = enemy.GetComponent<EnemyHealer>();
            _mage = enemy.GetComponent<EnemyCasterAttack>();
            _death = enemy.GetComponent<EnemyDeath>();
            _death.OnDying += Fall;
            if (_bat) _bat.OnCooldownStarted += Shoot;
            OnEnable();
        }

        private void OnEnable()
        {
            if (!_owner) return;
            _dead = false;
            _last = _owner.position;
            _move = _action = _shot = _fall = 0;
            _eggs = 1;
            _step = _time = Mathf.Abs(GetInstanceID() % 83) * .14f;
            transform.localScale = _scale;
            transform.localRotation = _upright;
            Pose(0);
        }

        private void OnDestroy()
        {
            if (_death) _death.OnDying -= Fall;
            if (_bat) _bat.OnCooldownStarted -= Shoot;
        }

        private void Fall() => _dead = true;
        private void Shoot() => _shot = .19f;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!_owner || dt <= 0) return;
            if (_dead)
            {
                _fall = Mathf.Min(1, _fall + dt * 4);
                transform.localScale = _scale * (1 - _fall * _fall);
                transform.localRotation = _upright * Quaternion.Euler(0, 0, 75 * _fall);
                return;
            }
            float speed = (_owner.position - _last).magnitude / dt;
            _last = _owner.position;
            _move = Mathf.MoveTowards(_move, Mathf.Clamp01(speed * .8f), dt * 10);
            _step += dt * Mathf.Min(32, 7 + speed * 1.65f);
            _time += dt;
            Pose(dt);
        }

        private static void Turn(Transform t, float degrees) =>
            t.localRotation = Quaternion.Euler(0, 0, degrees);

        // Crouch back during the windup, then lunge on the original hit.
        private float Lunge(float dt)
        {
            bool biting = _melee && _melee.IsAttacking;
            _action = Mathf.MoveTowards(_action, !biting ? 0 : _melee.HasSwung ? 1 : -.5f, dt * (biting && _melee.HasSwung ? 14 : 5));
            return _action;
        }

        private void Walk(float degrees)
        {
            for (int i = 0; i < feet.Length; i++)
                Turn(feet[i], degrees * _move * Mathf.Sin(_step + i * 2.1f));
        }

        private void Pose(float dt)
        {
            float wave = Mathf.Sin(_time * 4);
            float stride = Mathf.Sin(_step) * _move;
            float lift = Mathf.Abs(stride);
            body.localPosition = _rest + Vector3.up * (.034f * wave + .085f * lift);
            switch (kind)
            {
                case EnemyTypeId.Tank:
                    // Lift the cleaver from the shoulder, snap it down on the original hit.
                    _action = Mathf.MoveTowards(_action, _melee.IsAttacking && !_melee.HasSwung ? 1 : 0, dt * (_melee.HasSwung ? 16 : 5));
                    Turn(head, wave * 3 + _action * 7);
                    Turn(left, 13 * stride + 75 * _action);
                    Turn(prop, 5 * wave - 23 * _action);
                    Turn(right, -16 * stride - 12 * _action);
                    Turn(body, -3 * stride + 6 * _action);
                    Turn(rearLeft, 27 * stride);
                    Turn(rearRight, -27 * stride);
                    break;
                case EnemyTypeId.Kamikadze:
                    float fuse = _bomb.FuseProgress;
                    Turn(body, 6 * stride + fuse * Mathf.Sin(58 * _time) * 7);
                    body.localScale = Vector3.one * (1 + fuse * .23f + .02f * wave);
                    Turn(left, -33 * stride);
                    Turn(right, 33 * stride);
                    Turn(prop, 8 * wave - stride * 9);
                    Turn(extra, _time * 210);
                    extra.localScale = Vector3.one * (.18f + .05f * Mathf.Sin(_time * 25) + fuse * .2f);
                    break;
                case EnemyTypeId.Ranger:
                    _shot = Mathf.Max(0, _shot - dt);
                    float kick = _shot / .19f;
                    float flap = Mathf.Sin(_time * 19);
                    body.localPosition = _rest + new Vector3(-kick * .18f, .12f * wave - .06f * flap);
                    Turn(left, -32 * flap);
                    Turn(right, 32 * flap);
                    Turn(head, 5 * wave + 16 * kick);
                    prop.gameObject.SetActive(kick > 0);
                    prop.localScale = Vector3.one * (.22f + kick * .16f);
                    break;
                case EnemyTypeId.Charger:
                    float crouch = _boar.IsPreparing ? 1 : 0;
                    float dash = _boar.IsDashing ? 1 : 0;
                    body.localPosition += new Vector3(-.13f * crouch, -.16f * crouch);
                    Turn(head, 3 * wave - 14 * crouch + 9 * dash);
                    Turn(prop, wave * 17 + 23 * dash);
                    Turn(left, stride * 31 + dash * 23);
                    Turn(right, -stride * 31 + dash * 23);
                    Turn(rearLeft, -stride * 30 - dash * 28);
                    Turn(rearRight, stride * 30 - dash * 28);
                    break;
                case EnemyTypeId.Healer:
                    _action = Mathf.MoveTowards(_action, _ghost.IsWindingUp ? 1 : 0, dt * 5);
                    body.localPosition = _rest + Vector3.up * (.14f * wave + .24f * _action);
                    Turn(head, 6 * wave - (_ghost.IsEscaping ? 26 : 0));
                    Turn(left, 12 * wave + 10 * _action);
                    Turn(right, 15 * Mathf.Sin(_time * 5 + 1) - 12 * _action);
                    prop.gameObject.SetActive(_action > 0);
                    prop.localScale = Vector3.one * (_action * (.36f + .07f * wave));
                    break;
                case EnemyTypeId.Caster:
                    _action = Mathf.MoveTowards(_action, _mage.IsCasting ? 1 : 0, dt * 6);
                    Turn(head, 4 * wave + _action * 12);
                    Turn(left, stride * 30);
                    Turn(right, -stride * 30);
                    Turn(prop, 4 * stride + 38 * _action);
                    Turn(body, wave * 3 + _action * 7);
                    body.localPosition += Vector3.up * .16f * _action;
                    break;
                case EnemyTypeId.Shielded:
                    // The shield drops exactly while it does not block.
                    _action = Mathf.MoveTowards(_action, _shield.IsRaised ? 0 : 1, dt * 7);
                    prop.localPosition = _propRest + new Vector3(.28f, -.5f) * _action;
                    Turn(prop, 18 * Mathf.Sin(_shield.FacingDeg * Mathf.Deg2Rad) * (1 - _action) + 3 * wave);
                    Turn(head, 3 * wave - 10 * _action);
                    Turn(left, 30 * stride);
                    Turn(right, -30 * stride);
                    Turn(body, -3 * stride);
                    break;
                case EnemyTypeId.Splitter:
                    float hurt = _health.Max > 0 ? 1 - Mathf.Clamp01(_health.Current / _health.Max) : 0;
                    float bite = Lunge(dt);
                    body.localPosition += new Vector3(.4f * bite, 0);
                    body.localScale = new Vector3(1 + .05f * lift, 1 - .07f * lift + .02f * wave, 1);
                    head.localScale = _headScale * (1 + (.02f + .07f * hurt) * Mathf.Sin(_time * (5 + 9 * hurt)));
                    Turn(head, 4 * stride);
                    Walk(28);
                    break;
                case EnemyTypeId.Splitling:
                    body.localPosition += new Vector3(.3f * Lunge(dt), .2f * lift);
                    body.localScale = new Vector3(1 - .06f * lift, 1 + .08f * lift, 1);
                    Turn(body, -7 * stride);
                    Walk(38);
                    break;
                case EnemyTypeId.Larva:
                    float snap = Lunge(dt);
                    body.localPosition += new Vector3(.25f * snap, 0);
                    body.localScale = new Vector3(1 + .08f * stride, 1 - .06f * stride, 1);
                    Turn(head, 5 * wave - 12 * snap);
                    Turn(extra, 14 * Mathf.Sin(_time * 6));
                    Walk(30);
                    break;
                case EnemyTypeId.BroodQueen:
                    PoseQueen(dt, wave, stride);
                    break;
            }
        }

        // Every attack has its own windup: the spit rears the head back, the brood swells the abdomen,
        // the barrage shakes the egg cluster, which is gone until the next chase.
        private void PoseQueen(float dt, float wave, float stride)
        {
            bool windup = _boss.IsTelegraphing;
            if (windup) _attack = _boss.NextAttack;
            _action = Mathf.MoveTowards(_action, windup ? 1 : 0, dt * (windup ? 3 : 9));
            _shot = Mathf.MoveTowards(_shot, _boss.IsRecovering || _boss.IsRoaring ? 1 : 0, dt * 6);
            bool eggs = _attack == BossBrain.AttackKind.Eggs;
            bool brood = _attack == BossBrain.AttackKind.Brood;
            bool spit = !eggs && !brood;
            float roar = _boss.IsRoaring ? 1 : 0;
            float jaw = Mathf.Max(roar, spit ? Mathf.Max(_action * .6f, _shot) : 0);

            float flap = Mathf.Sin(_time * (5 + 9 * _action + 16 * roar));
            Turn(left, 7 * flap - 8 * _action);
            Turn(right, -7 * flap + 8 * _action);
            Turn(head, 2.5f * wave + (spit ? 14 * _action - 9 * _shot : 0) + roar * (12 + 3 * Mathf.Sin(_time * 45)));
            Turn(jawLeft, -24 * jaw - 3 * wave);
            Turn(jawRight, 24 * jaw + 3 * wave);
            Turn(rearLeft, 5 * wave + 22 * _action - 16 * _shot);
            Turn(rearRight, -5 * wave + 22 * _action - 16 * _shot);
            extra.localScale = _extraScale * (1 + .012f * wave + (brood ? .1f * _action : 0));
            Turn(extra, 2 * stride);
            Walk(14);

            if (eggs && _boss.IsRecovering) _eggs = 0;
            else if (!_boss.IsRecovering) _eggs = Mathf.MoveTowards(_eggs, 1, dt * 1.5f);
            prop.gameObject.SetActive(_eggs > 0);
            prop.localScale = _propScale * _eggs;
            Turn(prop, eggs ? 6 * _action * Mathf.Sin(_time * 40) : 0);
        }
    }
}