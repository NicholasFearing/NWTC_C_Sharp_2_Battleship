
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

        // Tracks whether the player has fired this turn
        private bool shotFiredThisTurn = false;
        private readonly DispatcherTimer computerTurnTimer = new DispatcherTimer();

        private bool battleStarted;
        private readonly DispatcherTimer placementTimer = new DispatcherTimer();

        //TODO these can probably be refactored out
        //by accessing currentPlayer.Name and currentPlayer.enemy.Name
        private string player1Name;
        private string player2Name;
        private readonly string player1Difficulty;
        private readonly string player2Difficulty;

        //the instance of the game
        public Game game;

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
        }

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

        private string GetPlayerName(int playerNumber)
        {
            if (playerNumber == 1)
            {
                return player1Difficulty == null ? player1Name : "Computer 1";
            }

            return player2Difficulty == null ? player2Name : "Computer 2";
        }

        // All the buttons use this one method
        private void Cell_Click(
            object sender, RoutedEventArgs e)
        {
            if (game == null || game.gameIsOver || game.currentplayer is ComputerPlayer || placementTimer.IsEnabled ||
                TurnOverlay.Visibility == Visibility.Visible)
            {
                return;
            }

            Button button = (Button)sender;
            var (row, col) = ((int, int))button.Tag;
            var board = (UniformGrid)button.Parent;
            if (battleStarted && board == GetBoardGrid(displayedPlayer, true) && board.IsHitTestVisible)
            {
                FireHumanShot(button, row, col);
            }
            else if (!battleStarted && board == GetBoardGrid(displayedPlayer, false))
            {
                PlaceHumanShip(row, col);
            }
        }

        private void PlaceHumanShip(int row, int col)
        {
            Ship ship = game.currentplayer.board.fleet.Find(candidate => candidate.name == ShipSelector.Text);
            bool vertical = VerticalOption.IsChecked == true;
            if (ship == null || !ship.PlaceShip(game.currentplayer.board.playBoard, (row, col), vertical,
                hardCPU: false, out List<int[]> positions))
            {
                return;
            }

            foreach (int[] cell in positions)
            {
                SetCellColor(displayedPlayer, false, cell[0], cell[1], Brushes.Snow);
            }

            int placedShipIndex = ShipSelector.SelectedIndex;
            ShipSelector.Items.RemoveAt(placedShipIndex);
            if (ShipSelector.Items.Count > 0)
            {
                ShipSelector.SelectedIndex = placedShipIndex % ShipSelector.Items.Count;
            }
            else
            {
                PauseAfterPlacement($"{GetPlayerName(displayedPlayer)}'s fleet is ready.");
            }
        }

        private void FireHumanShot(Button target, int row, int col)
        {
            if (target.Background == Brushes.Red || target.Background == Brushes.Gray)
            {
                ShowHumanTurn("You already fired at this square.");
                return;
            }

            if (shotFiredThisTurn)
            {
                ShowHumanTurn("You have already fired this turn.");
                return;
            }

            shotFiredThisTurn = true;
            SunkShipText.Visibility = Visibility.Hidden;

            Player attacker = game.currentplayer;
            attacker.Attack(row, col);
            ShowShot(attacker, row, col);

            game.CheckWinner();

            if (game.gameIsOver)
            {
                DisplayWinner();
            }
            else
            {
                ShowHumanTurn("Select End Turn.");
                EndTurnButton.IsEnabled = true;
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

            string result = isHit ? "hit" : "missed";
            AttackResultText.Text = $"Last shot: {GetPlayerName(attackerNumber)} {result} at {(char)('A' + col)}{row + 1}.";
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

        private bool FastTestMode => FastTestModeCheckBox.IsChecked == true;
        private TimeSpan PlacementDelay => TimeSpan.FromSeconds(FastTestMode ? 1 : 4);

#if DEBUG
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

        private void UpdatePlacementDelay(object sender, RoutedEventArgs e)
        {
            placementTimer.Interval = PlacementDelay;
        }
#endif

        private void PauseAfterPlacement(string message)
        {
            ShipPlacementControls.IsEnabled = false;
            StatusText.Text = message;
            placementTimer.Interval = PlacementDelay;
            placementTimer.Start();
        }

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

        private void ShowPlacementBoards(int playerNumber)
        {
            ShowPlayerBoards(playerNumber);
            StatusText.Text = $"{GetPlayerName(playerNumber)}, place your ships.";
        }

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

        private void ShowHumanTurn(string message)
        {
            int playerNumber = game.currentplayer == game.p1 ? 1 : 2;
            StatusText.Text = $"{GetPlayerName(playerNumber)}'s turn. {message}";
        }

        private void SetTargetGridInput(bool allowInput)
        {
            Player1TopGrid.IsHitTestVisible = allowInput && game.currentplayer == game.p1;
            Player2TopGrid.IsHitTestVisible = allowInput && game.currentplayer == game.p2;
            KeyboardNavigation.SetTabNavigation(Player1TopGrid,
                Player1TopGrid.IsHitTestVisible ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
            KeyboardNavigation.SetTabNavigation(Player2TopGrid,
                Player2TopGrid.IsHitTestVisible ? KeyboardNavigationMode.Continue : KeyboardNavigationMode.None);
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

