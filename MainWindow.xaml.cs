
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Game_Battleship
{
    public partial class MainWindow : Window
    {
        // Fields

        // Tracks which players boards are being shown
        private int displayedPlayer = 1;
        private int nextDisplayedPlayer = 1;

        // Tracks whether the player has fired this turn
        private bool shotFiredThisTurn = false;

        // Timers for when to switch computer turns and close ship placement
        private readonly DispatcherTimer computerTurnTimer = new DispatcherTimer();
        private readonly DispatcherTimer placementTimer = new DispatcherTimer();

        // Debug fastCPUMode flag
        private bool FastTestMode => FastTestModeCheckBox.IsChecked == true;

        // Delay for CPU in fastCPUMode
        private TimeSpan PlacementDelay => TimeSpan.FromSeconds(FastTestMode ? 1 : 4);

        // Tracks whether the battle has begun
        private bool battleStarted;

        // Player names
        private string player1Name;
        private string player2Name;

        // Player difficulties
        private readonly string player1Difficulty;
        private readonly string player2Difficulty;

        // The instance of the game
        public Game game;

        //Methods

        // Constructor
        public MainWindow(string name1, string name2, string difficulty1, string difficulty2)
        {
            InitializeComponent();
#if DEBUG
            PreviewKeyDown += ToggleFastTestMode;
            FastTestModeCheckBox.Checked += UpdatePlacementDelay;
            FastTestModeCheckBox.Unchecked += UpdatePlacementDelay;
#endif
            computerTurnTimer.Tick += ComputerTurnTimer_Tick;
            placementTimer.Tick += PlacementTimer_Tick;
            Closed += (_, _) =>
            {
                computerTurnTimer.Stop();
                placementTimer.Stop();
            };

            player1Name = name1;
            player2Name = name2;
            player1Difficulty = difficulty1;
            player2Difficulty = difficulty2;
            
            Player1TargetTitle.Text = $"{GetPlayerName(1)} - Target Grid";
            Player1FleetTitle.Text = $"{GetPlayerName(1)} - Fleet Grid";
            Player2TargetTitle.Text = $"{GetPlayerName(2)} - Target Grid";
            Player2FleetTitle.Text = $"{GetPlayerName(2)} - Fleet Grid";
            
            CreateLabels();

            // Create all four boards
            CreateBoard(Player1TopGrid);
            CreateBoard(Player1BottomGrid);
            CreateBoard(Player2TopGrid);
            CreateBoard(Player2BottomGrid);

            ShowPlayerBoards(1);
        }

        // Generate 100 buttons for each board
        private void CreateBoard(UniformGrid board)
        {
            board.Children.Clear();

            for (int row = 0; row < 10; row++)
            {
                for (int col = 0; col < 10; col++)
                {
                    Button button = new Button();

                    button.Background = Brushes.DodgerBlue;
                    button.Margin = new Thickness(1);

                    // Save the row and column
                    button.Tag = (row, col);

                    button.Click += Cell_Click;

                    board.Children.Add(button);
                }
            }
        }

        // Create A-J and 1-10 for a board
        private void CreateBoardLabels(
            UniformGrid columnLabels,
            UniformGrid rowLabels)
        {
            columnLabels.Children.Clear();
            rowLabels.Children.Clear();

            for (int i = 0; i < 10; i++)
            {
                string letter =
                   ((char)('A' + i)).ToString();

                string number = (i + 1).ToString();

                columnLabels.Children.Add(
                    MakeLabel(letter));

                rowLabels.Children.Add(
                    MakeLabel(number));
            }
        }

        // Creates the labels for all four boards
        private void CreateLabels()
        {
            CreateBoardLabels(
                Player1TopColumnLabels,
                Player1TopRowLabels);

            CreateBoardLabels(
                Player1BottomColumnLabels,
                Player1BottomRowLabels);

            CreateBoardLabels(
                Player2TopColumnLabels,
                Player2TopRowLabels);

            CreateBoardLabels(
                Player2BottomColumnLabels,
                Player2BottomRowLabels);
        }

        /// <summary>
        /// Creates label for UI
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        private TextBlock MakeLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.Bold
            };
        }

        // Get one of the four grids
        public UniformGrid GetBoardGrid(
            int playerNumber, bool topBoard)
        {
            if (playerNumber == 1)
            {
                return topBoard
                    ? Player1TopGrid
                    : Player1BottomGrid;
            }

            if (playerNumber == 2)
            {
                return topBoard
                    ? Player2TopGrid
                    : Player2BottomGrid;
            }

            throw new System.ArgumentOutOfRangeException(
                nameof(playerNumber));
        }

        // Change the color of a single square
        public void SetCellColor(
            int playerNumber,
            bool topBoard,
            int row,
            int col,
            Brush color)
        {
            if (row < 0 || row >= 10 ||
                col < 0 || col >= 10)
            {
                return;
            }

            UniformGrid board =
                GetBoardGrid(playerNumber, topBoard);

            int index = row * 10 + col;

            Button button =
                (Button)board.Children[index];

            button.Background = color;
        }

        /// Display whether an attack was a hit or miss
        private void DisplayAttackResult(
            int playerNumber,
            int row,
            int col,
            bool isHit)
        {
            SetCellColor(
                playerNumber, true, row, col, isHit ? Brushes.Red : Brushes.Gray);

            AttackResultText.Foreground = isHit ? Brushes.DarkRed : Brushes.DarkSlateGray;
        }

        // Inform player a ship was sunk
        public void DisplaySunkMessage(Player attacker, string shipName)
        {
            int shooter = attacker == game.p1 ? 1 : 2;
            SunkShipText.Text = $"{GetPlayerName(shooter)} sunk the {shipName}.";
            SunkShipText.Visibility = Visibility.Visible;
        }

        // Announce the winner and end the game
        public void DisplayWinner()
        {
            if (!game.gameIsOver)
            {
                return;
            }

            string winningPlayer = game.winner == game.p1 ? player1Name : player2Name;
            WinnerText.Text = winningPlayer + " wins!";
            GameOverControls.Visibility = Visibility.Visible;
            StatusText.Visibility = Visibility.Collapsed;

            // Show both players' completed boards
            TurnOverlay.Visibility = Visibility.Collapsed;
            BoardsContainer.Visibility = Visibility.Visible;
            TopControls.IsEnabled = true;
            Grid.SetColumnSpan(Player1BoardsPanel, 1);
            Grid.SetColumnSpan(Player2BoardsPanel, 1);
            Grid.SetColumn(Player2BoardsPanel, 1);
            Player1BoardsPanel.Visibility = Visibility.Visible;
            Player2BoardsPanel.Visibility = Visibility.Visible;

            // Keep shot colors visible while blocking board input
            BoardsContainer.IsHitTestVisible = false;
            KeyboardNavigation.SetTabNavigation(BoardsContainer, KeyboardNavigationMode.None);
            EndTurnButton.Visibility = Visibility.Collapsed;
            NewGameButton.Focus();
        }

        // Display only one players boards
        public void ShowPlayerBoards(int playerNumber)
        {
            if (playerNumber != 1 && playerNumber != 2)
                return;

            displayedPlayer = playerNumber;

            Player1BoardsPanel.Visibility =
                playerNumber == 1
                ? Visibility.Visible
                : Visibility.Collapsed;

            Player2BoardsPanel.Visibility =
                playerNumber == 2
                ? Visibility.Visible
                : Visibility.Collapsed;

            StatusText.Text = $"{GetPlayerName(playerNumber)}'s boards.";
        }

        // Return the name of the player whose ID number (1 or 2) is given
        private string GetPlayerName(int playerNumber)
        {
            if (playerNumber == 1)
            {
                return player1Difficulty == null ? player1Name : "Computer 1";
            }

            return player2Difficulty == null ? player2Name : "Computer 2";
        }

        /// <summary>
        /// Method used by all 100 cell buttons on each grid.
        /// </summary>
        private void Cell_Click(
            object sender, RoutedEventArgs e)
        {
            if (game == null || game.gameIsOver || game.currentplayer is ComputerPlayer || 
                placementTimer.IsEnabled || TurnOverlay.Visibility == Visibility.Visible)
            {
                // Do nothing and return if any of the above conditions are true
                return;
            }

            // Set up variables
            Button button = (Button)sender;
            var (row, col) = ((int, int))button.Tag;
            var board = (UniformGrid)button.Parent;

            // Determine whether the click is to attack the enemy board or place a ship
            if (battleStarted && board == GetBoardGrid(displayedPlayer, true) && board.IsHitTestVisible)
            {
                FireHumanShot(button, row, col);
            }
            else if (!battleStarted && board == GetBoardGrid(displayedPlayer, false))
            {
                PlaceHumanShip(row, col);
            }
        }

        /// <summary>
        /// Places the selected ship for a human player at the given coordinates
        /// </summary>
        private void PlaceHumanShip(int row, int col)
        {
            // Find the selected ship and check orientation
            Ship ship = game.currentplayer.board.fleet.Find(candidate => candidate.name == ShipSelector.Text);
            bool vertical = VerticalOption.IsChecked == true;

            if (ship == null || !ship.PlaceShip(game.currentplayer.board.playBoard, (row, col), vertical,
                hardCPU: false, out List<int[]> positions))
            {
                // Return and do nothing if ship is null or could not be placed
                return;
            }

            // Highlight cells holding the placed ship on the player's board
            foreach (int[] cell in positions)
            {
                SetCellColor(displayedPlayer, false, cell[0], cell[1], Brushes.Snow);
            }

            // Remove the placed ship from the selector dropdown
            int placedShipIndex = ShipSelector.SelectedIndex;
            ShipSelector.Items.RemoveAt(placedShipIndex);

            if (ShipSelector.Items.Count > 0)
            {
                // Select the next available ship
                ShipSelector.SelectedIndex = placedShipIndex % ShipSelector.Items.Count;
            }
            else
            {
                // Pause momentarily after all ships are placed
                PauseAfterPlacement($"{GetPlayerName(displayedPlayer)}'s fleet is ready.");
            }
        }

        /// <summary>
        /// Process a human player's shot at the selected target grid cell
        /// </summary>
        private void FireHumanShot(Button target, int row, int col)
        {
            // Prevent firing at an already attacked square
            if (target.Background == Brushes.Red || target.Background == Brushes.Gray)
            {
                ShowHumanTurn("You already fired at this square.");
                return;
            }

            // Prevent firing more than once per turn
            if (shotFiredThisTurn)
            {
                ShowHumanTurn("You have already fired this turn.");
                return;
            }

            shotFiredThisTurn = true;
            SunkShipText.Visibility = Visibility.Hidden;

            // Execute the attack and display the result
            Player attacker = game.currentplayer;
            attacker.Attack(row, col);
            ShowShot(attacker, row, col);

            // Check whether the shot ended the game
            game.CheckWinner();

            if (game.gameIsOver)
            {
                DisplayWinner();
            }
            else
            {
                // Enable EndTurnButton so human player can pass control to the other player
                ShowHumanTurn("Select End Turn.");
                EndTurnButton.IsEnabled = true;
                EndTurnButton.Focus();
            }
        }

        /// <summary>
        /// Update the UI boards and status text to reflect an attack
        /// </summary>
        private void ShowShot(Player attacker, int row, int col)
        {
            int attackerNumber = attacker == game.p1 ? 1 : 2;
            bool isHit = attacker.enemy.board.playBoard[row, col].isHit;
            DisplayAttackResult(attackerNumber, row, col, isHit);

            // Reveal shot on defender's board if it was a hit,
            // or if fired by a CPU
            if (isHit || attacker is ComputerPlayer)
            {
                int defenderNumber = attackerNumber == 1 ? 2 : 1;
                SetCellColor(defenderNumber, false, row, col, isHit ? Brushes.Red : Brushes.Gray);
            }

            string result = isHit ? "hit" : "missed";
            AttackResultText.Text = $"Last shot: {GetPlayerName(attackerNumber)} {result} at {(char)('A' + col)}{row + 1}.";
        }

        /// <summary>
        /// Places ships automatically if the given player is a CPU
        /// </summary>
        private bool TryPlaceComputerFleet(Player player, int playerNumber)
        {
            if (player is not ComputerPlayer computer)
            {
                return false;
            }

            // CPU chooses ship positions and colors the ship cells on its board
            computer.ChoosePosition();
            foreach (Ship ship in computer.board.fleet)
            {
                foreach (int[] cell in ship.positions)
                {
                    SetCellColor(playerNumber, false, cell[0], cell[1], Brushes.Snow);
                }
            }

            return true;
        }


