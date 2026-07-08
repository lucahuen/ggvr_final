using System;
using System.Collections.Generic;
using UnityEngine;

public interface IGridManager
{
    int Width { get; }
    int Height { get; }
    Vector3 Origin { get; }
    float CellSize { get; }

    event Action OnGridChanged;
    event Action OnGridCleared;
    event Action<Vector2Int> OnCellBlocked;
    event Action<Vector2Int> OnCellUnblocked;

    event Action<int, Vector2Int> OnUnitInserted;
    event Action<int, Vector2Int> OnUnitMoved;
    event Action<int> OnUnitRemoved;

    event Action<int, Vector2Int> OnObstacleInserted;
    event Action<int, Vector2Int> OnObstacleMoved;
    event Action<int> OnObstacleRemoved;

    event Action<Vector2Int> OnSpawnPointSet;

    void ChangeGrid(int width, int height, Vector3 origin, float cellSize = 1f);
    void ClearGrid();
    void BlockCell(int x, int y);
    void UnblockCell(int x, int y);
    void SetSpawnPoint(int x, int y);

    void InsertObstacle(int x, int y, int objectID);
    void MoveObstacleByID(int objectID, int newX, int newY);
    void RemoveObstacleByID(int objectID);

    void InsertUnit(int x, int y, int objectID);
    void MoveUnitByID(int objectID, int newX, int newY);
    void RemoveUnitByID(int objectID);

    bool isCellAvailable(int x, int y);
    bool isCellObstructed(int x, int y);
    CellType GetCellType(int x, int y);

    int UnitOnCell(int x, int y);
    Vector2Int GetUnitPosition(int objectID);
    Vector2Int GetObstaclePosition(int objectID);

    List<Vector2Int> GetAllSpawnPoints();
    Vector2Int? GetRandomOpenSpawnPoint();

    Vector3 GetWorldPositionByCell(int x, int y);
    Vector3 GetWorldPositionByUnitID(int objectID);
    Vector3 GetWorldPositionByObstacleID(int objectID);
}