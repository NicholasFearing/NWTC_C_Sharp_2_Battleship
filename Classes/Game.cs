using System;
using System.Collections.Generic;
using System.Linq;
using System.Printing;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Game_Battleship
{
    public class Game
    {
        // Stores Player 1.
        public Player p1;

        // Stores Player 2.
        public Player p2;

        // Counts the number of turns played.
        public int num_turns;

        // Stores the player whose turn it is.
        public Player currentplayer;

        // Indicates whether the game has ended.
        public bool gameIsOver;

        // Stores the winner, or null if nobody has won.
        public Player? winner;

        //stores the loser, or null if game ongoing
        public Player? loser;

        // Constructor: Initializes a new game.
        public Game(MainWindow main, string player1Name, string player2Name,
            string player1Difficulty, string player2Difficulty)
        {
            // Create player 1
            p1 = player1Difficulty == null
                ? new Player(main, player1Name)
                : new ComputerPlayer(main, player1Difficulty);

            // Create player 2
            p2 = player2Difficulty == null
                ? new Player(main, player2Name)
                : new ComputerPlayer(main, player2Difficulty);

            // Set each player's opponent
            p1.enemy = p2;
            p2.enemy = p1;

            // No turns have been played.
            num_turns = 0;

            // Player 1 starts first.
            currentplayer = p1;

            // The game has not ended.
            gameIsOver = false;

            // Nobody has won yet.
            winner = null;
        }

        //Starts or restarts the game.
        public void StartGame()
        {
            // Resets the turn counter.
            num_turns = 0;

            // Player 1 starts.
            currentplayer = p1;

            // Marks the game as active.
            gameIsOver = false;

            // Clears the previous winner.
            winner = null;

            // Resets both players' scores.
            p1.score = 0;
            p2.score = 0;

            // Resets both players' shot counters.
            p1.shotsFired = 0;
            p2.shotsFired = 0;

            /* This section will be fleshed out next week; it will check if
                it needs to set ship positions still or if it's attacking, 
                then run the appropriate logic. */
            if (currentplayer.GetType() == typeof(ComputerPlayer))
            { }
        }

        // Switches between Player 1 and Player 2.
        public void SwitchTurn()
        {
            // Do not switch turns after the game ends.
            if (gameIsOver)
            {
                return;
            }

            // Switch curent player
            currentplayer = currentplayer.enemy;

            // Increases the turn counter.
            num_turns++;
        }

        // Records the winner and ends the game.
        public void CheckWinner()
        {
            // Prevents recording the same game result more than once.
            if (gameIsOver)
            {
                return;
            }

            // Checks whether Player 1 has lost.
            if (p1.board.allshipssunk(p1.board.playBoard))
            {
                // Player 2 wins.
                winner = p2;
                loser = p1;

                // Ends the game.
                gameIsOver = true;
            }
            // Checks whether Player 2 has lost.
            else if (p2.board.allshipssunk(p2.board.playBoard))
            {
                // Player 1 wins.
                winner = p1;
                loser = p2;
            }
            else
            {
                // Neither player has lost, so the game continues.
                return;
            }

            // Ends the game.
            gameIsOver = true;

            // Retrieves the winner's scoreboard record.
            ScoreboardData winnerScore = ScoreboardData.GetPlayer(winner.name);

            // Retrieves the loser's scoreboard record.
            ScoreboardData loserScore = ScoreboardData.GetPlayer(loser.name);

            // Records the winner's win and best game.
            winnerScore.RecordWin(winner.shotsFired);

            // Records the loser's loss.
            loserScore.RecordLoss();

            // Saves the updated player statistics to scores.txt.
            ScoreboardData.SaveScore();
        }
    }
}