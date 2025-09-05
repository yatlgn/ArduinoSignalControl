using System;
using System.Diagnostics;
using System.IO.Ports;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ArduinoSignalControl
{
    public partial class MainWindow : Window
    {
        private SerialPort serialPort;
        private bool isConnected = false;
        private Storyboard blinkStoryboard;

        public MainWindow()
        {
            InitializeComponent();
            LoadPorts();
            blinkStoryboard = (Storyboard)FindResource("BlinkGreen");
        }

        private void LoadPorts()
        {
            PortComboBox.ItemsSource = SerialPort.GetPortNames();
            if (PortComboBox.Items.Count > 0)
                PortComboBox.SelectedIndex = 0;
        }

        private void ConnectionButton_Click(object sender, RoutedEventArgs e)
        {
            PortSelectionPanel.Visibility = PortSelectionPanel.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
            ArduinoWarningText.Visibility = Visibility.Visible;

            LoadPorts();
            UploadStatusText.Visibility = Visibility.Collapsed;
        }


        private async void UploadSketch_Click(object sender, RoutedEventArgs e)
        {
            if (PortComboBox.SelectedItem == null)
            {
                MessageBox.Show("Please select a COM port.", "No Port Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string selectedPort = PortComboBox.SelectedItem.ToString();

            UploadStatusText.Text = "Uploading sketch...";
            UploadStatusText.Visibility = Visibility.Visible;

            bool uploadResult = await UploadSketchAsync(selectedPort);

            if (uploadResult)
            {
                UploadStatusText.Text = "Upload successful. You can now connect manually.";
                MessageBox.Show("Sketch uploaded successfully!\nClick 'Open Serial' to connect.", "Upload Complete", MessageBoxButton.OK, MessageBoxImage.Information);

                ArduinoWarningText.Visibility = Visibility.Collapsed;


                if (serialPort != null && serialPort.IsOpen)
                {
                    serialPort.Close();
                    isConnected = false;
                    UpdateConnectionStatus(false);
                }

                ToggleSerialButton.Content = "Open Serial";
            }
            else
            {
                UploadStatusText.Text = "Upload failed.";
                MessageBox.Show("Sketch upload failed. See output log below.", "Upload Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                UpdateConnectionStatus(false);
            }
        }

        private async Task<bool> UploadSketchAsync(string port)
        {
            try
            {
                string arduinoCliExe = @"C:\Users\Yaren\source\repos\ArduinoSignalControl\arduino_sender\arduino-cli.exe";
                string sketchPath = @"C:\Users\Yaren\source\repos\ArduinoSignalControl\arduino_sender\sketch";
                string fqbn = "arduino:sam:arduino_due_x";

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = arduinoCliExe,
                    Arguments = $"upload -p {port} --fqbn {fqbn} \"{sketchPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };

                using Process process = new Process();
                process.StartInfo = psi;

                Dispatcher.Invoke(() => UploadOutputTextBox.Clear());

                process.OutputDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        Dispatcher.Invoke(() =>
                        {
                            UploadOutputTextBox.AppendText(e.Data + Environment.NewLine);
                            UploadOutputTextBox.ScrollToEnd();
                        });
                    }
                };

                process.ErrorDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        Dispatcher.Invoke(() =>
                        {
                            UploadOutputTextBox.AppendText("[ERROR] " + e.Data + Environment.NewLine);
                            UploadOutputTextBox.ScrollToEnd();
                        });
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                await process.WaitForExitAsync();

                return process.ExitCode == 0;
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    UploadOutputTextBox.AppendText($"[EXCEPTION] {ex.Message}{Environment.NewLine}");
                    UploadOutputTextBox.ScrollToEnd();
                });
                return false;
            }
        }

        private void ToggleSerialButton_Click(object sender, RoutedEventArgs e)
        {
            if (PortComboBox.SelectedItem == null)
            {
                MessageBox.Show("Please select a COM port to open serial.", "Missing Port", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string selectedPort = PortComboBox.SelectedItem.ToString();

            try
            {
            
                if (serialPort == null || serialPort.PortName != selectedPort)
                {
                    if (serialPort != null && serialPort.IsOpen)
                        serialPort.Close();

                    serialPort = new SerialPort(selectedPort, 9600);
                }

                if (serialPort.IsOpen)
                {
                    serialPort.Close();
                    isConnected = false;
                    UpdateConnectionStatus(false);
                    ToggleSerialButton.Content = "Open Serial";
                    MessageBox.Show("Serial port closed.", "Disconnected", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    serialPort.Open();
                    isConnected = true;
                    UpdateConnectionStatus(true);
                    ToggleSerialButton.Content = "Close Serial";
                    MessageBox.Show("Serial port opened successfully.", "Connected", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Serial toggle failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void UpdateConnectionStatus(bool connected)
        {
            if (connected)
            {
                ConnectionStatusIndicator.Fill = new SolidColorBrush(Colors.Green);
                ConnectionStatusText.Text = "Connected";
                blinkStoryboard.Begin();
            }
            else
            {
                blinkStoryboard.Stop();
                ConnectionStatusIndicator.Fill = new SolidColorBrush(Colors.Red);
                ConnectionStatusText.Text = "Disconnected";
                ToggleSerialButton.Content = "Open Serial";
            }
        }

        private void PulseTrain_Click(object sender, RoutedEventArgs e)
        {
            var phase2 = new Phase2Window(this); // Pass this MainWindow instance
            phase2.ShowDialog();
        }

        private void Sinus_Click(object sender, RoutedEventArgs e)
        {
            var sinus = new SinusWave(this); // Pass this MainWindow instance
            sinus.ShowDialog();
        }


        public bool SerialPortOpen()
        {
            return serialPort != null && serialPort.IsOpen;
        }

        public void SendSerialCommand(string command)
        {
            if (SerialPortOpen())
            {
                serialPort.WriteLine(command);
            }
        }
        public void SendRawCommand(string raw)
        {
            if (serialPort != null && serialPort.IsOpen)
            {
                serialPort.WriteLine(raw);
            }
        }
    }
}
