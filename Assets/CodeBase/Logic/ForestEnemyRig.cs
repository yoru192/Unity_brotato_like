using CodeBase.Enemy;
using CodeBase.StaticData.Enemy;
using UnityEngine;

namespace Duskward
{
    // A visual puppet. The original controller owns every hit, projectile and warning.
    public sealed class ForestEnemyRig : MonoBehaviour
    {
        public EnemyTypeId kind;
        public Transform body, head, left, right, prop, extra, rearLeft, rearRight;
        private EnemyAttack _melee;
        private EnemyKamikadzeAttack _bomb;
        private EnemyChargerAttack _boar;
        private EnemyRangerAttack _bat;
        private EnemyHealer _ghost;
        private EnemyCasterAttack _mage;
        private EnemyDeath _death;
        private Transform _owner;
        private Vector3 _last, _scale, _rest;
        private float _time, _step, _move, _action, _shot, _fall;
        private bool _dead;

        public static void Attach(GameObject enemy, ForestEnemyRig prefab, Vector3 scale)
        {
            var gfx = enemy.GetComponentInChildren<EnemyGFX>();
            foreach (var part in gfx.GetComponentsInChildren<SpriteRenderer>(true))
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
            _scale = new Vector3(1 / scale.x, 1 / scale.y, 1);
            _rest = body.localPosition;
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
            _step = _time = Mathf.Abs(GetInstanceID() % 83) * .14f;
            transform.localScale = _scale;
            transform.localRotation = Quaternion.identity;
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
                Turn(transform, 75 * _fall);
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
            }
        }
    }
}