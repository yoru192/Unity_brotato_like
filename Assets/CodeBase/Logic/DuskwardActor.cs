using CodeBase.Enemy;
using CodeBase.Logic;
using CodeBase.Player;
using CodeBase.Weapon;
using CodeBase.Weapon.ArrowWeapon;
using UnityEngine;
using UnityEngine.Rendering;

namespace Duskward
{
    public enum DuskwardSkin { Abrams, Talon, Mouse }

    // The original rigs still emit combat events and drive weapon anchors and colliders.
    // Only their renderers are replaced. Never hide VFX or a weapon acquired later.
    public sealed class DuskwardActor : MonoBehaviour
    {
        private static readonly int Running = Animator.StringToHash("Running");
        private static readonly int Attack = Animator.StringToHash("Attack");
        private Animator _skin;
        private EnemyAttack _bite;
        private EnemyDeath _death;
        private WeaponAnimator _sword;
        private IHealth _health;
        private SpriteRenderer _arc;
        private ArcherRig _archer;
        private Vector3 _previous, _size;
        private Quaternion _upright;
        private float _flash, _fall;
        private bool _attacking, _dead;

        public Animator Skin => _skin;

        public void Attach(DuskwardStyle style, DuskwardSkin skin, float spriteScale = 1f)
        {
            bool mouse = skin == DuskwardSkin.Mouse;
            var parent = mouse ? GetComponentInChildren<EnemyGFX>().transform : transform;
            foreach (var part in parent.GetComponentsInChildren<SpriteRenderer>(true))
                part.forceRenderingOff = true;
            foreach (var legacy in parent.GetComponentsInChildren<Animator>(true))
                legacy.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            _health = GetComponent<IHealth>();
            _skin = Instantiate(style.SkinPrefab(skin), parent);
            _skin.transform.localPosition = Vector3.zero;
            // The rat's prefab turns the old art around (Y 180), which would show the new one from behind.
            _upright = mouse ? Quaternion.Inverse(parent.localRotation) : Quaternion.identity;
            _skin.transform.localRotation = _upright;
            float scale = mouse ? style.mouseScale : style.heroScale;
            // Talon is drawn facing right, the other two facing left.
            _size = new Vector3(skin == DuskwardSkin.Talon ? scale : -scale,scale,1);
            _skin.transform.localScale = _size;
            _skin.GetComponent<SortingGroup>().sortingOrder = mouse ? 0 : 100;
            _previous = transform.position;
            if (mouse)
                gameObject.AddComponent<HealthBarAnchor>().Attach(parent.GetComponent<EnemyGFX>(), _skin.transform, spriteScale);

            var shadow = new GameObject("Contact shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(_skin.transform,false);
            shadow.sprite = style.shadow;
            shadow.color = new Color(.08f,.02f,.09f,.7f);
            shadow.transform.localScale = new Vector3(.92f,.18f,1);
            shadow.sortingOrder = -1;

            if (mouse)
            {
                _bite = GetComponent<EnemyAttack>();
                _death = GetComponent<EnemyDeath>();
                _death.OnDying += Fall;
            }
            else
            {
                _archer = _skin.GetComponent<ArcherRig>();
                if (_archer) _archer.AnimateBow(gameObject, GetComponentInChildren<ArrowAttack>());
                _sword = GetComponentInChildren<WeaponAnimator>();
                _sword.SwingStarted += Swing;
                _sword.AnimationEvents.OnCustomEvent += SwordEvent;
                _arc = new GameObject("Crescent").AddComponent<SpriteRenderer>();
                _arc.transform.SetParent(transform,false);
                _arc.sprite = style.arc;
                _arc.transform.localPosition = new Vector3(.25f,1.14f,0);
                _arc.transform.localScale = new Vector3(-1.55f,1.22f,1);
                _arc.sortingOrder = 101;
                _arc.enabled = false;
            }
        }

        private void OnEnable()
        {
            if (!_skin) return;
            _previous = transform.position;
            _dead = _attacking = false;
            _fall = _flash = 0;
            _skin.transform.localScale = _size;
            _skin.transform.localRotation = _upright;
            _skin.Play("Idle",0,0);
            _skin.ResetTrigger(Attack);
        }

        private void OnDestroy()
        {
            if (_death) _death.OnDying -= Fall;
            if (!_sword) return;
            _sword.SwingStarted -= Swing;
            if (_sword.AnimationEvents) _sword.AnimationEvents.OnCustomEvent -= SwordEvent;
        }

        private void Fall() => _dead = true;
        private void Swing()
        {
            _skin.SetTrigger(Attack);
            if (_archer) _archer.OnSwing();
        }

        private void SwordEvent(string value)
        {
            if (value == CodeBase.Common.AnimationEventNames.Hit) _flash = .15f;
        }

        private void LateUpdate()
        {
            if (!_skin || Time.deltaTime <= 0) return;
            if (_dead || _health.Current <= 0)
            {
                if (_arc) _arc.enabled = false;
                _fall = Mathf.Min(1,_fall + Time.deltaTime * 4);
                _skin.transform.localRotation = _upright * Quaternion.Euler(0,0,_fall*72);
                _skin.transform.localScale = _size * Mathf.Lerp(1,_bite ? 0 : .8f,_fall);
                return;
            }

            Vector3 pos = transform.position;
            _skin.SetBool(Running,(pos-_previous).sqrMagnitude > .000003f);
            _previous = pos;
            if (_bite)
            {
                if (_bite.IsAttacking && !_attacking) Swing();
                _attacking = _bite.IsAttacking;
            }
            if (!_arc) return;
            _arc.enabled = _flash > 0;
            if (_arc.enabled)
            {
                float remaining = _flash/.15f;
                _arc.color = new Color(1,.86f,.55f,remaining);
                _arc.transform.localRotation = Quaternion.Euler(0,0,remaining*80-55);
                _flash -= Time.deltaTime;
            }
        }
    }
}
