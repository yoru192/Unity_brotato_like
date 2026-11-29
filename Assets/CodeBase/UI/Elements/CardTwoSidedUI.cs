using MoreMountains.Tools;

namespace CodeBase.UI.Elements
{
    /// <summary>
    /// <see cref="MMTwoSidedUI"/> with the initial side fixed. Feel's Initialization shows the front when the
    /// scale is below the threshold (inverted compared to its Update), so a card whose flip feedback already
    /// set a negative scale before this Start ran showed its mirrored front through the whole flip.
    /// </summary>
    public class CardTwoSidedUI : MMTwoSidedUI
    {
        protected override void Initialization()
        {
            base.Initialization();
            Front.SetActive(!BackVisible);
            Back.SetActive(BackVisible);
        }
    }
}
