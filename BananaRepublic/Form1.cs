using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Principal;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Text.RegularExpressions;

namespace BananaRepublic
{
    // Define the structure of the JSON data
    public class DnsCitizen
    {
        public string domain { get; set; }
        public string ip { get; set; }
    }

    public partial class Form1 : Form
    {
        // UI Controls
        private TextBox txtUrl;
        private RichTextBox rtbLogs;
        private Button btnStart;

        // Settings
        private const string AppName = "BananaRepublic";
        private const string HostsPath = @"C:\Windows\System32\drivers\etc\hosts";
        private const string DefaultUrl = "https://svr.li/banana";
        private const int TimeOutSeconds = 10;
        private readonly string LogFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "republic_log.txt");

        public Form1()
        {
            InitializeComponent();
            InitializeCustomUI();
        }

        private void InitializeCustomUI()
        {
            this.Text = $"{AppName} - DNS Governor";
            this.Size = new Size(550, 500);
            this.Icon = SystemIcons.Shield;
            this.BackColor = Color.FromArgb(245, 245, 220); // Beige/Canvas background

            Label lblUrl = new Label()
            {
                Text = "Foreign Intelligence Source (JSON URL):",
                Location = new Point(12, 15),
                AutoSize = true,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            txtUrl = new TextBox()
            {
                Text = DefaultUrl,
                Location = new Point(12, 35),
                Width = 380,
                Font = new Font("Segoe UI", 9)
            };

            btnStart = new Button()
            {
                Text = "Enact Policy",
                Location = new Point(400, 33),
                Width = 120,
                Height = 25,
                BackColor = Color.Gold,
                FlatStyle = FlatStyle.Flat
            };
            btnStart.Click += async (s, e) => await ProcessHostsUpdate();

            rtbLogs = new RichTextBox()
            {
                Location = new Point(12, 80),
                Width = 510,
                Height = 360,
                ReadOnly = true,
                BackColor = Color.FromArgb(40, 40, 40), // Dark Grey
                ForeColor = Color.LightGreen,         // Terminal Green
                Font = new Font("Consolas", 9f)
            };

            this.Controls.Add(lblUrl);
            this.Controls.Add(txtUrl);
            this.Controls.Add(btnStart);
            this.Controls.Add(rtbLogs);
        }

        private async Task ProcessHostsUpdate()
        {
            btnStart.Enabled = false;
            rtbLogs.Clear();
            Log($"Initializing {AppName} Protocol...");

            if (!IsAdministrator())
            {
                Log("Error: Presidential Authority missing.");
                var result = MessageBox.Show(
                    "You need Presidential Authority (Admin Rights) to modify the Republic's borders.\n\nSeize power now?",
                    "Authority Required",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.Yes) RestartAsAdmin();

                btnStart.Enabled = true;
                return;
            }

            try
            {
                string url = txtUrl.Text;
                Log($"Establishing diplomatic link: {url}");

                List<DnsCitizen> citizens = await FetchRecordsAsync(url);

                if (citizens == null || citizens.Count == 0)
                {
                    Log("Diplomatic pouch is empty (No records found).");
                    return;
                }

                Log($"Received {citizens.Count} visa applications from source.");
                ApplyHostsChanges(citizens);
            }
            catch (Exception ex)
            {
                Log($"COUP DETECTED: {ex.Message}");
                MessageBox.Show(ex.Message, "State of Emergency", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnStart.Enabled = true;
                Log("Governance session concluded.");
            }
        }

        private async Task<List<DnsCitizen>> FetchRecordsAsync(string url)
        {
            using (HttpClient client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(TimeOutSeconds);
                try
                {
                    string json = await client.GetStringAsync(url);
                    Log("Intelligence received. Decoding...");

                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    return JsonSerializer.Deserialize<List<DnsCitizen>>(json, options);
                }
                catch (TaskCanceledException)
                {
                    Log($"Error: Embargo detected (Timeout).");
                    throw new Exception("Connection timed out.");
                }
                catch (JsonException jEx)
                {
                    Log($"Error: Corrupt Propaganda (Invalid JSON). {jEx.Message}");
                    throw;
                }
            }
        }

        private void ApplyHostsChanges(List<DnsCitizen> newCitizens)
        {
            if (!File.Exists(HostsPath))
            {
                Log("Critical: National Registry (Hosts file) missing.");
                return;
            }

            // 1. Manage Read-Only Attribute
            FileAttributes originalAttributes = File.GetAttributes(HostsPath);
            bool wasReadOnly = (originalAttributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly;

            if (wasReadOnly)
            {
                Log("Registry locked. Suspending bureaucracy temporarily...");
                File.SetAttributes(HostsPath, originalAttributes & ~FileAttributes.ReadOnly);
            }

            try
            {
                // 2. Create Backup
                File.Copy(HostsPath, HostsPath + ".bak", true);
                Log($"Constitution backed up to .bak file.");

                // 3. Read All Lines
                var allLines = File.ReadAllLines(HostsPath).ToList();
                var newOutputLines = new List<string>();

                // Track which domains we have handled so we know which new ones to append later
                HashSet<string> handledDomains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                bool fileChanged = false;

                // 4. Scan Existing Lines (Update or Keep)
                foreach (var line in allLines)
                {
                    // Ignore comments and empty lines
                    if (string.IsNullOrWhiteSpace(line) || line.Trim().StartsWith("#"))
                    {
                        newOutputLines.Add(line);
                        continue;
                    }

                    // Try to match this line to one of our target domains
                    bool lineWasUpdated = false;

                    // Split line by whitespace to find IP and Domains
                    var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

                    if (parts.Length >= 2)
                    {
                        // Check if any part of this line is a domain we want to control
                        foreach (var citizen in newCitizens)
                        {
                            // We look for exact match in the line parts (ignoring the first part which is IP)
                            // This handles "127.0.0.1 localhost otherdomain" scenarios gracefully
                            if (parts.Skip(1).Any(p => p.Equals(citizen.domain, StringComparison.OrdinalIgnoreCase)))
                            {
                                // FOUND A MATCH!
                                handledDomains.Add(citizen.domain);

                                string currentIp = parts[0];

                                if (currentIp != citizen.ip)
                                {
                                    // IP Changed - AMENDMENT
                                    Log($"AMENDMENT: {citizen.domain} moved from {currentIp} to {citizen.ip}");
                                    newOutputLines.Add($"{citizen.ip} {citizen.domain}");
                                    fileChanged = true;
                                    lineWasUpdated = true;
                                }
                                else
                                {
                                    // IP Same - STATUS QUO
                                    Log($"Status Quo: {citizen.domain} is correct ({citizen.ip}).");
                                    // Keep the original line to preserve comments/formatting if possible, 
                                    // or rewrite it to be clean. Let's rewrite for cleanliness.
                                    newOutputLines.Add($"{citizen.ip} {citizen.domain}");
                                    lineWasUpdated = true;
                                }
                                break; // Move to next line in file
                            }
                        }
                    }

                    // If this line wasn't one of our targets, keep it as is
                    if (!lineWasUpdated)
                    {
                        newOutputLines.Add(line);
                    }
                }

                // 5. Add Brand New Records
                foreach (var citizen in newCitizens)
                {
                    if (!handledDomains.Contains(citizen.domain))
                    {
                        Log($"NEW DECREE: Granting citizenship to {citizen.domain} -> {citizen.ip}");
                        newOutputLines.Add($"{citizen.ip} {citizen.domain}");
                        fileChanged = true;
                    }
                }

                // 6. Write Changes
                if (fileChanged)
                {
                    // Add a timestamp footer if we are making changes
                    newOutputLines.Add($"# Updated by {AppName} on {DateTime.Now}");

                    File.WriteAllLines(HostsPath, newOutputLines);
                    Log("Registry rewriting complete.");
                    FlushDNS();
                }
                else
                {
                    Log("No amendments necessary. The Republic is stable.");
                }
            }
            finally
            {
                // 7. Restore Read-Only
                if (wasReadOnly)
                {
                    File.SetAttributes(HostsPath, File.GetAttributes(HostsPath) | FileAttributes.ReadOnly);
                    Log("Bureaucracy restored (Read-Only applied).");
                }
            }
        }

        private void FlushDNS()
        {
            Log("Broadcasting new laws (Flushing DNS)...");
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("ipconfig", "/flushdns")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                Process.Start(psi);
                Log("Broadcast complete.");
            }
            catch (Exception ex)
            {
                Log($"Warning: Broadcast tower failure. {ex.Message}");
            }
        }

        private void Log(string message)
        {
            if (rtbLogs.InvokeRequired)
            {
                rtbLogs.Invoke(new Action<string>(Log), message);
                return;
            }

            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            string formattedMsg = $"[{timestamp}] {message}";

            rtbLogs.AppendText(formattedMsg + Environment.NewLine);
            rtbLogs.ScrollToCaret();

            try
            {
                File.AppendAllText(LogFilePath, formattedMsg + Environment.NewLine);
            }
            catch { }
        }

        private bool IsAdministrator()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        private void RestartAsAdmin()
        {
            var proc = new ProcessStartInfo
            {
                UseShellExecute = true,
                WorkingDirectory = Environment.CurrentDirectory,
                FileName = Application.ExecutablePath,
                Verb = "runas"
            };

            try
            {
                Process.Start(proc);
                Application.Exit();
            }
            catch
            {
                Log("Presidential Inauguration cancelled.");
            }
        }
    }
}