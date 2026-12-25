// Manual estimates only. The timer never reads game or network state.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FlashTimers
{
    public sealed class ManualClock
    {
        readonly Func<double> now;
        double? started;
        public double Duration { get; private set; }
        public ManualClock(Func<double> time)
        {
            now = time;
        }
        public int Remaining
        {
            get {
                return started.HasValue
                           ? Math.Max(0, (int)Math.Ceiling(Duration - (now() - started.Value)))
                           : 0;
            }
        }
        public bool Active
        {
            get {
                return Remaining > 0;
            }
        }
        public void Toggle(double duration)
        {
            if (Active)
                Reset();
            else if (duration > 0)
            {
                started = now();
                Duration = duration;
            }
        }
        public void Reset()
        {
            started = null;
            Duration = 0;
        }
    }
    public sealed class SpellOption
    {
        public readonly string Name;
        public readonly int Seconds;
        public readonly bool Recharge;
        public SpellOption(string name, int seconds, bool recharge = false)
        {
            Name = name;
            Seconds = seconds;
            Recharge = recharge;
        }
        public override string ToString()
        {
            return Name;
        }
        public static SpellOption[] Choices()
        {
            return new[] {
                new SpellOption("Select spell...", 0), new SpellOption("Ignite", 180),
                new SpellOption("Teleport", 300),      new SpellOption("Unleashed Teleport", 240),
                new SpellOption("Heal", 240),          new SpellOption("Exhaust", 240),
                new SpellOption("Barrier", 180),       new SpellOption("Ghost", 240),
                new SpellOption("Cleanse", 240),       new SpellOption("Smite recharge", 90, true),
                new SpellOption("Custom", 300)
            };
        }
    }
    public static class Appearance
    {
        public static readonly Color Background = Color.FromArgb(15, 20, 29),
                                     Card = Color.FromArgb(26, 32, 43),
                                     Text = Color.FromArgb(237, 241, 247),
                                     Muted = Color.FromArgb(151, 165, 185),
                                     Gold = Color.FromArgb(249, 198, 84),
                                     Green = Color.FromArgb(114, 224, 185);
        public static string Time(double seconds)
        {
            int n = (int)Math.Ceiling(seconds);
            return string.Format("{0}:{1:00}", n / 60, n % 60);
        }
        public static Label Label(string text, int x, int y, int width, int height, float size = 9)
        {
            return new Label {
                Text = text,       Location = new Point(x, y),        Size = new Size(width, height),
                ForeColor = Muted, Font = new Font("Segoe UI", size), AutoEllipsis = true
            };
        }
    }
    public sealed class SpellButton : Button
    {
        public readonly ManualClock Clock;
        public string SpellName = "Flash";
        public double NextDuration = 300;
        public bool Recharge;
        readonly Font title = new Font("Segoe UI", 9, FontStyle.Bold),
                      large = new Font("Consolas", 19, FontStyle.Bold),
                      compact = new Font("Consolas", 16, FontStyle.Bold),
                      small = new Font("Segoe UI", 8);
        bool hovered;
        public SpellButton(Func<double> now)
        {
            Clock = new ManualClock(now);
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer,
                     true);
        }
        protected override void OnClick(EventArgs e)
        {
            if (Enabled)
                Clock.Toggle(NextDuration);
            Invalidate();
            base.OnClick(e);
        }
        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = DeviceDpi / 96f;
            g.Clear(hovered && Enabled ? Color.FromArgb(46, 55, 69) : Color.FromArgb(35, 43, 56));
            Color accent = !Enabled       ? Appearance.Muted
                           : Clock.Active ? Appearance.Gold
                                          : Appearance.Green;
            using (var pen = new Pen(Focused ? accent : Color.FromArgb(61, 72, 89)))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            bool tall = Height > 60 * s;
            if (tall)
                TextRenderer.DrawText(g, SpellName, title,
                                      new Rectangle(0, (int)(4 * s), Width, (int)(20 * s)),
                                      Appearance.Text, TextFormatFlags.HorizontalCenter);
            string value = !Enabled       ? "--"
                           : Clock.Active ? Appearance.Time(Clock.Remaining)
                           : Recharge     ? "CHARGE ?"
                                          : "READY";
            int y = (int)((tall ? 22 : 0) * s);
            TextRenderer.DrawText(g, value, tall ? large : compact,
                                  new Rectangle(0, y, Width, (int)((tall ? 29 : 26) * s)), accent,
                                  TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            string hint = !Enabled ? "Choose a spell"
                          : Clock.Active
                              ? "Click to undo"
                              : (Recharge ? "Recharge " : "Start ") + Appearance.Time(NextDuration);
            TextRenderer.DrawText(
                g, hint, small,
                new Rectangle(0, Height - (int)((tall ? 21 : 17) * s), Width, (int)(16 * s)),
                Appearance.Muted, TextFormatFlags.HorizontalCenter);
            if (Clock.Active && Clock.Duration > 0)
                using (var brush = new SolidBrush(accent)) g.FillRectangle(
                    brush, 1, Height - 3 * s,
                    (float)((Width - 2) * Math.Min(1, Clock.Remaining / Clock.Duration)), 2 * s);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                title.Dispose();
                large.Dispose();
                compact.Dispose();
                small.Dispose();
            }
            base.Dispose(disposing);
        }
    }
    public sealed class RoleRow : Panel
    {
        public readonly string Role;
        public readonly SpellButton Flash, Secondary;
        public readonly CheckBox Cosmic = new CheckBox(), Boots = new CheckBox();
        public readonly ComboBox SpellSelector = new ComboBox();
        public readonly NumericUpDown BaseSeconds = new NumericUpDown();
        readonly ToolTip tips = new ToolTip();
        public RoleRow(string role, Func<double> now)
        {
            Role = role;
            Size = new Size(438, 116);
            BackColor = Appearance.Card;
            var name = Appearance.Label(role.ToUpperInvariant(), 10, 9, 100, 24, 11);
            name.ForeColor = Appearance.Text;
            Controls.Add(name);
            Cosmic.Text = "Cosmic Insight";
            Cosmic.Location = new Point(118, 7);
            Cosmic.Size = new Size(142, 26);
            Cosmic.Font = new Font("Segoe UI", 9);
            Boots.Text = "Lucidity boots";
            Boots.Location = new Point(280, 7);
            Boots.Size = new Size(148, 26);
            Boots.Font = new Font("Segoe UI", 9);
            Cosmic.AccessibleName = role + " Cosmic Insight";
            Boots.AccessibleName = role + " Boots of Lucidity";
            tips.SetToolTip(Cosmic,
                            "Adds 18 summoner spell haste. Applies to both timers on their next start.");
            tips.SetToolTip(Boots, "Standard Ionian Boots of Lucidity: adds 10 summoner spell haste. " +
                                   "Applies on the next start.");
            Controls.Add(Cosmic);
            Controls.Add(Boots);
            Flash = new SpellButton(now) { Location = new Point(10, 37), Size = new Size(182, 71),
                                           AccessibleName = role + " Flash" };
            Controls.Add(Flash);
            SpellSelector.Location = new Point(208, 37);
            SpellSelector.Size = new Size(141, 25);
            SpellSelector.DropDownStyle = ComboBoxStyle.DropDownList;
            SpellSelector.DropDownWidth = 220;
            SpellSelector.Font = new Font("Segoe UI", 9);
            SpellSelector.AccessibleName = role + " secondary summoner spell";
            foreach (var option in SpellOption.Choices())
                SpellSelector.Items.Add(option);
            Controls.Add(SpellSelector);
            BaseSeconds.Location = new Point(356, 37);
            BaseSeconds.Size = new Size(59, 25);
            BaseSeconds.Minimum = 1;
            BaseSeconds.Maximum = 1800;
            BaseSeconds.Value = 300;
            BaseSeconds.Font = new Font("Segoe UI", 9);
            BaseSeconds.AccessibleName = role + " secondary base cooldown seconds";
            tips.SetToolTip(
                BaseSeconds,
                "Base cooldown in seconds, before Cosmic Insight or Lucidity boots. Edit for " +
                    "Teleport level/quest differences or a custom spell.");
            Controls.Add(BaseSeconds);
            Controls.Add(Appearance.Label("s", 418, 40, 15, 20));
            Secondary = new SpellButton(now) { Location = new Point(208, 65), Size = new Size(220, 43),
                                               AccessibleName = role + " secondary timer",
                                               Enabled = false, NextDuration = 0 };
            Controls.Add(Secondary);
            SpellSelector.SelectedIndexChanged += delegate
            {
                var selected = (SpellOption)SpellSelector.SelectedItem;
                Secondary.Clock.Reset();
                Secondary.SpellName = selected.Name;
                Secondary.Recharge = selected.Recharge;
                BaseSeconds.Value = Math.Max(1, selected.Seconds);
                BaseSeconds.Enabled = selected.Seconds > 0;
                Secondary.Enabled = selected.Seconds > 0;
                UpdateDurations();
            };
            BaseSeconds.ValueChanged += delegate
            {
                UpdateDurations();
            };
            Cosmic.CheckedChanged += delegate
            {
                UpdateDurations();
            };
            Boots.CheckedChanged += delegate
            {
                UpdateDurations();
            };
            SpellSelector.SelectedIndex = 0;
            tips.SetToolTip(
                Secondary,
                "Click to start; click again to undo. Smite tracks one recharge, not available " +
                    "charges. For Teleport, click on arrival.");
        }
        public static double Adjust(double seconds, bool cosmic, bool boots)
        {
            return seconds * 100 / (100 + (cosmic ? 18 : 0) + (boots ? 10 : 0));
        }
        public void UpdateDurations()
        {
            Flash.NextDuration = Adjust(300, Cosmic.Checked, Boots.Checked);
            Secondary.NextDuration =
                Secondary.Enabled ? Adjust((double)BaseSeconds.Value, Cosmic.Checked, Boots.Checked) : 0;
            Flash.Invalidate();
            Secondary.Invalidate();
        }
        public void ResetTimers()
        {
            Flash.Clock.Reset();
            Secondary.Clock.Reset();
            Flash.Invalidate();
            Secondary.Invalidate();
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                tips.Dispose();
            base.Dispose(disposing);
        }
    }
    public sealed class TimerWindow : Form
    {
        public readonly RoleRow[] Rows = new RoleRow[5];
        readonly Timer ticker = new Timer();
        readonly CheckBox onTop = new CheckBox();
        readonly string preferences;
        public TimerWindow(Func<double> now, bool savePreferences)
        {
            preferences = savePreferences
                              ? Path.Combine(Environment.GetFolderPath(
                                                 Environment.SpecialFolder.LocalApplicationData),
                                             "ManualFlashTimer", "window.txt")
                              : null;
            Text = "Flash Timer - Manual";
            Font = new Font("Segoe UI", 10);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(470, 773);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Appearance.Background;
            ForeColor = Appearance.Text;
            StartPosition = FormStartPosition.CenterScreen;
            var title = Appearance.Label("FLASH + SUMMONERS", 16, 14, 438, 30, 18);
            title.ForeColor = Appearance.Text;
            Controls.Add(title);
            Controls.Add(Appearance.Label("Manual timers  /  No game connection", 17, 47, 438, 22));
            string[] roles = { "Top", "Jungle", "Mid", "Bottom", "Support" };
            for (int i = 0; i < roles.Length; i++)
            {
                Rows[i] =
                    new RoleRow(roles[i], now) { Location = new Point(16, 76 + i * 124), TabIndex = i };
                Controls.Add(Rows[i]);
            }
            onTop.Text = "Stay on top";
            onTop.Location = new Point(17, 702);
            onTop.Size = new Size(140, 27);
            onTop.Checked = true;
            onTop.CheckedChanged += delegate
            {
                TopMost = onTop.Checked;
            };
            Controls.Add(onTop);
            var reset = new Button { Text = "Reset all", Location = new Point(351, 700),
                                     Size = new Size(103, 29), FlatStyle = FlatStyle.Flat,
                                     BackColor = Appearance.Card };
            reset.FlatAppearance.BorderColor = Color.FromArgb(65, 76, 94);
            reset.Click += delegate
            {
                foreach (var row in Rows)
                    row.ResetTimers();
            };
            Controls.Add(reset);
            Controls.Add(Appearance.Label(
                "Click to start / click again to undo. Seconds box = base cooldown.\nCheckbox " +
                    "changes apply to the next start, not running timers.",
                17, 737, 438, 32, 8));
            LoadPreferences();
            TopMost = onTop.Checked;
            ticker.Interval = 100;
            ticker.Tick += delegate
            {
                foreach (var row in Rows)
                {
                    row.Flash.Invalidate();
                    row.Secondary.Invalidate();
                }
            };
            ticker.Start();
        }
        void LoadPreferences()
        {
            if (preferences == null || !File.Exists(preferences))
                return;
            try
            {
                string[] p = File.ReadAllLines(preferences);
                int x, y;
                bool pinned;
                if (p.Length >= 3 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y) &&
                    bool.TryParse(p[2], out pinned))
                {
                    onTop.Checked = pinned;
                    foreach (var screen in Screen.AllScreens)
                        if (screen.WorkingArea.Contains(new Rectangle(x, y, Width, Height)))
                        {
                            StartPosition = FormStartPosition.Manual;
                            Location = new Point(x, y);
                            break;
                        }
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (preferences != null)
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(preferences));
                    Point p = WindowState == FormWindowState.Normal ? Location : RestoreBounds.Location;
                    File.WriteAllLines(
                        preferences, new[] { p.X.ToString(), p.Y.ToString(), onTop.Checked.ToString() });
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            base.OnFormClosed(e);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ticker.Dispose();
            base.Dispose(disposing);
        }
    }
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Stopwatch elapsed = Stopwatch.StartNew();
            Application.Run(new TimerWindow(delegate { return elapsed.Elapsed.TotalSeconds; }, true));
        }
    }
}
