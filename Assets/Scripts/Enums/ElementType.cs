using System;
using Unity.VisualScripting;
using UnityEngine;

public enum ElementType
{
    Fire,
    Water,
    Earth,
    Air
}

public static class ElementExtensions
{
    public static Color GetColor(this ElementType element)
    {
        switch (element)
        {
            case ElementType.Fire: return new Color(1.0f, 0.16f, 0.0f);      
            case ElementType.Water: return new Color(0.0f, 0.55f, 0.85f); 
            case ElementType.Air: return new Color(0.82f, 0.82f, 0.85f);    
            case ElementType.Earth: return new Color(0.13f, 0.65f, 0.2f);  
            default: return Color.white;
        }
    }

    public static float GetIntensity(this ElementType element)
    {
        switch (element)
        {
            case ElementType.Fire: return 2.5f;
            case ElementType.Water: return 0.6f;
            case ElementType.Air: return 0.1f;
            case ElementType.Earth: return 1.5f;
            default: return 1.0f;
        }
    }

    public static float GetDamageMultiplierOnAttacking(this ElementType attacker, ElementType defender)
    {
        // Effective (1.0)
        if ((attacker == ElementType.Water && defender == ElementType.Fire) ||
            (attacker == ElementType.Fire && defender == ElementType.Earth) ||
            (attacker == ElementType.Earth && defender == ElementType.Air) ||
            (attacker == ElementType.Air && defender == ElementType.Water))
        {
            return 1f;
        }

        // Not effective (0.0)
        if ((attacker == ElementType.Fire && defender == ElementType.Water) ||
            (attacker == ElementType.Earth && defender == ElementType.Fire) ||
            (attacker == ElementType.Air && defender == ElementType.Earth) ||
            (attacker == ElementType.Water && defender == ElementType.Air))
        {
            return 0f;
        }

        // Everything else (self vs self, and the diagonal pairs
        // Water<->Earth, Fire<->Air) is neutral
        return 0.5f;
    }

    public static float GetDamageMultiplierOnDefending(this ElementType defender, ElementType attacker)
    {
        return attacker.GetDamageMultiplierOnAttacking(defender);
    }

    public static ElementType GetRandomElement()
    {
        var values = (ElementType[])Enum.GetValues(typeof(ElementType));
        return values[UnityEngine.Random.Range(0, values.Length)];
    }

}