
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
        // Tracks which players boards are being shown
        private int displayedPlayer = 1;
        private int nextDisplayedPlayer = 1;

        // Stores the selected attack position
        private int selectedShotRow = -1;
        private int selectedShotCol = -1;

        // Tracks whether the player has fired this turn
        private bool shotFiredThisTurn = false;
        private readonly DispatcherTimer computerTurnTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(135.0)
        };

        // Track completed ship placements
        private bool player1PlacementReady = false;
        private bool player2PlacementReady = false;

        //TODO these can probably be refactored out
        //by accessing currentPlayer.Name and currentPlayer.enemy.Name
        private string player1Name;
        private string player2Name;
        private readonly string player1Difficulty;
        private readonly string player2Difficulty;

        //the instance of the game
        public Game game;

        public (int, int) focus;

        public MainWindow(string name1, string name2, string difficulty1, string difficulty2)
        {
            InitializeComponent();
            computerTurnTimer.Tick += ComputerTurnTimer_Tick;
            Closed += (_, _) => computerTurnTimer.Stop();

            player1Name = name1;
            player2Name = name2;
            player1Difficulty = difficulty1;
            player2Difficulty = difficulty2;

            CreateLabels();

            // Create all four baords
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

        // Display whether an attack was a hit or miss
        private void DisplayAttackResult(
            int playerNumber,
            int row,
            int col,
            bool isHit)
        {
            SetCellColor(
                playerNumber, true, row, col, isHit ? Brushes.Red : Brushes.Gray);

            AttackResultText.Foreground = isHit ? Brushes.DarkRed : Brushes.DarkSlateGray;
            AttackResultText.Text = isHit ? "HIT!" : "MISS!";
        }

        public void DisplaySunkMessage(string shipName)
        {
            // Ship shows the sinking popup.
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
            ConfirmShotButton.IsEnabled = false;
            ConfirmShotButton.Visibility = Visibility.Collapsed;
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

            StatusText.Text =
                "Player " + playerNumber + "'s boards.";
        }

        // All the buttons use this one method
        private void Cell_Click(
            object sender, RoutedEventArgs e)
        {
            if (game == null || game.gameIsOver || game.currentplayer is ComputerPlayer ||
                TurnOverlay.Visibility == Visibility.Visible)
            {
                return;
            }

            Button button = (Button)sender;

            var (row, col) =
                ((int, int))button.Tag;

            UniformGrid board =
                (UniformGrid)button.Parent;

            bool isTargetGrid = board == Player1TopGrid || board == Player2TopGrid;

            // Only use the Fleet Grid during placement
            if (!isTargetGrid && ShipPlacementControls.Visibility != Visibility.Visible)
            {
                return;
            }

            this.focus = (row, col);

            // Select an attack position on the top board
            if (isTargetGrid)
            {
                if (button.Background == Brushes.Red || button.Background == Brushes.Gray)
                {
                    StatusText.Text = "You already fired at this square.";
                    return;
                }

                // Prevent more than one shot per turn
                if (shotFiredThisTurn)
                {
                    StatusText.Text = "You have already fired this turn.";
                    return;
                }

                // Restore the previous selected square to blue
                if (selectedShotRow != -1 && selectedShotCol != -1)
                {
                    SetCellColor(
                        displayedPlayer,
                        true,
                        selectedShotRow,
                        selectedShotCol,
                        Brushes.DodgerBlue);
                }

                // Save the newly selected square
                selectedShotRow = row;
                selectedShotCol = col;

                // Highlight the selected square yellow
                SetCellColor(
                    displayedPlayer,
                    true,
                    row,
                    col,
                    Brushes.Gold);

                // Enable Confirm Shot and set focus
                ConfirmShotButton.IsEnabled = true;
                ConfirmShotButton.Focus();


                StatusText.Text =
                    "Selected " +
                    ((char)('A' + col)) + (row + 1) +
                    ". Click Confirm Shot to fire.";
            }
            else
            {
                // Bottom board is for ship placement
                Ship currentShip = new Ship(this);

                //find ship in dropdown
                foreach (Ship ship in (displayedPlayer == 1 ? game.p1 : game.p2).board.fleet)
                {
                    if (this.ShipSelector.Text == ship.name)
                    {
                        currentShip = ship;
                    }
                }

                //this checks that an empty line in the dropdown
                //isn't being placed as a ship with size = 0
                if (currentShip.size > 0)
                {
                    bool axis = (VerticalOption.IsChecked == true);
                    if (currentShip.PlaceShip(game.currentplayer.board.playBoard, focus, axis, displayedPlayer.GetType().ToString(),
                        out List<int[]> positions))
                    {
                        foreach (int[] cell in positions)
                        {
                            SetCellColor(displayedPlayer, false, cell[0], cell[1], Brushes.Snow);
                        }

                        // Remove the placed ship and select the next one
                        int placedShipIndex = ShipSelector.SelectedIndex;
                        ShipSelector.Items.RemoveAt(placedShipIndex);

                        if (ShipSelector.Items.Count > 0)
                        {
                            ShipSelector.SelectedIndex = placedShipIndex % ShipSelector.Items.Count;
                        }

                        // Count successfully placed ships
                        if (displayedPlayer == 1)
                        {
                            player1ShipsPlaced++;

                            if (player1ShipsPlaced >= 5)
                            {
                                player1PlacementReady = true;

                                player2PlacementReady = TryPlaceComputerFleet(game.p2, 2);
                                if (player2PlacementReady)
                                {
                                    FinishComputerPlacement();
                                    return;
                                }

                                ShipSelector.Items.Clear();

                                foreach (Ship ship in game.p2.board.fleet)
                                { ShipSelector.Items.Add(ship.name); }

                                ShipSelector.SelectedIndex = 0;

                                game.currentplayer = game.p2;

                                ShowTurnOverlay("Pass to Player 2.", 2);
                            }
                        }
                        else
                        {
                            player2ShipsPlaced++;

                            if (player2ShipsPlaced >= 5)
                            {
                                player2PlacementReady = true;
                            }
                        }

                        // Update the Start Battle button
                        UpdateStartButton();
                    }
                }

                StatusText.Text =
                        "Selected: " +
                        ((char)('A' + col)) + (row + 1);
            }
        }

        private void ConfirmShotButton_Click(
            object sender, RoutedEventArgs e)
        {
            // Make sure a square was selected
            if (game.gameIsOver || game.currentplayer is ComputerPlayer ||
                TurnOverlay.Visibility == Visibility.Visible ||
                selectedShotRow == -1 || selectedShotCol == -1)
            {
                return;
            }

            // Save the selected position
            int row = selectedShotRow;
            int col = selectedShotCol;

            // Clear the selection
            selectedShotRow = -1;
            selectedShotCol = -1;

            ConfirmShotButton.IsEnabled = false;

            Player attacker = game.currentplayer;
            attacker.Attack(row, col);
            ShowShot(attacker, row, col);

            // Lock additional shots for this turn
            shotFiredThisTurn = true;
            ConfirmShotButton.IsEnabled = false;

            game.CheckWinner();

            if (game.gameIsOver)
            {
                DisplayWinner();
            }
            else if (!game.gameIsOver)
            {
                EndTurnButton.Focus();
            }
        }


        private void ShowShot(Player attacker, int row, int col)
        {
            int attackerNumber = attacker == game.p1 ? 1 : 2;
            bool isHit = attacker.enemy.board.playBoard[row, col].isHit;
            DisplayAttackResult(attackerNumber, row, col, isHit);

            if (isHit || attacker is ComputerPlayer)
            {
                int defenderNumber = attackerNumber == 1 ? 2 : 1;
                SetCellColor(defenderNumber, false, row, col, isHit ? Brushes.Red : Brushes.Gray);
            }

            if (attacker is ComputerPlayer)
            {
                string result = isHit ? "hit" : "miss";
                AttackResultText.Text = $"Computer {attackerNumber}: {result} at {(char)('A' + col)}{row + 1}";
            }
        }

        private bool TryPlaceComputerFleet(Player player, int playerNumber)
        {
            if (player is not ComputerPlayer computer)
            {
                return false;
            }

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

        private void FinishComputerPlacement()
        {
            ShipPlacementControls.Visibility = Visibility.Collapsed;
            StatusText.Text = "All ships placed. Select Start Battle.";
            UpdateStartButton();
        }

        // Check whether both players have placed their ships
        private void UpdateStartButton()
        {
            StartButton.IsEnabled = player1PlacementReady && player2PlacementReady;
        }

        // Count successful ship placements
        private int player1ShipsPlaced = 0;
        private int player2ShipsPlaced = 0;

        // Start game button
        private void StartButton_Click(
            object sender, RoutedEventArgs e)
        {
            // Start the game
            game.StartGame();

            // Show the attack boards
            Player1AttackPanel.Visibility = Visibility.Visible;
            Player2AttackPanel.Visibility = Visibility.Visible;
            AttackResultText.Visibility = Visibility.Visible;

            // Allow players to select targets
            Player1TopGrid.IsEnabled = true;
            Player2TopGrid.IsEnabled = true;

            // Hide ship placement controls
            ShipPlacementControls.Visibility = Visibility.Collapsed;
            Player1BottomGrid.IsHitTestVisible = false;
            Player2BottomGrid.IsHitTestVisible = false;
            KeyboardNavigation.SetTabNavigation(Player1BottomGrid, KeyboardNavigationMode.None);
            KeyboardNavigation.SetTabNavigation(Player2BottomGrid, KeyboardNavigationMode.None);

            // Hide Start Battle
            StartButton.Visibility = Visibility.Collapsed;
            BeginBattleTurn(starting: true);
        }

        private void BeginBattleTurn(bool starting = false)
        {
            Player player = game.currentplayer;
            int playerNumber = player == game.p1 ? 1 : 2;
            bool computerIsPlaying = player is ComputerPlayer;
            ConfirmShotButton.Visibility = computerIsPlaying ? Visibility.Collapsed : Visibility.Visible;
            EndTurnButton.Visibility = computerIsPlaying ? Visibility.Collapsed : Visibility.Visible;

            if (computerIsPlaying)
            {
                ClearShotSelection();
                StatusText.Text = $"Computer {playerNumber} is taking its turn.";
                computerTurnTimer.Start();
            }
            else if (player.enemy is ComputerPlayer)
            {
                ClearShotSelection();
                shotFiredThisTurn = false;
                ShowPlayerBoards(playerNumber);
                StatusText.Text = "Select a square on the Target Grid.";
            }
            else
            {
                string message = starting
                    ? "All ships placed. Pass to Player 1 to start."
                    : $"Pass to Player {playerNumber}";
                ShowTurnOverlay(message, playerNumber);
            }
        }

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

            var (row, col) = computer.ChooseAttack();
            ShowShot(computer, row, col);

            game.CheckWinner();

            if (game.gameIsOver)
            {
                DisplayWinner();
            }

            AdvanceBattleTurn();
        }

        private void AdvanceBattleTurn()
        {
                game.SwitchTurn();
                BeginBattleTurn();
        }

        // Show the turn switching screen
        public void ShowTurnOverlay(
            string message, int nextPlayer)
        {
            if (nextPlayer != 1 && nextPlayer != 2)
                return;

            nextDisplayedPlayer = nextPlayer;

            ClearShotSelection();
            TurnMessage.Text = message;
            TopControls.IsEnabled = false;
            BoardsContainer.Visibility = Visibility.Hidden;
            AttackResultText.Text = "";

            TurnOverlay.Visibility = Visibility.Visible;
            ReadyButton.Focus();
        }

        // End turn button
        private void EndTurnButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (game.gameIsOver || game.currentplayer is ComputerPlayer ||
                TurnOverlay.Visibility == Visibility.Visible)
            {
                return;
            }

            AdvanceBattleTurn();
        }

        private void ClearShotSelection()
        {
            if (selectedShotRow != -1 && selectedShotCol != -1)
            {
                SetCellColor(displayedPlayer, true, selectedShotRow, selectedShotCol, Brushes.DodgerBlue);
            }

            selectedShotRow = -1;
            selectedShotCol = -1;
            ConfirmShotButton.IsEnabled = false;
        }

        // Show the next players boards
        public void RevealBoards()
        {
            if (game.gameIsOver || TurnOverlay.Visibility != Visibility.Visible)
            {
                return;
            }

            ShowPlayerBoards(nextDisplayedPlayer);

            // Allow the next player to fire
            shotFiredThisTurn = false;

            TurnOverlay.Visibility = Visibility.Collapsed;
            BoardsContainer.Visibility = Visibility.Visible;
            TopControls.IsEnabled = true;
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

        private void OpenWindow(Window window)
        {
            Application.Current.MainWindow = window;
            window.Show();

            Close();
        }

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

        // About popup
        private void AboutGame_Click(
            object sender, RoutedEventArgs e)
        {
            AboutWindow about = new AboutWindow();

            about.Owner = this;
            about.ShowDialog();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            game = new Game(this, player1Name, player2Name, player1Difficulty, player2Difficulty);

            player1PlacementReady = TryPlaceComputerFleet(game.p1, 1);
            if (player1PlacementReady)
            {
                player2PlacementReady = TryPlaceComputerFleet(game.p2, 2);
                if (player2PlacementReady)
                {
                    FinishComputerPlacement();
                }
                else
                {
                    game.currentplayer = game.p2;
                    ShowPlayerBoards(2);
                }
            }
        }
    }
}

