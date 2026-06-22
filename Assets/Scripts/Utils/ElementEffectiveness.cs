/**
 * \brief Utility for determining elemental effectiveness between attacker and defender.
 * Returns an integer multiplier where: 2 = effective, 1 = neutral, 0 = ineffective.
 */
public static class ElementEffectiveness
{
    private const int effectiveDamage = 2;
    private const int neutralDamage = 1;
    private const int ineffectiveDamage = 0;


    /**
     * \brief Get the effectiveness multiplier for an attack vs a defense element.
     * \param attackElement Element type of the attacker.
     * \param defenseElement Element type of the defender.
     * \return Integer multiplier: 2 = effective, 1 = neutral, 0 = ineffective.
     */
    public static int getEffectiveness(ElementType attackElement, ElementType defenseElement)
    {
        return (attackElement, defenseElement) switch
        {
            (ElementType.Fire, ElementType.Earth) => effectiveDamage,
            (ElementType.Fire, ElementType.Water) => ineffectiveDamage,
            (ElementType.Water, ElementType.Fire) => effectiveDamage,
            (ElementType.Water, ElementType.Air) => ineffectiveDamage,
            (ElementType.Earth, ElementType.Air) => effectiveDamage,
            (ElementType.Earth, ElementType.Fire) => ineffectiveDamage,
            (ElementType.Air, ElementType.Water) => effectiveDamage,
            (ElementType.Air, ElementType.Earth) => ineffectiveDamage,
            _ => neutralDamage
        };

    }
}