using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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

        private Random rng = new Random();

        // Stores the CPU's potential attack coordinates. abdirahman 
private List<(int row, int col)> HuntList = new List<(int row, int col)>();

        //methods
        public ComputerPlayer(MainWindow main, string difficulty)
            : base(main, "Computer")
        {
            //constructor
            this.difficulty = difficulty;
            this.isCPU = true;
        }

        //methods

        /*TODO public (int row, int col) ChooseAttack()
        { }*/

        /* public void ChoosePosition()
         {
             if (board.fleet.Count > 0)
             {
                 foreach (Ship ship in this.board.fleet.ToList())
                     board.RandomEnemyShip(ship);
             }
         } */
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
    huntList.Sort((positionA, positionB) =>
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
            int shipsToPlace = 4;

            while (shipsToPlace >= 0)
            {
                (int row, int col) startPosition = (rng.Next(0, 10), rng.Next(0, 10));

                if (this.board.fleet[shipsToPlace].PlaceShip(
                    this.board.playBoard, startPosition, out List<int[]> positions))
                {
                    shipsToPlace--;
                }
            }
        }

    }

}
