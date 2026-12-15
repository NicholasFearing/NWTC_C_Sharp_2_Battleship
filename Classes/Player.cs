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
        //fields
        public string name;

        public int score;

        public int shotsFired;

        public GameBoard board;

        //this will soon be deleted in the clean-up
        public MainWindow mainContext;

        //reference to opposing player instance
        public Player enemy;

        ///constructor
        public Player(MainWindow main, String PlayerName)
        {
            name = PlayerName;

            score = 0;
            shotsFired = 0;
            board = new GameBoard(main);
            mainContext = main;
        }

        //methods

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

            //if the chosen cell has a ship on it, it is hit
            if (enemy.board.playBoard[row, col].ContainsShip())
            {
                enemy.board.playBoard[row, col].ship.TakeHit(position, this);
                attackHit = true;

                if (enemy.board.playBoard[row, col].ContainsShip())
                {
                    enemy.board.playBoard[row, col].ship.TakeHit(position, this);
                    attackHit = true;
                    if (enemy.board.playBoard[row, col].ship.IsSunk(enemy.board.playBoard))
                    {
                        enemy.board.fleet.Remove(enemy.board.playBoard[row, col].ship);
                    }
                }
            }
            else
            {
                //cell does not contain ship
            }

            mainContext.game.CheckWinner();

            if (mainContext.game.gameIsOver)
            {
                mainContext.DisplayWinner();
                return true;
            }

            return attackHit;
        }

        /// <summary>
        /// Adds to the score field; left blank until we decide the details of the score system 
        /// </summary>
       /* public void AddScore(int)
        { } */

        /// runs when a player runs out of ships
        /// not fully written yet
        public bool hasLost()
        {
            bool hasLost = true;
            ///display win/lose message, 
            ///record player on leaderboard, 
            ///reset to main screen
            return hasLost;
        }
    }
}
