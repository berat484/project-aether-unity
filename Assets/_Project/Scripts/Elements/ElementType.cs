namespace ProjectAether.Elements
{
    /// <summary>
    /// Core 4-element MVP set (expandable in future content updates).
    /// </summary>
    public enum ElementType
    {
        None = 0,
        Pyro = 1,
        Hydro = 2,
        Electro = 3,
        Anemo = 4
    }

    public enum ReactionCategory
    {
        /// <summary>Multiplies the triggering hit's damage (e.g., Vaporize).</summary>
        Amplifying,
        /// <summary>Deals separate reaction damage / utility effect (e.g., Overloaded, Swirl).</summary>
        Transformative
    }
}
