using UnityEngine;

/**
 *\brief A Cell of the Grid. objectID -1 = no Object.
*/
public class Cell
{
    public Vector2Int position;
    public CellType cellType;
    public int objectID = -1;
}