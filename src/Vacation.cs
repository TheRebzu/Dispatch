using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

partial class Radio : Form, IMessageFilter
{
    static Dictionary<string, string> vars = new Dictionary<string, string>();
    static Regex slot = new Regex(@"\[([^\[\]]+)\]");
    static string FieldName(string key)
    {
        return personal.FirstOrDefault(k=>k.Equals(key,StringComparison.OrdinalIgnoreCase)) ?? key;
    }

    static string Fill(string text, Dictionary<string, string> values)
    {
        return slot.Replace(text, m =>
        {
            string x;
            string token=m.Groups[1].Value, key=FieldName(token);
            if(!values.TryGetValue(key,out x) || x.Length==0)return m.Value;
            return key!=token && token==token.ToUpperInvariant()?x.ToUpperInvariant():x;
        });
    }

    string original = "", unit = "", kind = "";
    bool resumeDraft;
    uint gamePid;
    TextBox call = new TextBox();
    Label unitInfo;
    Dictionary<string, Button> types = new Dictionary<string, Button>();
    static string Kind(string raw)
    {
        var m = Regex.Match(raw.Trim().ToUpperInvariant(), @"^\d*\s*[- ]?(ADAMS?|A|LINCOLN|L|GEORGE|G)\s*[- ]?\d*$");
        return m.Success ? m.Groups[1].Value.Substring(0, 1) : "";
    }

    void Settings()
    {
        if (!Visible)
            OpenMenu(IntPtr.Zero);
        call.Focus();
        call.SelectAll();
    }

    void Pick(string t)
    {
        if (t == kind && t != "")
        {
            Settings();
            return;
        }

        kind = t;
        call.Clear();
        ApplyUnit();
        call.Focus();
    }

    void ApplyUnit()
    {
        string raw = call.Text.Trim().ToUpperInvariant();
        if (raw.Any(char.IsLetter))
            kind = Kind(raw);
        var label = kind == "L" ? "LINCOLN" : kind == "A" ? "ADAM" : kind == "G" ? "GEORGE" : "";
        string next = Regex.IsMatch(raw, @"^\d+$") ? (kind == "" ? "" : label + " " + raw) : raw;
        if (!Regex.IsMatch(next, @"^[A-Z0-9 -]+$") || !next.Any(char.IsDigit))
            next = "";
        if (unit != next)
        {
            last = "";
            copied = DateTime.MinValue;
        }

        string oldUnit = unit;
        unit = next;
        vars.Clear();
        foreach(var pair in identity)if(pair.Key!="unité")vars[pair.Key]=pair.Value;
        vars["zone"] = zone;
        if (unit != "")
            vars["unité"] = unit;
        if (kind == "G" && unit != "")
            vars["george"] = unit;
        foreach (var pair in types)
        {
            pair.Value.BackColor = kind == pair.Key ? sel : panel;
            pair.Value.ForeColor = kind == pair.Key ? accent : muted;
        }

        unitInfo.Text = (unit == "" ? "Sans indicatif" : unit) + (kind == "G" ? " · Anti-gangs" : kind == "L" ? " · Solo" : kind == "A" ? " · Binôme" : "");
        foreach (var row in data)
            row.msg = Fill(row.template, vars);
        var cur = rows.SelectedItem as Row;
        if (cur != null)
        {
            if (original == draft.Text)
                draft.Text = cur.msg;
            else if (oldUnit != "" && cur.template.Contains("[unité]"))
                draft.Text = draft.Text.Replace(oldUnit, unit == "" ? "[unité]" : unit);
            else if (oldUnit != "" && cur.template.Contains("[george]"))
                draft.Text = draft.Text.Replace(oldUnit, kind == "G" && unit != "" ? unit : "[george]");
            else
                draft.Text = Fill(draft.Text, vars);
            original = cur.msg;
        }

        rows.Invalidate();
    }

    void FinishUnit()
    {
        if (call.Text.Trim() != "" && unit == "")
        {
            hint.Text = "Choisis le type et le numéro, ou saisis l’indicatif complet.";
            call.Focus();
            return;
        }

        if(!SaveCall())return;
        if (resumeDraft)
        {
            resumeDraft = false;
            FocusSlot();
            return;
        }

        if (page == 0 && query.Text == "" && draft.Text == original)
        {
            Suggest();
            Filter();
        }

        query.Focus();
        query.SelectAll();
    }

    void FocusSlot()
    {
        var hit = slot.Match(draft.Text);
        draft.Focus();
        if (hit.Success)
            draft.Select(hit.Index, hit.Length);
        else
            draft.Select(draft.TextLength, 0);
    }

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out uint id);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h, int id);
    static string file = Local("Phrases.txt");
    static string norm(string x)
    {
        return new string (x.ToLowerInvariant().Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    class Row
    {
        public string key, cat, msg, search, template, id;
        public override string ToString()
        {
            return (key == "-" ? "      " : "Alt " + key) + "    " + cat + "    ·    " + msg;
        }
    }
}
