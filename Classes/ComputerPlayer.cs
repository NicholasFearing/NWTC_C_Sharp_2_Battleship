using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Xml.Schema;

namespace Game_Battleship
{
    /// <summary>
    /// Represents CPU players; inherits from player class
    /// </summary>

    //AI needs to be fully functional by week 6 of class
    //  & needs to be able to make random shots by week 4

    public class ComputerPlayer : Player
    {
        //fields
        public string difficulty;

        // Represents odds of Hard CPU aiming at edge of board.
        private readonly double chanceOfEdgeShot = .15;

        private Random rng = new Random();

        // Stores the CPU's potential attack coordinates. abdirahman 
        private List<(int row, int col)> HuntList = new List<(int row, int col)>();

        // Stores the list of targetted positions adjacent to recent hit 
        private List<(int row, int col)> targetList = new List<(int row, int col)>();
        private readonly HashSet<(int row, int col)> firedAt = new HashSet<(int row, int col)>();


        // Stores first position in ship currently being targeted, or (-1, -1)
        private (int, int) firstHitOnShip;

        //methods
        public ComputerPlayer(MainWindow main, string name, string difficulty)
            : base(main, name)
        {
            //constructor
            this.difficulty = difficulty;
            this.firstHitOnShip = (-1, -1);

            CreateHuntList();
            SortHuntList();
        }

        //methods

        /*
         * Easy CPU selects random attack positions.
         *
         * Hard CPU prioritizes previously discovered ships.
         * If the target list becomes empty before a ship is sunk,
         * the CPU attempts to rebuild its target list.
         *
         * If no valid targeted positions remain, the CPU uses
         * its strategic hunt list or falls back to random attacks.
         */
        public (int row, int col) ChooseAttack()
        {
            (int row, int col) shootHere;

            // Remove invalid hunt positions.
            for (int i = HuntList.Count - 1; i >= 0; i--)
            {
                if (!IsValidTarget(HuntList[i].row, HuntList[i].col))
                {
                    HuntList.RemoveAt(i);
                }
            }

            // Remove invalid targeted positions.
            for (int i = targetList.Count - 1; i >= 0; i--)
            {
                if (!IsValidTarget(targetList[i].row, targetList[i].col))
                {
                    targetList.RemoveAt(i);
                }
            }

            if (difficulty == "Easy")
            {
                shootHere = RandomAttack();
            }
            else
            {
                // Rebuild targeting if the CPU loses its current target.
                if (firstHitOnShip != (-1, -1) &&
                    targetList.Count == 0)
                {
                    (int row, int col) previousHit = firstHitOnShip;

                    firstHitOnShip = (-1, -1);

                    Target(previousHit, false);
                }

                // Select the next attack.
                if (targetList.Count > 0)
                {
                    shootHere = TargetedAttack();
                }
                else
                {
                    firstHitOnShip = (-1, -1);

                    if (HuntList.Count > 0)
                    {
                        shootHere = StrategicAttack();
                    }
                    else
                    {
                        shootHere = RandomAttack();
                    }
                }
            }

            // Fire off the attack.
            Cell[,] targetBoard = enemy.board.playBoard;

            firedAt.Add(shootHere);

            Attack(shootHere.row, shootHere.col);

            // Remove the attacked cell from both lists.
            HuntList.Remove(shootHere);
            targetList.Remove(shootHere);

            Ship hitShip = targetBoard[shootHere.row, shootHere.col].ship;

            if (difficulty == "Hard" &&
                hitShip != null &&
                !mainContext.game.gameIsOver)
            {
                Target(shootHere, hitShip.IsSunk(targetBoard));
            }

            return shootHere;
        }

        /*
         * The hard CPU targets neighboring cells after hitting a ship.
         * After multiple hits, it attempts to determine whether the
         * ship is positioned horizontally or vertically.
         *
         * When a ship sinks, MopUp searches for another previously
         * hit ship that has not been sunk. This prevents the CPU
         * from forgetting about another damaged ship.
         */
        public void Target((int row, int col) position, bool shipSunk)
        {
            if (shipSunk)
            {
                firstHitOnShip = (-1, -1);
                targetList.Clear();

                // Check for another previously hit, unsunk ship.
                (int row, int col) unsunkHitCell;

                if (MopUp(enemy.board.playBoard, out unsunkHitCell))
                {
                    Target(unsunkHitCell, false);
                }

                return;
            }

            int row = position.row;
            int col = position.col;

            AddTarget(row - 1, col);
            AddTarget(row + 1, col);
            AddTarget(row, col - 1);
            AddTarget(row, col + 1);

            // First hit on a newly discovered ship.
            if (firstHitOnShip == (-1, -1))
            {
                firstHitOnShip = position;
            }
            else if (position != firstHitOnShip)
            {
                // Horizontal targeting.
                if (row == firstHitOnShip.Item1)
                {
                    for (int i = targetList.Count - 1; i >= 0; i--)
                    {
                        if (targetList[i].row != firstHitOnShip.Item1)
                        {
                            targetList.RemoveAt(i);
                        }
                    }
                }

                // Vertical targeting.
                else if (col == firstHitOnShip.Item2)
                {
                    for (int i = targetList.Count - 1; i >= 0; i--)
                    {
                        if (targetList[i].col != firstHitOnShip.Item2)
                        {
                            targetList.RemoveAt(i);
                        }
                    }
                }
            }
        }

