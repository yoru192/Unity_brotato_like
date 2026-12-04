using System.Collections.Generic;
using CodeBase.Logic;
using CodeBase.StaticData.Enemy;
using UnityEngine;

namespace CodeBase.Enemy
{
    /// <summary>
    /// Champion modifier on a normal enemy (added and activated by <c>GameFactory.MakeChampion</c>): more HP, a bigger
    /// sprite, a bigger reward, and an aura that buffs the allies around it (<see cref="EnemyAuraBuffs"/>) while it is
    /// alive. A coloured ring on the ground shows the aura and its kind. Pooled enemies are reused as normal ones, so
    /// everything is undone in <see cref="OnSpawn"/> / <see cref="OnDespawn"/>.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class ChampionAura : MonoBehaviour, IPoolable
    {
        private const float ScanInterval = 0.2f;
        private const int RingSegments = 64;
        private const float PulseSpeed = 2.5f;
        private const float PulseDepth = 0.25f;

        private static readonly Collider2D[] Buffer = new Collider2D[128];
        private static readonly ContactFilter2D AllLayers = new ContactFilter2D { useTriggers = true };
        private static readonly HashSet<EnemyHealth> Seen = new HashSet<EnemyHealth>();

        private EnemyHealth _health;
        private EnemyDeath _death;
        private EnemyGFX _gfx;

        private ChampionStaticData _data;
        private ChampionAuraKind _kind;
        private bool _isActive;
        private float _scanTimer;

        private GameObject _visual;
        private LineRenderer _ring;
        private LineRenderer _marker;
        private SpriteRenderer _area;
        private Color _ringColor;

        /// <summary>Alive champion whose aura is working.</summary>
        public bool IsActive => _isActive;

        public ChampionAuraKind Kind => _kind;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _death = GetComponent<EnemyDeath>();
            _gfx = GetComponentInChildren<EnemyGFX>();
        }

        private void OnEnable()
        {
            if (_death != null)
                _death.OnDying += OnDying;
        }

        private void OnDisable()
        {
            if (_death != null)
                _death.OnDying -= OnDying;
            Deactivate();
        }

        /// <summary>Turns this (freshly spawned, full HP) enemy into a champion with the given aura.</summary>
        public void Activate(ChampionAuraKind kind, ChampionStaticData data)
        {
            _data = data;
            _kind = kind;
            _isActive = true;
            _scanTimer = 0f;

            _health.Max *= data.healthMultiplier;
            _health.Current = _health.Max;
            if (_gfx != null)
                _gfx.ScaleMultiplier = data.scaleMultiplier;
            if (_death != null)
                _death.RewardMultiplier = data.rewardMultiplier;

            ShowVisual(data.ColorFor(kind));
        }

        private void Update()
        {
            if (!_isActive) return;

            PulseRing();

            _scanTimer -= Time.deltaTime;
            if (_scanTimer > 0f) return;
            _scanTimer = ScanInterval;

            BuffAllies();
        }

        private void BuffAllies()
        {
            Seen.Clear();
            int count = Physics2D.OverlapCircle(transform.position, _data.auraRadius, AllLayers, Buffer);
            for (int i = 0; i < count; i++)
            {
                // Enemies have several colliders on mixed layers: filter by EnemyHealth and dedupe.
                EnemyHealth ally = Buffer[i].GetComponentInParent<EnemyHealth>();
                if (!IsBuffTarget(ally, _health) || !Seen.Add(ally)) continue;

                if (ally.TryGetComponent(out EnemyAuraBuffs buffs))
                    buffs.Refresh(_kind, _data);
            }
            Seen.Clear();
        }

        /// <summary>Allies that get the aura: alive enemies other than the champion itself, never a boss.</summary>
        public static bool IsBuffTarget(EnemyHealth target, EnemyHealth champion) =>
            target != null && target != champion && target.Current > 0f && target.GetComponent<BossBrain>() == null;

