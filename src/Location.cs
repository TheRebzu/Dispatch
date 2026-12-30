using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Radio
{
    string zone = "";
    Button zoneButton;

    static string ParseZone(string payload, long now)
    {
        var match = Regex.Match(payload, @"\ALS1\|(\d{10})\|([\p{L}0-9 .&'’()-]{2,60})\|\n\z");
        if (!match.Success) return "";
        long age = now - long.Parse(match.Groups[1].Value);
        string name = match.Groups[2].Value.Trim();
        if (age < 0 || age > 2 || !name.Any(char.IsLetter)) return "";
        return name;
    }

    static string ReadZone(IntPtr target)
    {
        return ReadBridge(target,@"Dispatch\zone",ParseZone);
    }

    static string ReadBridge(IntPtr target,string filename,Func<string,long,string> parse)
    {
        if (target == IntPtr.Zero || Environment.GetCommandLineArgs().Contains("--test") || !IsGame(target)) return "";
        try
        {
            uint pid;
            GetWindowThreadProcessId(target, out pid);
            using (var process = Process.GetProcessById((int)pid))
            {
                string root = Path.GetDirectoryName(process.MainModule.FileName);
                string file = Path.Combine(root, "moonloader", filename);
                DateTime modified = File.GetLastWriteTimeUtc(file);
                if (modified < process.StartTime.ToUniversalTime() || modified > DateTime.UtcNow) return "";
                using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (stream.Length > 256) return "";
                    using (var reader = new BinaryReader(stream))
                    {
                        byte[] bytes = reader.ReadBytes(257);
                        string line;
                        try { line = new UTF8Encoding(false, true).GetString(bytes); }
                        catch (DecoderFallbackException) { line = Encoding.GetEncoding(1252).GetString(bytes); }
                        long now = (long)(DateTime.UtcNow - new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds;
                        return parse(line, now);
                    }
                }
            }
        }
        catch { return ""; }
    }

    void UseZone(string current)
    {
        zone = current;
        vars["zone"] = zone;
        zoneButton.Text = zone == "" ? "Quartier inconnu · Annoncer ma position" : zone + " · Annoncer ma position";
        zoneButton.ForeColor = zone == "" ? muted : accent;
    }

    void Position()
    {
        if (draft.Text != original && draft.TextLength > 0 && MessageBox.Show(this,
            "Remplacer ton brouillon par un appel de position ?", "Position", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        if (!Reload(game)) return;
        if (InScene) Navigate(2);
        query.Text = "p00";
        Filter();
        if (unit == "") Settings();
        else FocusSlot();
    }

    bool CheckZone(Row row, IntPtr target)
    {
        if (row == null || !row.template.Contains("[zone]") || zone == "") return true;
        string fresh = ReadZone(target);
        if (fresh == zone) return true;
        if (!Visible)
        {
            OpenMenu(target);
            Navigate(2);
            rows.SelectedIndex = data.FindIndex(r => r.id == row.id);
        }
        else
        {
            string previous = zone;
            UseZone(fresh);
            foreach (Row item in data) item.msg = Fill(item.template, vars);
            if (draft.Text == original) draft.Text = row.msg;
            else if (draft.Text.Contains(previous)) draft.Text = draft.Text.Replace(previous, "[zone]");
            original = row.msg;
            rows.Invalidate();
        }
        hint.Text = "Ton quartier a changé. Vérifie la phrase.";
        FocusSlot();
        return false;
    }
}
