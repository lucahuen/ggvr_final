public class Grid
{
    public int Width { get; }
    public int Height { get; }

    private Cell[,] cells;

    public Grid(int width, int height)
    {
        Width = width;
        Height = height;

        cells = new Cell[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                cells[x, y] = new Cell { cellType = CellType.Traversable };
    }

    public Cell GetCell(int x, int y) => cells[x, y];

    public bool InBounds(int x, int y) =>
        x >= 0 && x < Width && y >= 0 && y < Height;
}