        /// <summary>A random aura kind (all kinds equally likely).</summary>
        public static ChampionAuraKind RandomKind() =>
            (ChampionAuraKind)Random.Range(0, (int)ChampionAuraKind.Fury + 1);

        // The aura dies with the champion; buffs on allies run out on their own (EnemyAuraBuffs.Linger).
        private void OnDying() => Deactivate();

        private void Deactivate()
        {
            _isActive = false;
            if (_gfx != null)
                _gfx.ScaleMultiplier = 1f;
            if (_visual != null)
                _visual.SetActive(false);
        }

        public void OnSpawn() => Deactivate();

        public void OnDespawn() => Deactivate();

        // ---------- Visual ----------

        private void ShowVisual(Color color)
        {
            if (_visual == null)
                CreateVisual();

            _visual.SetActive(true);
            _ringColor = color;
            _ringColor.a = _data.ringAlpha;
            _ring.startColor = _ringColor;
            _ring.endColor = _ringColor;
            _ring.startWidth = _data.ringWidth;
            _ring.endWidth = _data.ringWidth;
            if (_data.ringMaterial != null)
                _ring.sharedMaterial = _data.ringMaterial;

            BuildCircle(_ring, _data.auraRadius);

            Color markerColor = color;
            markerColor.a = 1f;
            _marker.startColor = markerColor;
            _marker.endColor = markerColor;
            _marker.startWidth = _data.markerWidth;
            _marker.endWidth = _data.markerWidth;
            if (_data.ringMaterial != null)
                _marker.sharedMaterial = _data.ringMaterial;
            BuildCircle(_marker, _data.markerRadius);

            _area.enabled = _data.areaSprite != null;
            if (_data.areaSprite != null)
            {
                _area.sprite = _data.areaSprite;
                if (_data.areaMaterial != null)
                    _area.sharedMaterial = _data.areaMaterial;
                Color areaColor = color;
                areaColor.a = _data.areaAlpha;
                _area.color = areaColor;
                SetCenteredScale(_area, _data.auraRadius * 2f / Mathf.Max(0.01f, _data.areaSprite.bounds.size.x));
            }
        }

        private void PulseRing()
        {
            Color color = _ringColor;
            color.a *= 1f - PulseDepth * (0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed * Mathf.PI * 2f));
            _ring.startColor = color;
            _ring.endColor = color;
        }

        private void CreateVisual()
        {
            _visual = new GameObject("ChampionAura");
            _visual.transform.SetParent(transform, false);

            _ring = CreateCircle(_visual.transform, "Ring");

            _marker = CreateCircle(_visual.transform, "Marker");
            // Flattened like the hero's and enemies' ground shadows.
            _marker.transform.localScale = new Vector3(1f, 0.5f, 1f);

            var areaObject = new GameObject("Area");
            areaObject.transform.SetParent(_visual.transform, false);
            _area = areaObject.AddComponent<SpriteRenderer>();
            _area.sortingOrder = -1;
        }

        private static LineRenderer CreateCircle(Transform parent, string name)
        {
            var circleObject = new GameObject(name);
            circleObject.transform.SetParent(parent, false);
            var circle = circleObject.AddComponent<LineRenderer>();
            circle.useWorldSpace = false;
            circle.loop = true;
            circle.positionCount = RingSegments;
            circle.numCapVertices = 0;
            circle.sortingOrder = 1;
            return circle;
        }

        private static void BuildCircle(LineRenderer circle, float radius)
        {
            float step = Mathf.PI * 2f / RingSegments;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = step * i;
                circle.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
            }
        }

        // The UI kit circle sprite has its pivot on the left edge: keep its centre on the champion
        // (same as GroundTelegraph).
        private static void SetCenteredScale(SpriteRenderer circle, float scale)
        {
            Transform circleTransform = circle.transform;
            circleTransform.localScale = new Vector3(scale, scale, 1f);
            Vector3 spriteCentre = circle.sprite.bounds.center;
            circleTransform.localPosition = new Vector3(-spriteCentre.x * scale, -spriteCentre.y * scale, 0f);
        }
    }
}
