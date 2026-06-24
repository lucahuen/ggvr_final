using System;
using UnityEngine;

/**
 * \brief Manages the logic of the Movement Grid, including the mapping between grid coordinates
 *        and their corresponding world-space positions.
*/
public class GridManager : IGridManager
{
    private Grid grid;
    private Vector3 origin;
    private float cellSize;

    public int Width => grid.Width;
    public int Height => grid.Height;
    public Vector3 Origin => origin;
    public float CellSize => cellSize;

    public event Action OnGridChanged;
    public event Action OnGridCleared;
    public event Action<Vector2Int> OnCellBlocked;

    public event Action<int, Vector2Int> OnUnitInserted;
    public event Action<int, Vector2Int> OnUnitMoved;
    public event Action<int> OnUnitRemoved;

    public event Action<int, Vector2Int> OnObstacleInserted;
    public event Action<int, Vector2Int> OnObstacleMoved;
    public event Action<int> OnObstacleRemoved;

    /**
     * \brief Initializes the grid manager with a specified width, height, world origin, and cell size.
     * \param width The width of the grid.
     * \param height The height of the grid.
     * \param origin The world-space position corresponding to the center of cell (0, 0).
     * \param cellSize The world-space size of a single cell. Defaults to 1.
    */
    public GridManager(int width, int height, Vector3 origin, float cellSize = 1f)
    {
        grid = new Grid(width, height);
        this.origin = origin;
        this.cellSize = cellSize;
    }

    /**
     * \brief Changes the dimensions of the grid and clears all cells.
     * \param width The new width of the grid.
     * \param height The new height of the grid.
    */
    public void ChangeGrid(int width, int height, Vector3 origin, float cellSize = 1f)
    {
        grid = new Grid(width, height);
        this.origin = origin;
        this.cellSize = cellSize;
        OnGridChanged?.Invoke();
    }

    /**
     * \brief Clears the grid by resetting all cells to traversable and removing any objects.
    */
    public void ClearGrid()
    {
        for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                Cell cell = grid.GetCell(x, y);
                cell.cellType = CellType.Traversable;
                cell.objectID = -1;
            }

