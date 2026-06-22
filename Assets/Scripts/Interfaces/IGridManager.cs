public interface IGridManager
{
    void CreateGrid();
    void ClearGrid();
    
    void InsertObject(int x, int y, int objectID);
    void MoveObjectByID(int objectID, int newX, int newY);
    int ObjectOnCell(int x, int y);
    void RemoveObjectByID(int objectID);
}