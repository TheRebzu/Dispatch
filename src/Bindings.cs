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

partial class Radio
{
    static readonly string[] Mods =
    {
        "Alt",
        "Ctrl",
        "Alt + Maj",
        "Ctrl + Maj",
        "Touche seule",
        "Maj",
        "Ctrl + Alt",
        "Ctrl + Alt + Maj"
    };
    static readonly uint[] Masks =
    {
        1,
        2,
        5,
        6,
        0, 4, 3, 7
    };
    static readonly string[] Choices =
    {
        "Ouvrir puis coller",
        "Coller dans le chat ouvert",
        "Copier uniquement",
        "Ouvrir, coller et envoyer"
    };
    class Entry
    {
        public string id = "b" + Guid.NewGuid().ToString("N");
        public int action = -1;
        public int mod;
        public string key;
        public bool enabled = true;
        public string text = "", scene = "", alternate = "";
        public string Label
        {
            get
            {
                return mod == 4 ? key : Mods[mod] + " + " + key;
            }
        }
    }

    class Options
    {
        public int mode = 0, delay = 160, gap = 1000;
        public string chatKey = "F6";
        public List<Entry> entries = Enumerable.Range(1, 9).Select(i => new Entry { id = i.ToString(), key = i.ToString() }).ToList();
        public string[] Lines()
        {
            return new[]
            {
                mode + "|" + delay + "|" + chatKey + "|" + gap
            }.Concat(entries.Select(a => (a.enabled ? "1" : "0") + "|" + a.mod + "|" + a.key + "|" + a.text.Replace("\r","").Replace("\n",@"\n") + "|" + a.action + "|" + a.id + (a.scene == "" && a.alternate == "" ? "" : "|" + a.scene + "|" + a.alternate.Replace("\r","").Replace("\n",@"\n")))).ToArray();
        }

        public static Options Parse(string[] lines)
        {
            if (lines.Length == 0)
                throw new Exception("Le profil est vide.");
            var o = new Options();
            var header = lines[0].Split('|');
            o.mode = int.Parse(header[0]);
            o.delay = int.Parse(header[1]);
            if (header.Length == 4) o.gap = int.Parse(header[3]);
            if (o.gap < 1000 || o.gap > 30000) throw new Exception("Intervalle invalide.");
            if (header.Length >= 3) o.chatKey = header[2];
            if (header.Length > 4 || (o.chatKey != "T" && o.chatKey != "F6"))
                throw new Exception("Choisis T ou F6 pour le chat.");
            if (o.mode < 0 || o.mode > 3 || o.delay < 60 || o.delay > 1000)
                throw new Exception("Mode ou délai incorrect.");
            var used = new HashSet<string>
            {
                "Alt + L",
                "Ctrl + Maj + L",
                "Alt + F4",
                "Ctrl + V",
                "Ctrl + Maj + V",
                "Alt + Maj + F4"
            };
            o.entries.Clear();
            var ids = new HashSet<string>();
            for (int i = 0; i < lines.Length - 1; i++)
            {
                var s = lines[i + 1].Split('|');
                if ((s.Length < 4 || s.Length > 8) || !KeyNames.Contains(s[2]) || !(s[0] == "0" || s[0] == "1"))
                    throw new Exception("Raccourci incorrect à la ligne " + (i + 1));
                var a = new Entry();
                if (s.Length >= 7)
                {
                    if (s[6] != "" && !stages.Any(t => t.code == s[6])) throw new Exception("Étape inconnue.");
                    a.scene = s[6];
                    if (s.Length == 8) a.alternate = Clean(s[7].Replace(@"\n",Environment.NewLine));
                }
                if (s.Length >= 6) a.id = s[5];
                else if (i < 9) a.id = (i + 1).ToString();
                if (!Regex.IsMatch(a.id, @"^([1-9]|[a-z][0-9]{2}|b[a-f0-9]{32})$") || !ids.Add(a.id))
                    throw new Exception("Identifiant invalide à la ligne " + (i + 1));
                o.entries.Add(a);
                a.enabled = s[0] == "1";
                a.mod = int.Parse(s[1]);
                a.key = s[2];
                a.text = Clean(s[3].Replace(@"\n",Environment.NewLine));
                if (a.id.Length > 1 && a.text.Length == 0)
                    throw new Exception("Phrase vide à la ligne " + (i + 1));
                a.action = s.Length == 4 ? -1 : int.Parse(s[4]);
                if (a.action < -1 || a.action > 3)
                    throw new Exception("Action incorrecte à la ligne " + (i + 1));
                if (a.mod < 0 || a.mod >= Mods.Length)
                    throw new Exception("Modificateur invalide.");
                if (a.enabled && a.mod == 4 && a.key == o.chatKey)
                    throw new Exception(o.chatKey + " ouvre le chat. Change la touche du raccourci ou celle du chat.");
                if (a.enabled && a.mod == 4 && VK(a.key) == 13)
                    throw new Exception("Entrée sert à valider le chat. Ajoute un modificateur.");
                if (a.enabled && !used.Add(a.Label))
                    throw new Exception("Combinaison réservée ou en double : " + a.Label);
            }

            return o;
        }

        public void Save(string dest)
        {
            var tmp = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllLines(tmp, Lines(), new UTF8Encoding(true));
            if (File.Exists(dest))
                File.Replace(tmp, dest, null);
            else
                File.Move(tmp, dest);
        }
    }

    static Options opt = new Options();
    static readonly string[] ShortAction =
    {
        "Ouvrir + coller",
        "Chat ouvert",
        "Copier",
        "Envoyer"
    };
    static int ActionFor(Row row)
    {
        if(row!=null && row.id!=null && row.id.StartsWith("lookup"))return 0;
        if (row == null || row.key == "-")
            return opt.mode;
        int action = opt.entries[int.Parse(row.key) - 1].action;
        return action < 0 ? opt.mode : action;
    }

    static string Clean(string src)
    {
        string t = src.Trim();
        if (t == "")
            return "";
        bool end = t.EndsWith("~") || t.EndsWith("{ENTER}", StringComparison.OrdinalIgnoreCase);
        if (end)
            t = Regex.Replace(t, @"(~|\{ENTER\})$", "", RegexOptions.IgnoreCase);
        if (t.StartsWith("t/", StringComparison.OrdinalIgnoreCase) || (end && t.StartsWith("t", StringComparison.OrdinalIgnoreCase)))
            t = t.Substring(1);
        if (t.Trim() == "" || t.Length > DraftLimit || t.Any(c => char.IsControl(c) && c!='\r' && c!='\n') || Regex.IsMatch(t, @"[~|{}]"))
            throw new Exception("Texte limité à 2 048 caractères. Caractères interdits : ~ | { }.");
        return t.Trim();
    }

    static void LoadBinds()
    {
        opt = new Options();
        if (!File.Exists(Local("Binds.ini")))
            return;
        try
        {
            opt = Options.Parse(File.ReadAllLines(Local("Binds.ini")));
        }
        catch (Exception e)
        {
            opt.mode = 2;
            MessageBox.Show("Profil illisible. Mode copie seule.\n" + e.Message);
        }
    }

    static string Badge(Row r)
    {
        if (r.key == "-")
            return Regex.IsMatch(r.id, "^[a-z][0-9]{2}$") ? r.id.ToUpperInvariant() : "RP";
        var a = opt.entries[int.Parse(r.key) - 1];
        return a.enabled ? (a.mod == 4 ? "" : Mods[a.mod] + " + ") + DisplayKey(a.key) : "Inactif";
    }

    Button copyBtn;
}
