namespace CodeBase.Logic
{
    /// <summary>
    /// What kind of damage it is, for presentation (the damage number colour). Plain hits are Physical
    /// and show white; elements have their own colour.
    /// </summary>
    public enum DamageElement
    {
        Physical = 0,
        Fire = 1,
        Frost = 2,
        Poison = 3,
    }
}
