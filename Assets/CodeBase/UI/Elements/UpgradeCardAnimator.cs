using System;
using CodeBase.StaticData.Perk;
using MoreMountains.Tools;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    /// <summary>
    /// Extra motion for an upgrade card, on a wrapper ("rig") around the card so it never fights the card's own
    /// Feel flip, which animates the card root. Deal-in (fade, scale pop, tilt), a wobble right before the flip,
    /// a scale punch + glow burst when the face shows (stronger for a rarer perk), hover lift / press squash.
    /// Runs on unscaled time: the upgrade screen pauses the game.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class UpgradeCardAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float DealDuration = 0.35f;
        private const float DealStartScale = 0.6f;
        private const float DealStartTilt = 10f;

        private const float WobbleDuration = 0.3f;
        private const float WobbleAngle = 5f;
        private const float WobbleFrequency = 3f;

        private const float PunchDuration = 0.35f;

        private const float GlowSizeFactor = 1.6f;

        // Common, Rare, Epic.
        private static readonly float[] Punch = { 0.1f, 0.14f, 0.18f };
        private static readonly float[] GlowScale = { 1.25f, 1.35f, 1.45f };
        private static readonly float[] GlowDuration = { 0.5f, 0.62f, 0.75f };
        private static readonly Color[] GlowColor =
        {
            new Color(1f, 0.92f, 0.65f, 0.75f),
            new Color(0.4f, 0.68f, 1f, 0.9f),
            new Color(0.78f, 0.45f, 1f, 1f),
        };

        private const float HoverScale = 1.06f;
        private const float HoverLift = 14f;
        private const float PressScale = 0.95f;
        private const float DimmedAlpha = 0.55f;
        private const float Sharpness = 18f;

        private static Sprite _glowSprite;

        private RectTransform _rect;
        private CanvasGroup _group;
        private Image _glow;
        private MMTwoSidedUI _sides;
        private Action<UpgradeCardAnimator, bool> _hoverChanged;

        private float _dealDelay;
        private float _flipStart;
        private int _rarity;
        private float _clock;
        private float _revealTime = -1f;

        private bool _isFrozen;
        private bool _hovered;
        private bool _dimmed;
        private float _hover;
        private float _press;
        private float _dim;

        /// <param name="flipStart">Seconds from now until the card's flip begins (wobble ends there).</param>
        public void Construct(UpgradeButton card, float dealDelay, float flipStart, PerkRarity rarity,
            Action<UpgradeCardAnimator, bool> hoverChanged)
        {
            _rect = (RectTransform)transform;
            _group = GetComponent<CanvasGroup>();
            _dealDelay = dealDelay;
            _flipStart = flipStart;
            _rarity = (int)rarity;
            _hoverChanged = hoverChanged;

            _rect.sizeDelta = ((RectTransform)card.transform).sizeDelta;
            CreateGlow();

            _sides = card.GetComponent<MMTwoSidedUI>();
            if (_sides != null)
                _sides.OnFlip.AddListener(OnSideFlipped);

            Apply();
        }

        public void SetDimmed(bool dimmed) => _dimmed = dimmed;

        /// <summary>The choice is made: the card stays on the screen but does not react any more.</summary>
        public void Freeze(bool isTaken)
        {
            _isFrozen = true;
            _hovered = false;
            _dimmed = !isTaken;
            _group.interactable = false;
            _group.blocksRaycasts = false;
        }

        private void OnDestroy()
        {
            if (_sides != null)
                _sides.OnFlip.RemoveListener(OnSideFlipped);
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHovered(true);

        public void OnPointerExit(PointerEventData eventData) => SetHovered(false);

        private void SetHovered(bool hovered)
        {
            if (_isFrozen || _hovered == hovered)
                return;
            _hovered = hovered;
            _hoverChanged?.Invoke(this, hovered);
        }

        // Fires when the card's scale crosses 0; the face is showing once the scale is positive again.
        private void OnSideFlipped()
        {
            if (_sides.transform.localScale.x >= 0f)
                _revealTime = _clock;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _clock += dt;

            bool pressed = _hovered && Pointer.current != null && Pointer.current.press.isPressed;
            float blend = 1f - Mathf.Exp(-Sharpness * dt);
            _hover = Mathf.Lerp(_hover, _hovered ? 1f : 0f, blend);
            _press = Mathf.Lerp(_press, pressed ? 1f : 0f, blend);
            _dim = Mathf.Lerp(_dim, _dimmed ? 1f : 0f, blend);

            Apply();
        }

        private void Apply()
        {
            // Deal-in
            float deal = Mathf.Clamp01((_clock - _dealDelay) / DealDuration);
            float dealScale = Mathf.LerpUnclamped(DealStartScale, 1f, EaseOutBack(deal));
            float tilt = Mathf.Lerp(DealStartTilt, 0f, EaseOutCubic(deal));
            float alpha = Mathf.Clamp01(deal * 3f);

            // Wobble before the flip
            float wobbleStart = _flipStart - WobbleDuration;
            if (_revealTime < 0f && _clock > wobbleStart && _clock < _flipStart)
            {
                float w = (_clock - wobbleStart) / WobbleDuration;
                tilt += Mathf.Sin(w * Mathf.PI * 2f * WobbleFrequency) * WobbleAngle * Mathf.Sin(w * Mathf.PI);
            }

            // Reveal punch + glow
            float punch = 1f;
            if (_revealTime >= 0f)
            {
                float p = Mathf.Clamp01((_clock - _revealTime) / PunchDuration);
                punch += Punch[_rarity] * Mathf.Sin(p * Mathf.PI) * (1f - p * 0.5f);
                UpdateGlow(_clock - _revealTime);
            }

            float scale = dealScale * punch * Mathf.Lerp(1f, HoverScale, _hover) * Mathf.Lerp(1f, PressScale, _press);
            _rect.localScale = new Vector3(scale, scale, 1f);
            _rect.localRotation = Quaternion.Euler(0f, 0f, tilt);
            _rect.anchoredPosition = new Vector2(0f, HoverLift * _hover);
            _group.alpha = alpha * Mathf.Lerp(1f, DimmedAlpha, _dim);
        }

        private void UpdateGlow(float time)
        {
            if (_glow == null)
                return;

            float p = Mathf.Clamp01(time / GlowDuration[_rarity]);
            float size = Mathf.Lerp(0.7f, GlowScale[_rarity], EaseOutCubic(p));
            _glow.rectTransform.localScale = new Vector3(size, size, 1f);

            Color color = GlowColor[_rarity];
            color.a *= 1f - p;
            _glow.color = color;
            _glow.enabled = p < 1f;
        }

        private void CreateGlow()
        {
            var glowObject = new GameObject("RevealGlow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            glowObject.layer = gameObject.layer;
            var glowRect = (RectTransform)glowObject.transform;
            glowRect.SetParent(transform, false);
            glowRect.SetAsFirstSibling();
            glowRect.sizeDelta = _rect.sizeDelta * GlowSizeFactor;

            _glow = glowObject.GetComponent<Image>();
            _glow.sprite = GlowSprite();
            _glow.raycastTarget = false;
            _glow.enabled = false;
        }

        private static Sprite GlowSprite()
        {
            if (_glowSprite != null)
                return _glowSprite;

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                name = "UpgradeCardGlow"
            };
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Clamp01(new Vector2((x - half) / half, (y - half) / half).magnitude);
                float a = (1f - d) * (1f - d);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply();

            _glowSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
            _glowSprite.name = "UpgradeCardGlow";
            return _glowSprite;
        }

        private static float EaseOutCubic(float t)
        {
            float u = 1f - t;
            return 1f - u * u * u;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