        OnGridCleared?.Invoke();
    }

    /**
     * \brief Inserts a unit into the grid at the specified coordinates.
     * \param x The X coordinate of the cell where the unit will be placed.
     * \param y The Y coordinate of the cell where the unit will be placed.
     * \param objectID The ID of the unit to be placed in the cell.
    */
    public void InsertUnit(int x, int y, int objectID)
    {
        if (grid.InBounds(x, y) && grid.GetCell(x, y).cellType == CellType.Traversable)
        {
            grid.GetCell(x, y).objectID = objectID;
            OnUnitInserted?.Invoke(objectID, new Vector2Int(x, y));
        }
    }

    /**
     * \brief Moves a unit to a new position in the grid.
     * \param objectID The ID of the unit to be moved.
     * \param newX The new X coordinate of the cell where the unit will be placed.
     * \param newY The new Y coordinate of the cell where the unit will be placed.
    */
    public void MoveUnitByID(int objectID, int newX, int newY)
    {
        if (grid.InBounds(newX, newY) && isCellAvailable(newX, newY))
        {
            ClearUnitFromGrid(objectID);
            grid.GetCell(newX, newY).objectID = objectID;
            OnUnitMoved?.Invoke(objectID, new Vector2Int(newX, newY));
        }
    }

    /**
     * \brief Gets the unit ID on a specific cell.
     * \param x The X coordinate of the cell.
     * \param y The Y coordinate of the cell.
     * \return The unit ID on the cell, or -1 if no unit is present.
    */
    public int UnitOnCell(int x, int y)
    {
        if (grid.InBounds(x, y) && grid.GetCell(x, y).cellType == CellType.Traversable)
            return grid.GetCell(x, y).objectID;
        return -1;
    }

    /**
     * \brief Removes a unit from the grid based on its ID.
     * \param objectID The ID of the unit to be removed.
    */
    public void RemoveUnitByID(int objectID)
    {
        ClearUnitFromGrid(objectID);
        OnUnitRemoved?.Invoke(objectID);
    }

    /**
     * \brief Internal helper that clears a unit's objectID from whichever traversable cell it occupies,
     *        without firing OnUnitRemoved. Used by both RemoveUnitByID and MoveUnitByID.
     * \param objectID The ID of the unit to clear from the grid.
    */
    private void ClearUnitFromGrid(int objectID)
    {
        for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                Cell cell = grid.GetCell(x, y);
                if (cell.cellType == CellType.Traversable && cell.objectID == objectID)
                    cell.objectID = -1;
            }
    }

    /**
     * \brief Blocks a cell in the grid.
     * \param x The X coordinate of the cell to be blocked.
     * \param y The Y coordinate of the cell to be blocked.
    */
    public void BlockCell(int x, int y)
    {
        if (grid.InBounds(x, y))
        {
            grid.GetCell(x, y).cellType = CellType.Blocked;
            OnCellBlocked?.Invoke(new Vector2Int(x, y));
        }
    }

    /**
     * \brief Adds an obstacle to a cell in the grid.
     * \param x The X coordinate of the cell where the obstacle will be placed.
     * \param y The Y coordinate of the cell where the obstacle will be placed.
     * \param objectID The ID of the obstacle to be placed.
    */    
    public void InsertObstacle(int x, int y, int objectID)
    {
        if (grid.InBounds(x, y) && grid.GetCell(x, y).cellType == CellType.Traversable)
        {
            grid.GetCell(x, y).cellType = CellType.Obstacle;
            grid.GetCell(x, y).objectID = objectID;
            OnObstacleInserted?.Invoke(objectID, new Vector2Int(x, y));
        }
    }

    /**
     * \brief Removes an obstacle from a cell in the grid, making it traversable again.
     * \param objectID The ID of the obstacle to be removed.
    */
    public void RemoveObstacleByID(int objectID)
    {
        for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                if (grid.GetCell(x, y).objectID == objectID)
                {
                    grid.GetCell(x, y).cellType = CellType.Traversable;
                    grid.GetCell(x, y).objectID = -1;
                }
            }

        OnObstacleRemoved?.Invoke(objectID);
    }

    /**
     * \brief Moves an obstacle to a new position in the grid.
     * \param objectID The ID of the obstacle to be moved.
     * \param newX The new X coordinate of the cell where the unit will be placed.
     * \param newY The new Y coordinate of the cell where the unit will be placed.
    */
    public void MoveObstacleByID(int objectID, int newX, int newY)
    {
        if (grid.InBounds(newX, newY) && isCellAvailable(newX, newY))
        {
            ClearObstacleFromGrid(objectID);
            grid.GetCell(newX, newY).objectID = objectID;
            grid.GetCell(newX, newY).cellType = CellType.Obstacle;
            OnObstacleMoved?.Invoke(objectID, new Vector2Int(newX, newY));
        }
    }

    /**
     * \brief Internal helper that clears a unit's objectID from whichever traversable cell it occupies,
     *        without firing OnUnitRemoved. Used by both RemoveUnitByID and MoveUnitByID.
     * \param objectID The ID of the unit to clear from the grid.
    */
    private void ClearObstacleFromGrid(int objectID)
    {
        for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                Cell cell = grid.GetCell(x, y);
                if (cell.cellType == CellType.Obstacle && cell.objectID == objectID)
                    cell.objectID = -1;
            }
    }


    

    /**
     * \brief Checks if a cell is available for traversal (i.e., it is traversable and has no object).
     * \param x The X coordinate of the cell to check.
     * \param y The Y coordinate of the cell to check.
     * \return True if the cell is available, false otherwise.
    */
    public bool isCellAvailable(int x, int y)
    {
        if (grid.InBounds(x, y))
        {
            Cell cell = grid.GetCell(x, y);
            return cell.cellType == CellType.Traversable && cell.objectID == -1;
        }
        return false;
    }

    /**
     * \brief Checks if a cell is obstructed (i.e., it is either blocked or has an obstacle).
     * \param x The X coordinate of the cell to check.
     * \param y The Y coordinate of the cell to check.
     * \return True if the cell is obstructed, false otherwise.
    */
    public bool isCellObstructed(int x, int y)
    {
        if (grid.InBounds(x, y))
        {
            return grid.GetCell(x, y).cellType == CellType.Obstacle || grid.GetCell(x, y).cellType == CellType.Blocked;
        }
        return false;
    }

    /**
     * \brief Gets the CellType of a specific cell.
     * \param x The X coordinate of the cell.
     * \param y The Y coordinate of the cell.
     * \return The CellType of the cell at (x, y).
    */
    public CellType GetCellType(int x, int y)
    {
        return grid.GetCell(x, y).cellType;
    }

    /**
     * \brief Retrieves the position of a unit based on its ID.
     * \param objectID The ID of the unit to find.
     * \return A Vector2Int representing the (x, y) coordinates of the unit, or (-1, -1) if not found.
    */
    public Vector2Int GetUnitPosition(int objectID)
    {
        for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                Cell cell = grid.GetCell(x, y);
                if (cell.cellType == CellType.Traversable)
                {
                    if (cell.objectID == objectID)
                        return new Vector2Int(x, y);
                };
            }
        return new Vector2Int(-1, -1);
    }

    /**
     * \brief Retrieves the position of an obstacle based on its ID.
     * \param objectID The ID of the obstacle to find.
     * \return A Vector2Int representing the (x, y) coordinates of the obstacle, or (-1, -1) if not found.
    */
    public Vector2Int GetObstaclePosition(int objectID)
    {
        for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                Cell cell = grid.GetCell(x, y);
                if (cell.cellType == CellType.Obstacle)
                {
                    if (cell.objectID == objectID)
                        return new Vector2Int(x, y);
                };
            }
        return new Vector2Int(-1, -1);
    }

    /**
     * \brief Converts a grid coordinate into its corresponding world-space position (the center of the cell).
     * \param x The X coordinate of the cell.
     * \param y The Y coordinate of the cell.
     * \return The world-space position of the center of that cell.
    */
    public Vector3 GetWorldPositionByCell(int x, int y)
    {
        return origin + new Vector3(x * cellSize, 0, y * cellSize);
    }

    /**
     * \brief Converts a grid coordinate of a Units objectID into its corresponding world-space position (the center of the cell).
     * \param objectID The id of the Units we are looking for.
     * \return The world-space position of the center of that cell.
    */
    public Vector3 GetWorldPositionByUnitID(int objectID)
    {
        Vector2Int vector = GetUnitPosition(objectID);

        return origin + new Vector3(vector.x * cellSize, 0, vector.y * cellSize);
    }

    /**
     * \brief Converts a grid coordinate of an Obstacles objectID into its corresponding world-space position (the center of the cell).
     * \param objectID The id of the Units we are looking for.
     * \return The world-space position of the center of that cell.
    */
    public Vector3 GetWorldPositionByObstacleID(int objectID)
    {
        Vector2Int vector = GetObstaclePosition(objectID);

        return origin + new Vector3(vector.x * cellSize, 0, vector.y * cellSize);
    }
}