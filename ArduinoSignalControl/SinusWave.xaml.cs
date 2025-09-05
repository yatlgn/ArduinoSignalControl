using System;
using System.Globalization;
using System.Threading;
using System.Windows;

namespace ArduinoSignalControl
{
    public partial class SinusWave : Window
    {
        private MainWindow mainWindow;

        public SinusWave(MainWindow main)
        {
            InitializeComponent();
            mainWindow = main;

            if (mainWindow.SerialPortOpen())
            {
                Thread.Sleep(50); 
                mainWindow.SendRawCommand("<@B>\n");
            }
            else
            {
                MessageBox.Show("Serial port is not open.", "Serial Error");
            }
        }

        private void SendButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string freq = F(FrequencyTextBox.Text);
                string amp = F(AmplitudeTextBox.Text);

                if (!mainWindow.SerialPortOpen())
                {
                    MessageBox.Show("Serial port is not open.", "Serial Error");
                    return;
                }

                string command = $"<{freq},{amp}>\n";
                Thread.Sleep(50); 
                mainWindow.SendSerialCommand(command);
                StatusTextBlock.Text = "Sent!";
            }
            catch (FormatException)
            {
                MessageBox.Show("Please enter valid numeric values.", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Transmission Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string F(string text)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double val)
                ? val.ToString("G", CultureInfo.InvariantCulture)
                : throw new FormatException("Invalid numeric input.");
        }

        private void BackToMain_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
