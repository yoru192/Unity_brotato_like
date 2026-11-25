namespace CodeBase.Logic.Arena
{
    /// <summary>Playable area of an arena inside its bounds rectangle.</summary>
    public enum ArenaShape
    {
        Rectangle = 0,
        // The ellipse inscribed in the bounds; the corners outside it are filled with the border wall.
        Ellipse = 1,
    }
}
