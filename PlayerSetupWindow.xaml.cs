using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Game_Battleship
{
    /// <summary>
    /// Interaction logic for PlayerSetupWindow.xaml
    /// </summary>
    public partial class PlayerSetupWindow : Window
    {
        // Names entered by the players
        public string Player1Name { get; private set; }
        public string Player2Name { get; private set; }

        public PlayerSetupWindow()
        {
            InitializeComponent();

            // Set the difficulty options
            string[] difficulties = { "Easy", "Hard" };
            Player1DifficultyComboBox.ItemsSource = difficulties;
            Player2DifficultyComboBox.ItemsSource = difficulties;
            Player1DifficultyComboBox.SelectedIndex = 0;
            Player2DifficultyComboBox.SelectedIndex = 0;

            Player1TypeComboBox.SelectionChanged += PlayerType_SelectionChanged;
            Player2TypeComboBox.SelectionChanged += PlayerType_SelectionChanged;
        }

        private void PlayerType_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            ShowPlayerFields(
                Player1ComputerOption.IsSelected, Player1NamePanel, Player1DifficultyPanel);
            ShowPlayerFields(
                Player2ComputerOption.IsSelected, Player2NamePanel, Player2DifficultyPanel);
        }

        private void ShowPlayerFields(
            bool isComputer, StackPanel namePanel, StackPanel difficultyPanel)
        {
            // Show the difficulty dropdown if the player is a computer
            if (isComputer)
            {
                namePanel.Visibility = Visibility.Collapsed;
                difficultyPanel.Visibility = Visibility.Visible;
            }
            else
            {
                namePanel.Visibility = Visibility.Visible;
                difficultyPanel.Visibility = Visibility.Collapsed;
            }
        }

        // Validate names and continue
        private void ContinueButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (Player1ComputerOption.IsSelected || Player2ComputerOption.IsSelected)
            {
                MessageBox.Show(this, "CPU mode is not ready yet.", "Player Setup");
                return;
            }

            string name1 = Player1NameTextBox.Text.Trim();
            string name2 = Player2NameTextBox.Text.Trim();

            // Make sure both names are entered
            if (name1 == "" || name2 == "")
            {
                MessageBox.Show(
                    "Please enter both player names.",
                    "Player Setup");

                return;
            }

            // Save the names
            Player1Name = name1;
            Player2Name = name2;

            // Return to the window that opened setup
            DialogResult = true;
        }

        // Return without starting
        private void BackButton_Click(
            object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
