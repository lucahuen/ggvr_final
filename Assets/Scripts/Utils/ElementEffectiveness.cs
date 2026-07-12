/**
 * \brief Utility for determining elemental effectiveness between attacker and defender.
 * Returns a multiplier where: 2 = effective, 1 = neutral, 0.5 = resisted.
 */
public static class ElementEffectiveness
{
    private const float EffectiveDamage = 2f;
    private const float NeutralDamage = 1f;
    private const float ResistedDamage = 0.5f;


    /**
     * \brief Get the effectiveness multiplier for an attack vs a defense element.
     * \param attackElement Element type of the attacker.
     * \param defenseElement Element type of the defender.
     * \return Multiplier: 2 = effective, 1 = neutral, 0.5 = resisted.
     */
    public static float GetMultiplier(ElementType attackElement, ElementType defenseElement)
    {
        return (attackElement, defenseElement) switch
        {
            (ElementType.Fire, ElementType.Earth) => EffectiveDamage,
            (ElementType.Fire, ElementType.Water) => ResistedDamage,
            (ElementType.Water, ElementType.Fire) => EffectiveDamage,
            (ElementType.Water, ElementType.Air) => ResistedDamage,
            (ElementType.Earth, ElementType.Air) => EffectiveDamage,
            (ElementType.Earth, ElementType.Fire) => ResistedDamage,
            (ElementType.Air, ElementType.Water) => EffectiveDamage,
            (ElementType.Air, ElementType.Earth) => ResistedDamage,
            _ => NeutralDamage
        };
    }

    // Kept for existing callers while the project migrates to PascalCase naming.
    public static float getEffectiveness(
        ElementType attackElement,
        ElementType defenseElement) =>
        GetMultiplier(attackElement, defenseElement);
}
