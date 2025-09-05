using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ArduinoSignalControl
{
    public partial class Phase2Window : Window
    {
        private MainWindow mainWindow;

        public Phase2Window(MainWindow main)
        {
            InitializeComponent();
            mainWindow = main;

            mainWindow.SendRawCommand("<@A>");

            SetEqualizeMode(false);
            SetPulseMode(1); // Başlangıç modu 1
        }

        private void SetEqualizeMode(bool useEqualFreq)
        {
            LblTotalFreq.Visibility = useEqualFreq ? Visibility.Visible : Visibility.Collapsed;
            CommonFreq.Visibility = useEqualFreq ? Visibility.Visible : Visibility.Collapsed;
            BtnEqualizeFreq.Visibility = useEqualFreq ? Visibility.Visible : Visibility.Collapsed;

            bool manualFreqEnabled = !useEqualFreq;
            Freq1.IsEnabled = manualFreqEnabled;
            Freq2.IsEnabled = manualFreqEnabled;
            Freq3.IsEnabled = manualFreqEnabled;
            Freq4.IsEnabled = manualFreqEnabled;
            Freq5.IsEnabled = manualFreqEnabled;

            if (useEqualFreq)
            {
                Freq1.Text = Freq2.Text = Freq3.Text = Freq4.Text = Freq5.Text = "0";
            }
        }

        private void ChkUseEqualFreq_Checked(object sender, RoutedEventArgs e) => SetEqualizeMode(true);
        private void ChkUseEqualFreq_Unchecked(object sender, RoutedEventArgs e) => SetEqualizeMode(false);

        private static string F(string text) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double val)
            ? val.ToString("G", CultureInfo.InvariantCulture)
            : "0";

        private static string LeadLagString(string text)
        {
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
            {
                if (val < -0.5 || val > 0.5)
                    throw new FormatException("Lead/Lag value must be between -0.5 and 0.5.");
                return val.ToString(CultureInfo.InvariantCulture);
            }
            else
                throw new FormatException("Invalid Lead/Lag input.");
        }

        private static string AngleString(string text) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double val) ? val.ToString(CultureInfo.InvariantCulture) : "0";

        private void BtnEqualizeFreq_Click(object sender, RoutedEventArgs e)
        {
            if (!double.TryParse(CommonFreq.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double totalFreq) || totalFreq <= 0)
            {
                MessageBox.Show("Please enter a valid total pulse train frequency.", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            double eachFreq = totalFreq * 4.0;
            Freq1.Text = Freq2.Text = Freq3.Text = Freq4.Text = Freq5.Text = eachFreq.ToString(CultureInfo.InvariantCulture);

            MessageBox.Show($"Frequencies equalized: {eachFreq} Hz per pulse", "Equalize Frequencies");
        }

        private void SendToArduino(object sender, RoutedEventArgs e)
        {
            try
            {
                string freq1, freq2, freq3, freq4, freq5;

                if (ChkUseEqualFreq.IsChecked == true)
                {
                    freq1 = freq2 = freq3 = freq4 = freq5 = Freq1.Text;
                }
                else
                {
                    freq1 = Freq1.Text;
                    freq2 = Freq2.Text;
                    freq3 = Freq3.Text;
                    freq4 = Freq4.Text;
                    freq5 = Freq5.Text;
                }

                string pulse1 = $"{F(Amp1.Text)},{F(freq1)},{F(Duty1.Text)},{LeadLagString(LeadLag1.Text)},{AngleString(Angle1.Text)}";
                string pulse2 = $"{F(Amp2.Text)},{F(freq2)},{F(Duty2.Text)},{LeadLagString(LeadLag2.Text)},{AngleString(Angle2.Text)}";
                string pulse3 = $"{F(Amp3.Text)},{F(freq3)},{F(Duty3.Text)},{LeadLagString(LeadLag3.Text)},{AngleString(Angle3.Text)}";
                string pulse4 = $"{F(Amp4.Text)},{F(freq4)},{F(Duty4.Text)},{LeadLagString(LeadLag4.Text)},{AngleString(Angle4.Text)}";
                string pulse5 = $"{F(Amp5.Text)},{F(freq5)},{F(Duty5.Text)},{LeadLagString(LeadLag5.Text)},{AngleString(Angle5.Text)}";

                string fullCommand = $"<{pulse1};{pulse2};{pulse3};{pulse4};{pulse5}>\n";

                if (mainWindow.SerialPortOpen())
                {
                    Thread.Sleep(50);
                    mainWindow.SendSerialCommand(fullCommand);
                    MessageBox.Show("Signal sent:\n" + fullCommand, "Success");
                }
                else
                {
                    MessageBox.Show("Serial port is not open.", "Serial Error");
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("Please enter valid numeric values.", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error sending data: " + ex.Message, "Transmission Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EnableLeadLagCheckbox_Checked(object sender, RoutedEventArgs e) => SetPulseMode(PulseModeComboBox.SelectedIndex + 1);
        private void EnableLeadLagCheckbox_Unchecked(object sender, RoutedEventArgs e) => SetPulseMode(PulseModeComboBox.SelectedIndex + 1);
        private void EnableAngleCheckbox_Checked(object sender, RoutedEventArgs e) => SetPulseMode(PulseModeComboBox.SelectedIndex + 1);
        private void EnableAngleCheckbox_Unchecked(object sender, RoutedEventArgs e) => SetPulseMode(PulseModeComboBox.SelectedIndex + 1);

        private void BackToMain(object sender, RoutedEventArgs e) => this.Close();

        private void ChkInvertAll_Checked(object sender, RoutedEventArgs e)
        {
            if (mainWindow.SerialPortOpen())
            {
                Thread.Sleep(50);
                mainWindow.SendRawCommand("<Invert:ON>\n");
            }
            else
                MessageBox.Show("Serial port is not open.", "Serial Error");
        }

        private void ChkInvertAll_Unchecked(object sender, RoutedEventArgs e)
        {
            if (mainWindow.SerialPortOpen())
            {
                Thread.Sleep(50);
                mainWindow.SendRawCommand("<Invert:OFF>\n");
            }
            else
                MessageBox.Show("Serial port is not open.", "Serial Error");
        }

        private void PulseModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PulseModeComboBox.SelectedIndex < 0) return;
            int mode = PulseModeComboBox.SelectedIndex + 1;
            SetPulseMode(mode);
        }

        private void SetPulseMode(int mode)
        {
            SetPulseEnabled(Pulse1Panel, true);
            SetPulseEnabled(Pulse2Panel, true);
            SetPulseEnabled(Pulse3Panel, mode >= 2);
            SetPulseEnabled(Pulse4Panel, mode >= 2);
            SetPulseEnabled(Pulse5Panel, mode == 3);
        }

        private void SetPulseEnabled(StackPanel pulsePanel, bool isUsed)
        {
            if (pulsePanel == null) return;

            pulsePanel.Visibility = Visibility.Visible;

            foreach (var child in pulsePanel.Children)
            {
                if (child is TextBox tb)
                {
                    // Yazı rengi: kullanılmayanlarda gri
                    tb.Foreground = isUsed ? Brushes.Black : Brushes.Gray;

                    // LeadLag ve Angle kontrolleri hem kullanılabilir hem checkbox'a bağlı
                    if (tb.Name.Contains("LeadLag"))
                    {
                        tb.IsEnabled = isUsed && EnableLeadLagCheckbox.IsChecked == true;
                    }
                    else if (tb.Name.Contains("Angle"))
                    {
                        tb.IsEnabled = isUsed && EnableAngleCheckbox.IsChecked == true;
                    }
                    else
                    {
                        tb.IsEnabled = isUsed;
                    }
                }
                else if (child is TextBlock textBlock)
                {
                    
                    if (textBlock.FontWeight == FontWeights.Bold && textBlock.Text.StartsWith("Pulse"))
                    {
                        textBlock.Foreground = isUsed ? Brushes.Black : Brushes.LightGray;
                    }
                    else
                    {
                        
                        textBlock.Foreground = isUsed ? Brushes.Black : Brushes.LightGray;
                    }
                }
            }
        }

    }
}
