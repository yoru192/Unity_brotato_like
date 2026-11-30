using UnityEngine;
using Febucci.UI;
using Random = UnityEngine.Random;

namespace CodeBase.UI.Elements
{
    public class DamageNumber : MonoBehaviour
    {
        [Header("Час життя")]
        [SerializeField] private float lifetime = 1.2f;

        [Header("Рух")]
        [SerializeField] private float moveSpeedY = 1.5f;
        [SerializeField] private float moveSpeedX = 0.4f;

        [Header("Кольори (звичайний удар білий, критикал червоний; колір мають лише стихії та лікування)")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color fireColor = new Color(1f, 0.55f, 0.15f);
        [SerializeField] private Color frostColor = new Color(0.5f, 0.85f, 1f);
        [SerializeField] private Color poisonColor = new Color(0.75f, 0.45f, 1f);
        [SerializeField] private Color healColor = new Color(0.35f, 1f, 0.45f);

        [Header("Miss / Block")]
        [SerializeField] private Color missColor = new Color(0.7f, 0.7f, 0.7f);

        private float _timer;
        private float _directionX;
        private TypewriterByCharacter _typewriter;
        private DamageNumberCanvas _pool;
        private GameObject _prefab;

        private void Awake()
        {
            _typewriter = GetComponent<TypewriterByCharacter>();
        }

        /// <param name="amount">Damage taken, or HP restored for <see cref="DamageNumberKind.Heal"/>.</param>
        public void Initialize(float amount, DamageNumberKind kind = DamageNumberKind.Normal)
        {
            string text;

            switch (kind)
            {
                case DamageNumberKind.Miss:
                    text = $"<color=#{Hex(missColor)}><i>Miss!</i></color>";
                    break;
                case DamageNumberKind.Blocked:
                    text = $"<color=#{Hex(missColor)}><size=75%><i>Block</i></size> -{amount}</color>";
                    break;
                case DamageNumberKind.Critical:
                    text = $"<color=red><size=140%>-{amount}!</size></color>";
                    break;
                case DamageNumberKind.Heal:
                    text = $"<color=#{Hex(healColor)}>+{amount}</color>";
                    break;
                default:
                    text = $"<color=#{Hex(ColorFor(kind))}>-{amount}</color>";
                    break;
            }

            _typewriter.ShowText(text);
            _timer = lifetime;
            _directionX = Random.Range(-1f, 1f);
        }

        private void Update()
        {
            transform.position += new Vector3(
                _directionX * moveSpeedX * Time.deltaTime,
                moveSpeedY * Time.deltaTime,
                0f);

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
                Despawn();
        }

        /// <summary>Викликається пулом одразу після створення екземпляра.</summary>
        public void SetPool(DamageNumberCanvas pool, GameObject prefab)
        {
            _pool = pool;
            _prefab = prefab;
        }

        private void Despawn()
        {
            if (_pool != null)
                _pool.Release(this, _prefab);
            else
                Destroy(gameObject);
        }

        private Color ColorFor(DamageNumberKind kind)
        {
            switch (kind)
            {
                case DamageNumberKind.Fire: return fireColor;
                case DamageNumberKind.Frost: return frostColor;
                case DamageNumberKind.Poison: return poisonColor;
                default: return normalColor;
            }
        }

        private static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);
    }
}