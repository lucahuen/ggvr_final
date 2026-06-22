public static class ElementEffectiveness
{
    int effectiveDamange = 2;
    int neutralDamage = 1;
    int ineffectiveDamage = 0;
    public static int getEffectiveness(ElementType attackElement, ElementType defenseElement)
    {
        return (attackElement, defenseElement) switch
        {
            (ElementType.Fire, ElementType.Earth) => effectiveDamange,
            (ElementType.Fire, ElementType.Water) => ineffectiveDamage,
            (ElementType.Water, ElementType.Fire) => effectiveDamange,
            (ElementType.Water, ElementType.Air) => ineffectiveDamage,
            (ElementType.Earth, ElementType.Air) => effectiveDamange,
            (ElementType.Earth, ElementType.Fire) => ineffectiveDamage,
            (ElementType.Air, ElementType.Water) => effectiveDamange,
            (ElementType.Air, ElementType.Earth) => ineffectiveDamage,
            _ => neutralDamage
        };

    }
}