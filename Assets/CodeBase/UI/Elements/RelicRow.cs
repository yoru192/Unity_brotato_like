using System.Collections.Generic;
using CodeBase.Data;
using CodeBase.Infrastructure.Services;
using CodeBase.Infrastructure.Services.PersistentProgress;
using CodeBase.Infrastructure.Services.Relic;
using CodeBase.StaticData;
using CodeBase.StaticData.Relic;
using UnityEngine;

namespace CodeBase.UI.Elements
{
    /// <summary>Relics of the run with tooltips: on the map, in the HUD and on the pause screen.</summary>
    public class RelicRow : MonoBehaviour
    {
        [SerializeField] private Transform container;
        [SerializeField] private RelicIcon iconPrefab;
        [SerializeField] private RelicTooltip tooltip;

        private readonly List<RelicIcon> _icons = new List<RelicIcon>();

        private IRelicService _relics;
        private IStaticDataService _staticData;
        private IPersistentProgressService _progress;

        private void Awake()
        {
            _relics = AllServices.Container.Single<IRelicService>();
            _staticData = AllServices.Container.Single<IStaticDataService>();
            _progress = AllServices.Container.Single<IPersistentProgressService>();
        }

        private void OnEnable()
        {
            _relics.Changed += Rebuild;
            _relics.CounterChanged += ShowCounter;
            Rebuild();
        }

        private void OnDisable()
        {
            _relics.Changed -= Rebuild;
            _relics.CounterChanged -= ShowCounter;
        }

        private void Rebuild()
        {
            tooltip.Hide();
            foreach (RelicIcon icon in _icons)
                Destroy(icon.gameObject);
            _icons.Clear();

            foreach (RelicEntry entry in _progress.Progress.playerState.relics)
            {
                RelicStaticData relic = _staticData.GetAllRelics().Find(data => data.id == entry.id);
                if (relic == null) continue;

                RelicIcon icon = Instantiate(iconPrefab, container);
                icon.Construct(relic, ShowTooltip, tooltip.Hide);
                icon.ShowCounter(entry.counter);
                _icons.Add(icon);
            }
        }

        private void ShowCounter(RelicId id)
        {
            foreach (RelicIcon icon in _icons)
            {
                if (icon.Relic.id == id)
                    icon.ShowCounter(_relics.GetCounter(id));
            }
        }

        private void ShowTooltip(RelicIcon icon) => tooltip.Show(icon.Relic, (RectTransform)icon.transform);
    }
}
