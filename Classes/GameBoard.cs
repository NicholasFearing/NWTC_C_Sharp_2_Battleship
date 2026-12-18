using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Game_Battleship
{
    public class GameBoard
    {
        // Stores the ships placed in the game.
        public List<Ship> fleet;

        // Stores the number of rows.
        public int rows = 10;

        // Stores the number of columns.
        public int columns = 10;

        // Stores the player's board.
        public Cell[,] playBoard;

        // Constructor: Creates both game boards.
        public GameBoard(MainWindow main)
        {
            // Creates a 10 x 10 array for the Player.
            playBoard = new Cell[rows, columns];

            // Creates list to contain ships
            fleet = new List<Ship>()
            {
                new Ship(main, "Carrier", 5),
                new Ship(main, "Battleship", 4),
                new Ship(main, "Destroyer", 3),
                new Ship(main, "Submarine", 3),
                new Ship(main, "Patrol Boat", 2)
            };

            // Calls the method that initializes the board.
            initializeboard();
        }

        //Initializes all cells on both boards.
        public void initializeboard()
        {
            // Goes through every row.
            for (int row = 0; row < rows; row++)
            {
                // Goes through every column.
                for (int column = 0; column < columns; column++)
                {
                    // Creates an empty cell for the Player.
                    playBoard[row, column] = new Cell();
                }
            }
        }
    }
}
