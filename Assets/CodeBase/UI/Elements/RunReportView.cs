using CodeBase.Infrastructure.Services.MetaProgress;
using TMPro;
using UnityEngine;

namespace CodeBase.UI.Elements
{
    /// <summary>The run's fights on the Win / Game Over screens: kills, time and, after a death, the wave and the killer.</summary>
    public class RunReportView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _killsText;
        [SerializeField] private TextMeshProUGUI _timeText;

        [Header("Game Over only (may be empty)")]
        [SerializeField] private TextMeshProUGUI _waveText;
        [SerializeField] private TextMeshProUGUI _waveProgressText;
        [SerializeField] private TextMeshProUGUI _killerText;

        public void Show(RunReport report)
        {
            _killsText.text = report.Kills.ToString();
            _timeText.text = report.Time;

            if (_waveText != null)
                _waveText.text = report.Wave;
            if (_waveProgressText != null)
                _waveProgressText.text = report.WaveProgress;
            if (_killerText != null)
                _killerText.text = string.IsNullOrEmpty(report.Killer) ? string.Empty : $"Slain by: {report.Killer}";
        }
    }
}
