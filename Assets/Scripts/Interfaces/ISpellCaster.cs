/// <summary>
/// Common interface for objects that can cast spells.
/// </summary>
public interface ISpellCaster
{
    /// <summary>
    /// Attempts to cast a spell.
    /// </summary>
    /// <param name="spellType">The spell type to cast.</param>
    /// <returns>True if the cast request was accepted.</returns>
    bool TryCast(SpellType spellType);
}