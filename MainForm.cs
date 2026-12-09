
using Microsoft.VisualBasic.Devices;
using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Http;
using System.Text.Json;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace lcdplay
{
    public class MainForm : Form
    {
        public Label PingValue = null!;
        public Label TemperatureValue = null!;
        public Label CpuValue = null!;
        public Label RamValue = null!;

        public ProgressBar CpuBar = null!;
        public ProgressBar RamBar = null!;

        private static readonly HttpClient client = new HttpClient();

        private System.Windows.Forms.Timer UpdateTimer = null!;
        private System.Windows.Forms.Timer PingTimer = null!;
        private System.Windows.Forms.Timer WeatherTimer = null!;

        private readonly Color background = Color.FromArgb(15, 17, 26);
        private readonly Color cardColor = Color.FromArgb(25, 28, 42);
        private readonly Color purple = Color.FromArgb(151, 104, 255);
        private readonly Color muted = Color.FromArgb(145, 150, 170);

        private readonly PerformanceCounter cpuCounter =
            new PerformanceCounter("Processor", "% Processor Time", "_Total");

        public MainForm()
        {
            Text = "NEXUS | System Monitor";
            Size = new Size(1000, 680);
            MinimumSize = new Size(650, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = background;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10);

            BuildUI();

            Load += async (sender, e) =>
            {
                await Task.WhenAll(
                    StartWeatherMonitoringAsync(),
                    StartPingMonitoringAsync()
                );
            };

            startMonitoring();

            FormClosed += (sender, e) =>
            {
                UpdateTimer?.Stop();
                PingTimer?.Stop();
                WeatherTimer?.Stop();

                UpdateTimer?.Dispose();
                PingTimer?.Dispose();
                WeatherTimer?.Dispose();

                cpuCounter.Dispose();
            };
        }

        private void BuildUI()
        {
            // MAIN LAYOUT
            TableLayoutPanel main = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(25),
                ColumnCount = 1,
                RowCount = 3,
                BackColor = background
            };

            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 85));
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));

            Controls.Add(main);

            // HEADER
            TableLayoutPanel header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = background
            };

            header.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 70));

            header.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 30));

            Panel headerLeft = new Panel
            {
                Dock = DockStyle.Fill
            };

            Label title = new Label
            {
                Text = "NEXUS",
                Font = new Font("Segoe UI", 25, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Top,
                Height = 48
            };

            Label subtitle = new Label
            {
                Text = "SYSTEM PERFORMANCE MONITOR",
                Font = new Font("Segoe UI", 9),
                ForeColor = muted,
                Dock = DockStyle.Top,
                Height = 25
            };

            headerLeft.Controls.Add(subtitle);
            headerLeft.Controls.Add(title);

            Label live = new Label
            {
                Text = "●  SYSTEM ONLINE",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(75, 220, 155),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };

            header.Controls.Add(headerLeft, 0, 0);
            header.Controls.Add(live, 1, 0);

            // DASHBOARD GRID
            TableLayoutPanel grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(0, 8, 0, 8)
            };

            grid.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 50));

            grid.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 50));

            grid.RowStyles.Add(
                new RowStyle(SizeType.Percent, 50));

            grid.RowStyles.Add(
                new RowStyle(SizeType.Percent, 50));

            // PING CARD
            PingValue = CreateValueLabel("-- ms");

            Panel pingCard = CreateCard(
                "INTERNET LATENCY",
                "Response time to external server",
                "PING",
                PingValue
            );

            // WEATHER CARD
            TemperatureValue = CreateValueLabel("-- °C");

            Panel weatherCard = CreateCard(
                "LOCAL WEATHER",
                "Hyderabad, Pakistan",
                "WEATHER",
                TemperatureValue
            );

            // CPU CARD
            CpuValue = CreateValueLabel("--%");

            CpuBar = CreateProgressBar();

            Panel cpuCard = CreateCard(
                "PROCESSOR",
                "Current CPU utilization",
                "CPU",
                CpuValue,
                CpuBar
            );

            // RAM CARD
            RamValue = CreateValueLabel("--%");

            RamBar = CreateProgressBar();

            Panel ramCard = CreateCard(
                "MEMORY",
                "System RAM utilization",
                "RAM",
                RamValue,
                RamBar
            );

            grid.Controls.Add(pingCard, 0, 0);
            grid.Controls.Add(weatherCard, 1, 0);
            grid.Controls.Add(cpuCard, 0, 1);
            grid.Controls.Add(ramCard, 1, 1);

            // FOOTER
            Label footer = new Label
            {
                Text = "NEXUS  •  LOCAL SYSTEM DASHBOARD  •  v1.0",
                ForeColor = muted,
                Font = new Font("Segoe UI", 8),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            main.Controls.Add(header, 0, 0);
            main.Controls.Add(grid, 0, 1);
            main.Controls.Add(footer, 0, 2);
        }

        // RESPONSIVE CARD
        private Panel CreateCard(
            string heading,
            string description,
            string tag,
            Label value,
            ProgressBar? bar = null)
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = cardColor,
                Margin = new Padding(8),
                Padding = new Padding(18)
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = bar == null ? 3 : 4,
                BackColor = cardColor
            };

            layout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 30));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 25));

            layout.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            if (bar != null)
            {
                layout.RowStyles.Add(
                    new RowStyle(SizeType.Absolute, 20));
            }

            // CARD HEADING AND TAG
            TableLayoutPanel headingLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };

            headingLayout.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 100));

            headingLayout.ColumnStyles.Add(
                new ColumnStyle(SizeType.AutoSize));

            Label title = new Label
            {
                Text = heading,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            Label badge = new Label
            {
                Text = tag,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = purple,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                AutoSize = true
            };

            headingLayout.Controls.Add(title, 0, 0);
            headingLayout.Controls.Add(badge, 1, 0);

            // DESCRIPTION
            Label desc = new Label
            {
                Text = description,
                Font = new Font("Segoe UI", 9),
                ForeColor = muted,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            // VALUE
            value.Dock = DockStyle.Fill;
            value.Font = new Font("Segoe UI", 25, FontStyle.Bold);
            value.TextAlign = ContentAlignment.MiddleLeft;
            value.AutoSize = false;

            layout.Controls.Add(headingLayout, 0, 0);
            layout.Controls.Add(desc, 0, 1);
            layout.Controls.Add(value, 0, 2);

            if (bar != null)
            {
                bar.Dock = DockStyle.Fill;
                bar.Margin = new Padding(0, 3, 0, 3);

                layout.Controls.Add(bar, 0, 3);
            }

            card.Controls.Add(layout);

            return card;
        }

        private Label CreateValueLabel(string initialText)
        {
            return new Label
            {
                Text = initialText,
                Font = new Font("Segoe UI", 25, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false
            };
        }

        private ProgressBar CreateProgressBar()
        {
            return new ProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Style = ProgressBarStyle.Continuous
            };
        }

        // WEATHER
        private async Task LoadWeatherAsync()
        {
            string url =
                "https://api.open-meteo.com/v1/forecast?latitude=25.3969&longitude=68.3772&current=temperature_2m,relative_humidity_2m&timezone=GMT";

            try
            {
                string response = await client.GetStringAsync(url);

                using JsonDocument document =
                    JsonDocument.Parse(response);

                double temperature = document.RootElement
                    .GetProperty("current")
                    .GetProperty("temperature_2m")
                    .GetDouble();

                TemperatureValue.Text = $"{temperature:0.0} °C";
            }
            catch (Exception ex)
            {
                TemperatureValue.Text = "Unavailable";
                Debug.WriteLine(ex.Message);
            }
        }

        private async Task StartWeatherMonitoringAsync()
        {
            WeatherTimer = new System.Windows.Forms.Timer
            {
                Interval = 600000
            };

            WeatherTimer.Tick += async (s, e) =>
            {
                WeatherTimer.Stop();

                try
                {
                    await LoadWeatherAsync();
                }
                finally
                {
                    WeatherTimer.Start();
                }
            };

            await LoadWeatherAsync();
            WeatherTimer.Start();
        }

        // INTERNET PING
        private async Task LoadPingAsync()
        {
            try
            {
                using Ping ping = new Ping();

                PingReply reply = await ping.SendPingAsync(
                    "1.1.1.1",
                    3000
                );

                if (reply.Status == IPStatus.Success)
                {
                    PingValue.Text = $"{reply.RoundtripTime} ms";
                }
                else
                {
                    PingValue.Text = "Timed Out";
                }
            }
            catch (Exception ex)
            {
                PingValue.Text = "Unavailable";
                Debug.WriteLine(ex.Message);
            }
        }

        private async Task StartPingMonitoringAsync()
        {
            PingTimer = new System.Windows.Forms.Timer
            {
                Interval = 500
            };

            PingTimer.Tick += async (s, e) =>
            {
                PingTimer.Stop();

                try
                {
                    await LoadPingAsync();
                }
                finally
                {
                    PingTimer.Start();
                }
            };

            await LoadPingAsync();
            PingTimer.Start();
        }

        // CPU AND RAM
        private void startMonitoring()
        {
            cpuCounter.NextValue();

            UpdateTimer = new System.Windows.Forms.Timer
            {
                Interval = 1000
            };

            UpdateTimer.Tick += (s, e) =>
            {
                UpdateCpuUsage();
                loadRam();
            };

            UpdateTimer.Start();
        }

        private int GetCpuUsage()
        {
            return (int)cpuCounter.NextValue();
        }

        private void UpdateCpuUsage()
        {
            int cpuUsage = Math.Clamp(GetCpuUsage(), 0, 100);

            CpuValue.Text = $"{cpuUsage}%";
            CpuBar.Value = cpuUsage;
        }

        private void loadRam()
        {
            ComputerInfo info = new ComputerInfo();

            ulong totalRam = info.TotalPhysicalMemory;
            ulong availableRam = info.AvailablePhysicalMemory;

            if (totalRam == 0)
                return;

            double usedPercentage =
                ((double)(totalRam - availableRam) / totalRam) * 100;

            int ramUsage = Math.Clamp((int)usedPercentage, 0, 100);

            RamValue.Text = $"{usedPercentage:0.0}%";
            RamBar.Value = ramUsage;
        }
    }
}