#if DEBUG
        // Toggle visibility of fast test mode checkbox when F5 is pressed
        private void ToggleFastTestMode(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.F5)
            {
                return;
            }

            e.Handled = true;
            if (!e.IsRepeat)
            {
                FastTestModeCheckBox.Visibility = FastTestModeCheckBox.Visibility == Visibility.Visible
                    ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        // Change CPU timer when fast mode flag enabled
        private void UpdatePlacementDelay(object sender, RoutedEventArgs e)
        {
            placementTimer.Interval = PlacementDelay;
        }
#endif

        // Pause momentarily after ships are placed.
        private void PauseAfterPlacement(string message)
        {
            ShipPlacementControls.IsEnabled = false;
            StatusText.Text = message;
            placementTimer.Interval = PlacementDelay;
            placementTimer.Start();
        }

        // Controls handoff between first player's ship placement screen and second player's.
        private void PlacementTimer_Tick(object sender, EventArgs e)
        {
            placementTimer.Stop();
            if (game.currentplayer == game.p1)
            {
                PlaceSecondFleet(showHandoff: true);
            }
            else
            {
                StartBattle();
            }
        }

        // If player 2 is a CPU, fleet is placed automatically;
        // otherwise, ShipSelector is reloaded for player 2.
        private void PlaceSecondFleet(bool showHandoff)
        {
            game.currentplayer = game.p2;
            if (TryPlaceComputerFleet(game.p2, 2))
            {
                if (game.p1 is ComputerPlayer)
                {
                    PauseAfterPlacement("Both fleets are ready.");
                }
                else
                {
                    StartBattle();
                }
                return;
            }

            ShipSelector.Items.Clear();
            foreach (Ship ship in game.p2.board.fleet)
            {
                ShipSelector.Items.Add(ship.name);
            }

            ShipSelector.SelectedIndex = 0;
            ShipPlacementControls.IsEnabled = true;
            if (showHandoff)
            {
                ShowTurnOverlay($"Pass to {GetPlayerName(2)} to place ships.", 2);
            }
            else
            {
                ShowPlacementBoards(2);
            }
        }

        // Display the given player's boards and prompt them to place ships
        private void ShowPlacementBoards(int playerNumber)
        {
            ShowPlayerBoards(playerNumber);
            StatusText.Text = $"{GetPlayerName(playerNumber)}, place your ships.";
        }

        // Transition the UI from ship placement to battle mode
        private void StartBattle()
        {
            battleStarted = true;
            game.StartGame();

            // Show the attack boards
            Player1AttackPanel.Visibility = Visibility.Visible;
            Player2AttackPanel.Visibility = Visibility.Visible;
            AttackResultText.Visibility = Visibility.Visible;
            SunkShipText.Visibility = Visibility.Hidden;

            // Hide ship placement controls
            ShipPlacementControls.Visibility = Visibility.Collapsed;
            Player1BottomGrid.IsHitTestVisible = false;
            Player2BottomGrid.IsHitTestVisible = false;
            KeyboardNavigation.SetTabNavigation(Player1BottomGrid, KeyboardNavigationMode.None);
            KeyboardNavigation.SetTabNavigation(Player2BottomGrid, KeyboardNavigationMode.None);

            BeginBattleTurn(starting: true);
        }

        // Set up each turn in battle mode
        private void BeginBattleTurn(bool starting = false)
        {
            Player player = game.currentplayer;
            int playerNumber = player == game.p1 ? 1 : 2;
            EndTurnButton.Visibility = Visibility.Visible;
            EndTurnButton.IsEnabled = false;
            shotFiredThisTurn = false;
            SetTargetGridInput(false);

            if (player is ComputerPlayer computer)
            {
                StatusText.Text = $"Computer {playerNumber} ({computer.difficulty}) is taking its turn.";
                computerTurnTimer.Interval = TimeSpan.FromMilliseconds(
                    FastTestMode && player.enemy is ComputerPlayer ? 135 : 800);
                computerTurnTimer.Start();
            }
            else if (player.enemy is ComputerPlayer)
            {
                ShowPlayerBoards(playerNumber);
                SetTargetGridInput(true);
                ShowHumanTurn("Click a square on the Target Grid to fire.");
            }
            else
            {
                string message = starting
                    ? $"All ships placed. Pass to {GetPlayerName(playerNumber)} to start."
                    : $"Pass to {GetPlayerName(playerNumber)}.";
                ShowTurnOverlay(message, playerNumber);
            }
        }

        // Update the status text with the current player's name, and prompt them
        private void ShowHumanTurn(string message)
        {
            int playerNumber = game.currentplayer == game.p1 ? 1 : 2;
            StatusText.Text = $"{GetPlayerName(playerNumber)}'s turn. {message}";
        }

        // Controls whether target grid input is enabled
        private void SetTargetGridInput(bool allowInput)
        {
            Player1TopGrid.IsHitTestVisible = allowInput && game.currentplayer == game.p1;
            Player2TopGrid.IsHitTestVisible = allowInput && game.currentplayer == game.p2;
            KeyboardNavigation.SetTabNavigation(Player1TopGrid,
                Player1TopGrid.IsHitTestVisible ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
            KeyboardNavigation.SetTabNavigation(Player2TopGrid,
                Player2TopGrid.IsHitTestVisible ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
        }

        // Execute CPU player's attack after the turn delay ends
        private void ComputerTurnTimer_Tick(object sender, EventArgs e)
        {
            computerTurnTimer.Stop();
            if (game.gameIsOver || game.currentplayer is not ComputerPlayer computer)
            {
                return;
            }

            // Keep the shot visible until the next computer fires.
            if (computer.enemy is ComputerPlayer)
            {
                ShowPlayerBoards(computer == game.p1 ? 1 : 2);
            }

            SunkShipText.Visibility = Visibility.Hidden;
            var (row, col) = computer.ChooseAttack();
            ShowShot(computer, row, col);

            game.CheckWinner();

            if (game.gameIsOver)
            {
                DisplayWinner();
            }

            AdvanceBattleTurn();
        }

        // Check that game is not over before switching turns
        private void AdvanceBattleTurn()
        {
            if (!game.gameIsOver)
            {
                game.SwitchTurn();
                BeginBattleTurn();
            }
        }

        // Show the turn switching screen
        public void ShowTurnOverlay(
            string message, int nextPlayer)
        {
            if (nextPlayer != 1 && nextPlayer != 2)
                return;

            nextDisplayedPlayer = nextPlayer;

            TurnMessage.Text = message;
            TopControls.IsEnabled = false;
            BoardsContainer.Visibility = Visibility.Hidden;
            AttackResultText.Text = "";
            if (battleStarted)
            {
                SunkShipText.Visibility = Visibility.Hidden;
            }

            TurnOverlay.Visibility = Visibility.Visible;
            ReadyButton.Focus();
        }

        // End turn button
        private void EndTurnButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (game.gameIsOver || game.currentplayer is ComputerPlayer ||
                TurnOverlay.Visibility == Visibility.Visible ||
                !shotFiredThisTurn || !EndTurnButton.IsEnabled)
            {
                return;
            }

            AdvanceBattleTurn();
        }

        // Show the next players boards
        public void RevealBoards()
        {
            if (game.gameIsOver || TurnOverlay.Visibility != Visibility.Visible)
            {
                return;
            }

            TurnOverlay.Visibility = Visibility.Collapsed;
            BoardsContainer.Visibility = Visibility.Visible;
            TopControls.IsEnabled = true;

            if (battleStarted)
            {
                ShowPlayerBoards(nextDisplayedPlayer);
                SetTargetGridInput(true);
                ShowHumanTurn("Click a square on the Target Grid to fire.");
            }
            else
            {
                ShowPlacementBoards(nextDisplayedPlayer);
            }
        }

        // Ready button
        private void ReadyButton_Click(
            object sender, RoutedEventArgs e)
        {
            RevealBoards();
        }

        // Return to the main menu
        private void ReturnToMenu_Click(
            object sender, RoutedEventArgs e)
        {
            OpenWindow(new MainMenuWindow());
        }

        // Initialize a new round of battleship
        private void NewGame_Click(object sender, RoutedEventArgs e)
        {
            PlayerSetupWindow setup = new PlayerSetupWindow();
            setup.Owner = this;

            if (setup.ShowDialog() == true)
            {
                OpenWindow(new MainWindow(
                    setup.Player1Name,
                    setup.Player2Name,
                    setup.Player1Difficulty,
                    setup.Player2Difficulty));
            }
        }

        // Open the window passed as argument
        private void OpenWindow(Window window)
        {
            Application.Current.MainWindow = window;
            window.Show();

            Close();
        }

        // Show scoreboard
        private void ShowScoreboard_Click(object sender, RoutedEventArgs e)
        {
            ScoreboardWindow scores = new ScoreboardWindow();
            scores.Owner = this;
            scores.Show();
        }

        // Quit game
        private void QuitGame_Click(
            object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        // About pop-up
        private void AboutGame_Click(
            object sender, RoutedEventArgs e)
        {
            AboutWindow about = new AboutWindow();

            about.Owner = this;
            about.ShowDialog();
        }

        // Window load event
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            game = new Game(this, player1Name, player2Name, player1Difficulty, player2Difficulty);

            if (TryPlaceComputerFleet(game.p1, 1))
            {
                PlaceSecondFleet(showHandoff: false);
            }
            else
            {
                ShowPlacementBoards(1);
            }
        }
    }
}

