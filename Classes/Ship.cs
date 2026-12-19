using System.Collections.Generic;

namespace Game_Battleship
{
    public class Ship
    {
        // Fields
        public string name;
        public int size;
        public int hits;
        public List<int[]> positions;

        private readonly MainWindow mainContext;

        // Methods

        // Constructor
        public Ship(MainWindow main, string shipName, int shipSize)
        {
            name = shipName;
            size = shipSize;
            hits = 0;
            positions = new List<int[]>();
            mainContext = main;
        }

        /// <summary>
        /// Delivers hit to attacked cell.
        /// </summary>
        /// <param name="position"> Coordinates of cell attacked. </param>
        /// <param name="player"> Player whose board was attacked. </param>
        public void TakeHit(int[] position, Player player)
        {
            // Set up variables
            Cell[,] board = player.enemy.board.playBoard;
            Cell cell = board[position[0], position[1]];

            if (cell.isHit)
            {
                // Cell has already been hit;
                // do not run remaining logic on it a second time
                return;
            }

            // Cell has not been hit before; flip bool isHit and increment .hits
            cell.isHit = true;
            hits++;

            // If this attack sunk the ship, tell the player through the main window
            if (IsSunk(board))
            {
                mainContext.DisplaySunkMessage(player, name);
            }
        }

        /// <summary>
        /// Checks if a ship is sunk.
        /// </summary>
        /// <param name="playerBoard"> The board the ship resides on. </param>
        /// <returns> True is ship is sunk, false otherwise. </returns>
        public bool IsSunk(Cell[,] playerBoard)
        {
            // An unplaced ship cannot be sunk.
            return positions != null && positions.Count > 0 && GetRemainingHealth(playerBoard) == 0;
        }

        /// <summary>
        /// Calculates remaining cells of ship which have not been hit.
        /// </summary>
        /// <param name="PlayerBoard"> Board on which the ship resides. </param>
        /// <returns> Int of number of cells left unhit. </returns>
        public int GetRemainingHealth(Cell[,] PlayerBoard)
        {
            int remainingHealth = 0;

            // remainingHealth = number of cells Ship sits on which have not been hit
            foreach (int[] position in positions)
            {
                if (!PlayerBoard[position[0], position[1]].isHit)
                {
                    remainingHealth++;
                }
            }

            return remainingHealth;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="Playerboard"></param>
        /// <param name="focus"></param>
        /// <param name="axis"></param>
        /// <param name="hardCPU"></param>
        /// <param name="positions"></param>
        /// <returns></returns>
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

        /// <summary>
        /// Checks whether a placed ship would be directly adjacent to a preexisting ship.
        /// </summary>
        /// <param name="Playerboard"> Board on which the ships reside. </param>
        /// <param name="row"> Row of the placed ship. </param>
        /// <param name="col"> Column of the placed ship. </param>
        /// <returns> True if adjacent to another ship, false otherwise. </returns>
        public bool NoNeighbors(Cell[,] Playerboard, int row, int col)
        {
            return (row == 0 || !Playerboard[row - 1, col].ContainsShip()) &&
                (row == Playerboard.GetLength(0) - 1 || !Playerboard[row + 1, col].ContainsShip()) &&
                (col == 0 || !Playerboard[row, col - 1].ContainsShip()) &&
                (col == Playerboard.GetLength(1) - 1 || !Playerboard[row, col + 1].ContainsShip());
        }
    }
}
