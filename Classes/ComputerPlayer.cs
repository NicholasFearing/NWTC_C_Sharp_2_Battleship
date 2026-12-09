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


        // Stores first position in ship currently being targeted, or (-1, -1)
        private (int, int) firstHitOnShip;

        //methods
        public ComputerPlayer(MainWindow main, string difficulty)
            : base(main, "Computer")
        {
            //constructor
            this.difficulty = difficulty;
            this.firstHitOnShip = (-1, -1);

            CreateHuntList();
            SortHuntList();
        }

        //methods

        public void ChooseAttack()
        {
            //holds position returned from chosen attack method
            (int, int) shootHere;

            //holds number of ships before attack
            int enemyShips = enemy.board.fleet.Count;

            //determines which attack method to call
            if (difficulty == "Easy")
            { shootHere = RandomAttack(); }
            else
            {
                if (firstHitOnShip != (-1, -1)) //a ship has been hit but not sunk; target around it
                { shootHere = TargetedAttack(); }

                else    //no hits or targeted ship was sunk
                { shootHere = StrategicAttack(); }
            }

            //fire off the attack
            bool hit = Attack(shootHere.Item1, shootHere.Item2);

            //remove shot cell from HuntList and TargetList
            HuntList.Remove(shootHere);
            targetList.Remove(shootHere);

            bool shipSunk = (enemyShips > enemy.board.fleet.Count);

            //this only runs if attack hit and enemy is Hard mode
            if (hit && difficulty == "Hard")
            {
                Target(shootHere, shipSunk);
            }
        }

        //fills targetlist after hit; after second hit determines x/y
        public void Target((int, int) position, bool shipSunk)
        {
            if (shipSunk)
            {
                firstHitOnShip = (-1, -1);
                targetList = new List<(int, int)>();

                //don't refill targetList based on sunken ship;
                //exit method early instead.
                return;
            }


            //add to target list based on new hit
            if (IsValidTarget(position.Item1++, position.Item2))
            {
                //remove before adding to prevent duplicate entries
                targetList.Remove((position.Item1++, position.Item2));
                targetList.Add((position.Item1++, position.Item2));
            }

            if (IsValidTarget(position.Item1--, position.Item2))
            {
                //remove before adding to prevent duplicate entries
                targetList.Remove((position.Item1--, position.Item2));
                targetList.Add((position.Item1--, position.Item2));
            }

            if (IsValidTarget(position.Item1, position.Item2++))
            {
                //remove before adding to prevent duplicate entries
                targetList.Remove((position.Item1, position.Item2++));
                targetList.Add((position.Item1, position.Item2++));
            }

            if (IsValidTarget(position.Item1, position.Item2--))
            {
                //remove before adding to prevent duplicate entries
                targetList.Remove((position.Item1, position.Item2--));
                targetList.Add((position.Item1, position.Item2--));
            }


            if (firstHitOnShip == (-1, -1)) //new ship discovered
            {
                firstHitOnShip = position;
            }
            else    //another hit on current ship
            {
                List<(int, int)> wrongPositions = new List<(int, int)>();

                if (position.Item1 == firstHitOnShip.Item1)
                {
                    //logic to set targetList to only cells in same row
                    foreach ((int, int) cell in targetList)
                    {
                        if (cell.Item1 != firstHitOnShip.Item1)
                        { wrongPositions.Add(cell); }
                    }

                    foreach ((int, int) cell in wrongPositions)
                    { targetList.Remove(cell); }
                }
                else
                {
                    //logic to set targetList to only cells in same column
                    foreach ((int, int) cell in targetList)
                    {
                        if (cell.Item2 != firstHitOnShip.Item2)
                        { wrongPositions.Add(cell); }
                    }

                    foreach ((int, int) cell in wrongPositions)
                    { targetList.Remove(cell); }
                }
            }
        }

        public (int row, int col) TargetedAttack()
        {
            int attackRow = targetList[0].Item1;
            int attackCol = targetList[0].Item2;
            return (attackRow, attackCol);
        }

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

        private bool IsValidTarget(int row, int col)
        {
            bool validity = false;

            //preliminary validity check
            if (row > 9 || row < 0 || col > 9 || col < 0)
            {
                //returns false, as cell is off of the board
                return validity;
            }

            if (this.enemy.board.playBoard[row, col].isHit)
            {
                //cell is already hit
                //do nothing; validity defaults to false;
            }
            else
            { validity = true; }

            return validity;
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
        public void ChoosePosition()
        {
            //TODO made minor updates to make this work again, but it needs to be tested
            //and a vertical/horizontal random choice needs to be added either here
            //or inside of PlaceShip()
            int shipsToPlace = board.fleet.Count - 1;

            while (shipsToPlace >= 0)
            {
                (int row, int col) startPosition = 
                    (rng.Next(0, 10), rng.Next(0, 10));

                // Randomly choose vertical or horizontal
                bool axis = (rng.Next(0, 2) == 0);

                if (this.board.fleet[shipsToPlace].PlaceShip(
                    this.board.playBoard, startPosition, axis, out List<int[]> positions))
                {
                    shipsToPlace--;
                }
            }
        }

    }

}
