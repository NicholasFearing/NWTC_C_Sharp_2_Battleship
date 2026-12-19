using System;
using System.Collections.Generic;
using System.ComponentModel.Design.Serialization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace Game_Battleship
{
    /// <summary>
    /// Represents the player; their information and actions
    /// </summary>
    public class Player
    {
        // Fields
        public string name;

        public int score;

        public int shotsFired;

        public GameBoard board;

        public MainWindow mainContext;

        // Reference to opposing player instance
        public Player enemy;

        /// Constructor
        public Player(MainWindow main, String PlayerName)
        {
            name = PlayerName;

            score = 0;
            shotsFired = 0;
            board = new GameBoard(main);
            mainContext = main;
        }

        // Methods

        /// <summary>
        /// Method for executing an attack
        /// </summary>
        public bool Attack(int row, int col)
        {
            bool attackHit = false;
            int[] position = new int[2];
            position[0] = row;
            position[1] = col;

            // Increases the player's total shots fired.
            shotsFired++;

            // If the chosen cell has a ship on it, it is hit
            if (enemy.board.playBoard[row, col].ContainsShip())
            {
                enemy.board.playBoard[row, col].ship.TakeHit(position, this);
                attackHit = true;

                // If the ship is sunk, remove it from the enemy fleet
                if (enemy.board.playBoard[row, col].ship.IsSunk(enemy.board.playBoard))
                {
                    enemy.board.fleet.Remove(enemy.board.playBoard[row, col].ship);
                }
            }
            else
            {
                // Cell does not contain ship
            }

            return attackHit;
        }
    }
}
