using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBase.UI.Elements
{
    /// <summary>One line of the build list on the pause screen: icon, name and how many times it was taken.</summary>
    public class BuildEntryView : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _count;

        public void Show(BuildEntry entry)
        {
            _icon.sprite = entry.Icon;
            _icon.enabled = entry.Icon != null;
            _name.text = entry.Name;
            _count.text = entry.Count;
        }
    }
}
