using System.Collections.Generic;

namespace Game_Battleship
{
    public class Ship
    {
        public string name;
        public int size;
        public int hits;
        public List<int[]> positions;

        private readonly MainWindow mainContext;

        public Ship(MainWindow main, string shipName, int shipSize)
        {
            name = shipName;
            size = shipSize;
            hits = 0;
            positions = new List<int[]>();
            mainContext = main;
        }

        public void TakeHit(int[] position, Player player)
        {
            Cell[,] board = player.enemy.board.playBoard;
            Cell cell = board[position[0], position[1]];
            if (cell.isHit)
            {
                return;
            }

            cell.isHit = true;
            hits++;
            if (IsSunk(board))
            {
                mainContext.DisplaySunkMessage(player, name);
            }
        }

        public bool IsSunk(Cell[,] playerBoard)
        {
            // An unplaced ship cannot be sunk.
            return positions != null && positions.Count > 0 && GetRemainingHealth(playerBoard) == 0;
        }

        public int GetRemainingHealth(Cell[,] PlayerBoard)
        {
            int remainingHealth = 0;
            foreach (int[] position in positions)
            {
                if (!PlayerBoard[position[0], position[1]].isHit)
                {
                    remainingHealth++;
                }
            }

            return remainingHealth;
        }

        public bool PlaceShip(Cell[,] Playerboard, (int, int) focus, bool axis,
            bool hardCPU, out List<int[]> positions)
        {
            positions = this.positions;
            var (startRow, startCol) = focus;
            int rowStep = axis ? 1 : 0;
            int colStep = axis ? 0 : 1;
            int lastRow = startRow + (size - 1) * rowStep;
            int lastCol = startCol + (size - 1) * colStep;
            if (startRow < 0 || startCol < 0 ||
                lastRow >= Playerboard.GetLength(0) || lastCol >= Playerboard.GetLength(1))
            {
                return false;
            }

            for (int offset = 0; offset < size; offset++)
            {
                int row = startRow + offset * rowStep;
                int col = startCol + offset * colStep;
                if (Playerboard[row, col].ContainsShip() || (hardCPU && !NoNeighbors(Playerboard, row, col)))
                {
                    return false;
                }
            }

            for (int offset = 0; offset < size; offset++)
            {
                int row = startRow + offset * rowStep;
                int col = startCol + offset * colStep;
                positions.Add(new int[] { row, col });
                Playerboard[row, col].ship = this;
            }

            return true;
        }

        public bool NoNeighbors(Cell[,] Playerboard, int row, int col)
        {
            return (row == 0 || !Playerboard[row - 1, col].ContainsShip()) &&
                (row == Playerboard.GetLength(0) - 1 || !Playerboard[row + 1, col].ContainsShip()) &&
                (col == 0 || !Playerboard[row, col - 1].ContainsShip()) &&
                (col == Playerboard.GetLength(1) - 1 || !Playerboard[row, col + 1].ContainsShip());
        }
    }
}