        // Checks whether a cell is a valid target before it's added to targetList
        private void AddTarget(int row, int col)
        {
            if (IsValidTarget(row, col) && !targetList.Contains((row, col)))
            {
                targetList.Add((row, col));
            }
        }

        // Attacks first element of targetList
        public (int row, int col) TargetedAttack()
        {
            int attackRow = targetList[0].Item1;
            int attackCol = targetList[0].Item2;
            return (attackRow, attackCol);
        }

        // Uses huntList to methodically search the grid for enemy ships,
        // with slight chance of firing at each of board to prevent
        // the edges being safe until the end of the game.
        public (int row, int col) StrategicAttack()
        {
            //default to first tuple in HuntList
            int row = HuntList[0].Item1;
            int col = HuntList[0].Item2;

            // 15% chance of choosing further spot from center of board,
            // to prevent enemy from feeling safe in placing ships at edge of board.
            if (rng.NextDouble() < chanceOfEdgeShot)
            {
                row = HuntList[HuntList.Count - 1].Item1;
                col = HuntList[HuntList.Count - 1].Item2;
            }

            return (row, col);
        }

        // Finds a random cell to attack, and attacks if it's a valid target
        public (int row, int col) RandomAttack()
        {
            bool foundTarget = false;

            // -1 could be any value, as this initial value should never be passed to return
            int row = -1;
            int col = -1;

            while (foundTarget == false)
            {
                row = rng.Next(0, 10);
                col = rng.Next(0, 10);

                if (IsValidTarget(row, col))
                {
                    //this is a valid target
                    foundTarget = true;
                }
                //else continue loop to find valid target
            }

            return (row, col);
        }

        // Checks whether a cell is a valid target by ensuring it's on the grid,
        // and has not already been attacked.
        private bool IsValidTarget(int row, int col)
        {
            Cell[,] targetBoard = enemy.board.playBoard;
            return row >= 0 && row < targetBoard.GetLength(0) &&
                col >= 0 && col < targetBoard.GetLength(1) &&
                !firedAt.Contains((row, col)) && !targetBoard[row, col].isHit;
        }

        /// <summary>
        /// Creates a checkerboard pattern of attack positions.Abdirahman
        /// </summary>
        public void CreateHuntList()
        {
            // Removes any previously stored coordinates.
            HuntList.Clear();

            // Iterates through each row of the board.
            for (int row = 0; row < 10; row++)
            {
                // Iterates through each column of the board.
                for (int col = 0; col < 10; col++)
                {
                    // Selects alternating cells.
                    if ((row + col) % 2 == 0)
                    {
                        // Adds the position to the hunt list.
                        HuntList.Add((row, col));
                    }
                }
            }
        }
        /// <summary>
        /// Sorts the hunt list so positions closest to the
        /// center of the board appear first. abdirahman
        /// </summary>
        public void SortHuntList()
        {
            // Defines the center row of the 10x10 board.
            double centerRow = 4.5;

            // Defines the center column of the 10x10 board.
            double centerCol = 4.5;

            // Sorts the hunt list by comparing two positions.
            HuntList.Sort((positionA, positionB) =>
            {
                // Calculates the squared distance of position A
                // from the center of the board.
                double distanceA =
                    Math.Pow(positionA.Item1 - centerRow, 2) +
                    Math.Pow(positionA.Item2 - centerCol, 2);

                // Calculates the squared distance of position B
                // from the center of the board.
                double distanceB =
                    Math.Pow(positionB.Item1 - centerRow, 2) +
                    Math.Pow(positionB.Item2 - centerCol, 2);

                // Compares both distances and places the closer
                // position before the farther position.
                return distanceA.CompareTo(distanceB);
            });
        }

        // Method for CPU to place ships
        public void ChoosePosition()
        {
            int shipsToPlace = board.fleet.Count - 1;

            while (shipsToPlace >= 0)
            {
                (int row, int col) startPosition =
                    (rng.Next(0, 10), rng.Next(0, 10));

                // Randomly choose vertical or horizontal
                bool axis = (rng.Next(0, 2) == 0);

                if (this.board.fleet[shipsToPlace].PlaceShip(this.board.playBoard,
                    startPosition, axis, difficulty == "Hard", out List<int[]> positions))
                {
                    shipsToPlace--;
                }
            }
        }

        /// <summary>
        /// Searches the enemy board for a previously hit ship
        /// that has not been sunk.
        /// </summary>
        public bool MopUp(Cell[,] enemyBoard, out (int row, int col) position)
        {
            for (int row = 0; row < enemyBoard.GetLength(0); row++)
            {
                for (int col = 0; col < enemyBoard.GetLength(1); col++)
                {
                    Cell cell = enemyBoard[row, col];

                    if (cell.ContainsShip() && cell.isHit)
                    {
                        if (!cell.ship.IsSunk(enemyBoard))
                        {
                            position = (row, col);
                            return true;
                        }
                    }
                }
            }

            position = (-1, -1);
            return false;
        }

    }
}