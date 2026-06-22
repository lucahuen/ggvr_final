using UnityEngine;

public class GridManager : IGridManager
{
    private Grid grid;

    /**
     * \brief Initializes the grid manager with a specified width and height.
     * \param width The width of the grid.
     * \param height The height of the grid.
    */
    public GridManager(int width, int height)
    {
        grid = new Grid(width, height);
    }

    /**
     * \brief Changes the dimensions of the grid and clears all cells.
     * \param width The new width of the grid.
     * \param height The new height of the grid.
    */
    public void ChangeGrid(int width, int height)
    {
        grid = new Grid(width, height);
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
    }

    /**
     * \brief Inserts an object into the grid at the specified coordinates.
     * \param x The X coordinate of the cell where the object will be placed.
     * \param y The Y coordinate of the cell where the object will be placed.
     * \param objectID The ID of the object to be placed in the cell.
    */
    public void InsertUnit(int x, int y, int objectID)
    {
        if (grid.InBounds(x, y) && grid.GetCell(x, y).cellType == CellType.Traversable){
            grid.GetCell(x, y).objectID = objectID;
        }
    }

    /**
     * \brief Moves an object to a new position in the grid.
     * \param objectID The ID of the object to be moved.
     * \param newX The new X coordinate of the cell where the object will be placed.
     * \param newY The new Y coordinate of the cell where the object will be placed.
    */
    public void MoveUnitByID(int objectID, int newX, int newY)
    {
        if (grid.InBounds(newX, newY) && isCellAvailable(newX, newY))
        {
            RemoveUnitByID(objectID);
            grid.GetCell(newX, newY).objectID = objectID;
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
        for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            {
                Cell cell = grid.GetCell(x, y);
                if(cell.cellType == CellType.Traversable){
                    if (cell.objectID == objectID)
                        cell.objectID = -1;
                }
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
}