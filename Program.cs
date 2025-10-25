using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace My_Training_1
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new LogForm());
        }
    }

    public class LogForm : Form
    {
        private DataGridView grid;
        private TextBox eventTextBox;
        private Button logButton;
        private Button insertButton;
        private List<LogEntry> entries = new();
        private string logFile = "event_log.csv";

        public LogForm()
        {
            Text = "Event Log";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new System.Drawing.Size(1200, 1200);

            grid = new DataGridView
            {
                Location = new System.Drawing.Point(20, 60),
                ReadOnly = false, // Allow editing
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                Width = 1100,
                Height = 300,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            grid.CellEndEdit += Grid_CellEndEdit;
            grid.DataError += Grid_DataError; // Add DataError handler
            

            eventTextBox = new TextBox
            {
                Location = new System.Drawing.Point(20, 20),
                Width = 300,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            logButton = new Button
            {
                Text = "Log Event",
                Location = new System.Drawing.Point(340, 18),
                Width = 100,
                Height = 40,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            logButton.Click += LogButton_Click;

            insertButton = new Button
            {
                Text = "Insert Event",
                Location = new System.Drawing.Point(450, 18),
                Width = 120,
                Height = 40,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            insertButton.Click += InsertButton_Click;

            Controls.Add(grid);
            Controls.Add(eventTextBox);
            Controls.Add(logButton);
            Controls.Add(insertButton);

            LoadLog();
            UpdateGrid();
        }

        // Add this method to fix CS0103
        private void LoadLog()
        {
            if (File.Exists(logFile))
            {
                entries.Clear();
                foreach (var line in File.ReadAllLines(logFile))
                {
                    var parts = line.Split(',', 2);
                    if (parts.Length == 2 &&
                        DateTime.TryParse(parts[0], out var timestamp))
                    {
                        entries.Add(new LogEntry
                        {
                            Timestamp = timestamp,
                            Event = parts[1]
                        });
                    }
                }
            }
        }

        private void LogButton_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(eventTextBox.Text))
                {
                    MessageBox.Show("Event text cannot be empty.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                var entry = new LogEntry
                {
                    Timestamp = DateTime.Now,
                    Event = eventTextBox.Text
                };
                entries.Add(entry);
                SaveLog();
                UpdateGrid();
                eventTextBox.Text = "";

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error logging event: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InsertButton_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(eventTextBox.Text))
                {
                    MessageBox.Show("Event text cannot be empty.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                int index = grid.SelectedRows.Count > 0 ? grid.SelectedRows[0].Index : entries.Count;
                var entry = new LogEntry
                {
                    Timestamp = DateTime.Now,
                    Event = eventTextBox.Text
                };
                entries.Insert(index, entry);
                SaveLog();
                UpdateGrid();
                eventTextBox.Text = "";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error inserting event: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Grid_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                var row = grid.Rows[e.RowIndex];
                // Timestamp validation and improved error handling
                object timestampCell = row.Cells[0].Value;
                DateTime parsedTimestamp;

                if (timestampCell is string tsStr)
                {
                    if (!DateTime.TryParse(tsStr, out parsedTimestamp))
                    {
                        MessageBox.Show(
                            $"Invalid timestamp format: \"{tsStr}\".\n" +
                            "Please enter a valid date and time (e.g., 2025-09-20 14:30:00).",
                            "Timestamp Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        );
                        // Revert to previous value
                        row.Cells[0].Value = entries[e.RowIndex].Timestamp;
                        return;
                    }
                }
                else if (timestampCell is DateTime tsVal)
                {
                    parsedTimestamp = tsVal;
                }
                else
                {
                    MessageBox.Show(
                        "Timestamp value is not recognized. Please enter a valid date and time.",
                        "Timestamp Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    row.Cells[0].Value = entries[e.RowIndex].Timestamp;
                    return;
                }

                entries[e.RowIndex].Timestamp = parsedTimestamp;

                // Event text validation
                var eventText = row.Cells[1].Value?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(eventText))
                {
                    MessageBox.Show(
                        "Event text cannot be empty.",
                        "Input Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    row.Cells[1].Value = entries[e.RowIndex].Event;
                    return;
                }
                entries[e.RowIndex].Event = eventText;
                SaveLog();
            }
            catch (FormatException ex)
            {
                MessageBox.Show(
                    $"Timestamp format error: {ex.Message}",
                    "Format Exception",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Unexpected error while editing event: {ex.Message}",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // Add this method to handle DataError for timestamp editing
        private void Grid_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            if (e.ColumnIndex == 0) // Timestamp column
            {
                MessageBox.Show(
                    "Invalid timestamp format. Please enter a valid date and time (e.g., 2025-09-20 14:30:00).",
                    "Timestamp Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                e.ThrowException = false; // Suppress default error dialog
                // Optionally, revert to previous value
                if (e.RowIndex >= 0 && e.RowIndex < entries.Count)
                {
                    grid.Rows[e.RowIndex].Cells[0].Value = entries[e.RowIndex].Timestamp;
                }
            }
            else
            {
                // Handle other data errors if needed
                e.ThrowException = false;
            }
        }

        private void UpdateGrid()
        {
            grid.DataSource = null;
            grid.DataSource = new BindingSource { DataSource = entries };

           
        }

        private void SaveLog()
        {
            try
            {
                using (var writer = new StreamWriter(logFile, false))
                {
                    foreach (var entry in entries)
                    {
                        writer.WriteLine($"{entry.Timestamp},{entry.Event}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving log: {ex.Message}", "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public string Event { get; set; }
    }
}