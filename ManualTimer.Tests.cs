using System;
using System.Drawing;
using System.Windows.Forms;
using FlashTimers;
static class Tests
{
    static int count;
    static void Check(bool value, string label)
    {
        if (!value)
            throw new Exception(label);
        count++;
        Console.WriteLine("PASS: " + label);
    }
    static void Near(double a, double b, string label)
    {
        Check(Math.Abs(a - b) < 0.0001, label);
    }
    [STAThread]
    static int Main()
    {
        try
        {
            double now = 0;
            var clock = new ManualClock(delegate { return now; });
            clock.Toggle(300);
            Check(clock.Remaining == 300, "Starts five minutes");
            now = 0.1;
            Check(clock.Remaining == 300, "Partial seconds round up");
            clock.Toggle(300);
            Check(!clock.Active, "Second click undoes");
            clock.Toggle(250);
            Check(clock.Remaining == 250, "Third click restarts");
            now = 251;
            Check(clock.Remaining == 0, "Expires without negative countdown");
            Near(RoleRow.Adjust(300, false, false), 300, "Normal Flash");
            Near(RoleRow.Adjust(300, true, false), 30000.0 / 118, "Cosmic Insight");
            Near(RoleRow.Adjust(300, false, true), 30000.0 / 110, "Lucidity boots");
            Near(RoleRow.Adjust(300, true, true), 234.375, "Combined haste adds before dividing");
            Application.EnableVisualStyles();
            using (var form = new TimerWindow(delegate { return now; }, false))
            {
                form.Opacity = 0;
                form.ShowInTaskbar = false;
                form.TopMost = false;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-30000, -30000);
                form.Show();
                Check(form.Rows.Length == 5, "Five role rows");
                var top = form.Rows[0];
                Check(!top.Secondary.Enabled, "No secondary spell before selection");
                top.SpellSelector.SelectedIndex = 1;
                Check(top.Secondary.Enabled && top.Secondary.SpellName == "Ignite",
                      "Selecting Ignite enables timer");
                top.Cosmic.Checked = true;
                top.Boots.Checked = true;
                Near(top.Secondary.NextDuration, 140.625, "Haste also applies to secondary");
                top.Flash.PerformClick();
                Check(top.Flash.Clock.Active && !top.Secondary.Clock.Active,
                      "Independent timer buttons");
                top.Secondary.PerformClick();
                Check(top.Secondary.Clock.Active, "Secondary actual click starts");
                top.Secondary.PerformClick();
                Check(!top.Secondary.Clock.Active, "Secondary actual click undoes");
                top.Secondary.PerformClick();
                Check(top.Secondary.Clock.Active, "Secondary actual click restarts");
                Near(form.Rows[1].Flash.NextDuration, 300, "Each role has independent haste settings");
                top.Boots.Checked = false;
                Near(top.Flash.Clock.Duration, 234.375, "Checkbox does not rewrite an existing cast");
                Near(top.Flash.NextDuration, 30000.0 / 118, "Checkbox updates next cast");
                top.SpellSelector.SelectedIndex = 2;
                Check(!top.Secondary.Clock.Active && top.Flash.Clock.Active,
                      "Changing secondary resets only secondary");
                top.BaseSeconds.Value = 210;
                Near(top.Secondary.NextDuration, 21000.0 / 118,
                     "Editable base duration gets haste once");
                top.SpellSelector.SelectedIndex = 9;
                Check(top.Secondary.Recharge && top.BaseSeconds.Value == 90,
                      "Smite describes a charge recharge");
                top.SpellSelector.SelectedIndex = 0;
                Check(!top.Secondary.Enabled && !top.BaseSeconds.Enabled,
                      "Deselection disables secondary controls");
                foreach (var row in form.Rows)
                {
                    Check(form.ClientRectangle.Contains(row.Bounds), row.Role + " fits window");
                    foreach (Control control in row.Controls)
                        Check(row.ClientRectangle.Contains(control.Bounds),
                              row.Role + " " + control.GetType().Name + " fits row");
                }
                foreach (Control control in form.Controls)
                    if (control is Button && control.Text == "Reset all")
                        ((Button)control).PerformClick();
                foreach (var row in form.Rows)
                    Check(!row.Flash.Clock.Active && !row.Secondary.Clock.Active,
                          row.Role + " reset clears both timers");
                Check(top.Cosmic.Checked, "Reset keeps chosen rune settings");
            }
            Console.WriteLine("All " + count + " checks passed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}
