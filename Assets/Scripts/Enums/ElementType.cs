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
}