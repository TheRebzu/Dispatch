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
    readonly string[] pages =
    {
        "Suggestions",
        "Favoris",
        "Toutes les phrases",
        "Radio",
        "Contrôle routier",
        "Anti-gangs",
        "Droits",
        "Interpellation",
        "Enquête",
        "Urgences",
        "Actions RP",
        "Raccourcis"
    };
    int page = 0;
    bool Group(Row r)
    {
        switch (page)
        {
            case 1:
                return stars.Contains(r.id);
            case 3:
                return r.msg.StartsWith("/r ");
            case 4:
                return Regex.IsMatch(r.cat, "Route|Contrôle|Poursuite");
            case 5:
                return Regex.IsMatch(r.cat, "^Anti-?gangs?\\b", RegexOptions.IgnoreCase);
            case 6:
                return r.cat.StartsWith("Droits");
            case 7:
                return Regex.IsMatch(r.cat, "Interpellation|Intervention|Transport");
            case 8:
                return Regex.IsMatch(r.cat, "Enquête|Audition|Plainte|Scellés");
            case 9:
                return Regex.IsMatch(r.cat, "Secours|Urgence|Périmètre|Appui");
            case 10:
                return r.msg.StartsWith("/me ");
            case 11:
                return r.key != "-";
            default:
                return true;
        }
    }

    static Color bg = Color.FromArgb(17, 26, 39), panel = Color.FromArgb(25, 38, 55), accent = Color.FromArgb(107, 224, 205), muted = Color.FromArgb(177, 194, 214), sel = Color.FromArgb(34, 65, 84);
    Font small = new Font("Segoe UI", 9), bold = new Font("Segoe UI", 10, FontStyle.Bold);
    Label context, heading, count, empty, localNote;
    Button fav;
    List<Button> nav = new List<Button>();
    Label Caption(string t, int x, int y, int w, int h, Color c, Font f)
    {
        var l = new Label
        {
            Text = t,
            ForeColor = c,
            Font = f,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseMnemonic = false
        };
        Add(l, x, y, w, h);
        return l;
    }

    Button Btn(string t, int x, int y, int w, int h, Action action)
    {
        var b = new Button
        {
            Text = t,
            BackColor = panel,
            ForeColor = ForeColor,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            TabStop = false,
            Font = small
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(46, 85, 103);
        b.Click += (s, e) => action();
        Add(b, x, y, w, h);
        return b;
    }

    void Navigate(int n)
    {
        if (n == 4 || n == 5)
        {
            sceneBox.SelectedItem = pages[n];
            stepBox.SelectedIndex = 0;
            query.Clear();
            Filter();
            query.Focus();
            return;
        }
        sceneBox.SelectedIndex = 0;
        page = n;
        query.Clear();
        Filter();
        query.Focus();
    }

    void Star()
    {
        var r = rows.SelectedItem as Row;
        if (r == null)
            return;
        if (!stars.Remove(r.id))
            stars.Add(r.id);
        try
        {
            File.WriteAllText(Local("Favoris.txt"), String.Join(" ", stars));
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message);
        }

        if (page == 1)
            Filter();
        else
        {
            rows.Invalidate();
            UpdateDraft();
        }
    }

    void UpdateDraft()
    {
        var r = rows.SelectedItem as Row;
        if(localNote!=null)localNote.Text=r==null?"":Advice(r);
        fav.Text = r != null && stars.Contains(r.id) ? "★  Favori" : "☆  Favori";
        try
        {
            int chunks = SplitChat(draft.Text).Length;
            count.Text = chunks>1 ? chunks+" messages" : draft.TextLength+" / 128";
        }
        catch { count.Text = "À vérifier"; }
        UpdateButton();
        count.ForeColor = draft.TextLength > 128 ? accent : muted;
        int missing = slot.Matches(draft.Text).Count;
        hint.Text = missing > 0 ? "Entrée   ·   " + missing + (missing == 1 ? " détail à préciser" : " détails à préciser") + "   ·   F2   Modifier" : "↑ ↓   Choisir      Tab   Modifier      Entrée   Valider      Échap   Fermer";
    }

    void Filter()
    {
        if (context == null)
            return;
        string[] terms = norm(query.Text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var list = data.Where(r => (terms.Length > 0 || Group(r)) && terms.All(t => r.search.Contains(t) || norm(r.msg).Contains(t))).ToList();
        if (InScene) list = SceneRows(list);
        else if (terms.Length > 0)
            list = list.OrderByDescending(r => r.id == norm(query.Text)).ToList();
        else if (page == 0)
        {
            var ids = (habit + " " + rec + " " + String.Join(" ", stars) + (compact?"":" c01 r02 r11 g01 d01 r23")).Split(' ');
            list = ids.Select(id => list.Find(r => r.id == id)).Where(r => r != null).Distinct().Take(12).ToList();
            if(compact)list=Simplify(list).Take(6).ToList();
        }

        heading.Text = (terms.Length > 0 ? "Recherche" : pages[page]) + "    ·    " + list.Count;
        context.Text = terms.Length > 0 ? "Dans toutes les phrases" : page == 0 ? why : "";
        if (InScene)
        {
            heading.Text = sceneBox.Text + "    ·    " + list.Count;
            context.Text = stepBox.Text + "      Ctrl + ← →   Changer d’étape";
        }
        for (int i = 0; i < nav.Count; i++)
        {
            nav[i].BackColor = !InScene && i == page ? sel : bg;
            nav[i].ForeColor = !InScene && i == page ? accent : muted;
        }

        rows.BeginUpdate();
        rows.Items.Clear();
        draft.Clear();
        original = "";
        rows.Items.AddRange(list.ToArray());
        if (list.Count > 0)
            rows.SelectedIndex = 0;
        rows.EndUpdate();
        empty.Visible = list.Count == 0;
        empty.Text = page == 1 && terms.Length == 0 ? "Aucun favori. Utilise Ctrl + D sur une phrase." : "Aucun résultat. Essaie un autre mot.";
        UpdateDraft();
    }

    void Draw(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= rows.Items.Count)
            return;
        Row r = (Row)rows.Items[e.Index];
        var b = e.Bounds;
        bool picked = (e.State & DrawItemState.Selected) != 0;
        using (var brush = new SolidBrush(picked ? sel : panel))
            e.Graphics.FillRectangle(brush, b);
        if (picked)
            using (var brush = new SolidBrush(accent))
                e.Graphics.FillRectangle(brush, b.Left, b.Top, 3, b.Height);
        var flags = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
        var code = Badge(r) + (r.key == "-" ? "" : "   /   " + ShortAction[ActionFor(r)]);
        TextRenderer.DrawText(e.Graphics, Channel(r),bold,new Rectangle(13,b.Top+13,87,26),accent,flags);
        TextRenderer.DrawText(e.Graphics, code + "     " + r.cat + (stars.Contains(r.id) ? "    ★" : ""), small, new Rectangle(103, b.Top + 4, b.Width - 116, 20), accent, flags);
        bool paired = r.key!="-" && opt.entries[int.Parse(r.key)-1].alternate!="";
        string prefix = paired ? (toggled.Contains(r.id) ? "B   " : "A   ") : "";
        TextRenderer.DrawText(e.Graphics, prefix+r.msg, Font, new Rectangle(103, b.Top + 24, b.Width - 116, 24), ForeColor, flags);
    }

    void Add(Control c, int x, int y, int w, int h)
    {
        if (y >= 80)
            y += 56;
        c.SetBounds(x, y, w, h);
        Controls.Add(c);
    }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return Opacity == 0;
        }
    }

    public Radio()
    {
        Text = "Dispatch";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font = new Font("Segoe UI", 10);
        BackColor = bg;
        ForeColor = Color.FromArgb(239, 245, 251);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(966, 694);
        TopMost = true;
        KeyPreview = true;
        Add(new PictureBox { Image = Icon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom }, 19, 10, 32, 32);
        Caption("Dispatch", 58, 9, 126, 34, accent, new Font("Segoe UI", 17, FontStyle.Bold));
        Caption("Alt + L en jeu", 22, 43, 165, 21, muted, small);
        for (int i = 0; i < pages.Length; i++)
        {
            int idx = i;
            var b = Btn("   " + pages[i], 12, 80 + i * 36, 174, 34, () => Navigate(idx));
            b.TextAlign = ContentAlignment.MiddleLeft;
            nav.Add(b);
        }

        Btn("Mes phrases avec l’IA", 12, 514, 174, 31, () => AskAi()).BackColor = Color.FromArgb(17, 119, 108);
        Btn("Réglages   F3", 12, 549, 174, 28, () => ShowSettings());
        Btn("Modifier les raccourcis", 12, 581, 174, 26, () => Configure());
        Btn("Modifier les phrases", 12, 611, 174, 26, () =>
        {
            CloseMenu();
            OpenText(file);
        });
        heading = Caption("", 205, 10, 260, 30, ForeColor, new Font("Segoe UI", 14, FontStyle.Bold));
        context = Caption("", 206, 41, 525, 24, muted, small);
        Btn("Mon profil   F9", 469, 11, 128, 31, () => EditIdentity());
        Btn("Actualiser   F5", 604, 11, 120, 31, () => RefreshContext());
        Btn("Fin de vacation", 735, 11, 210, 31, () =>
        {
            // The report still needs the call sign and the partner.
            if(!NewScene())MessageBox.Show("Rapport impossible à enregistrer. Les notes sont conservées.","Dispatch");
            try {SaveIdentity(new Dictionary<string,string>{{"unité",""},{"collègue",""},{"numéro UPS",""}});}
            catch(Exception ex){MessageBox.Show(ex.Message);return;}
            toggled.Clear();
            cameraDeclared=null;
            Pick("");
            last = "";
            Suggest();
            Navigate(smart ? 0 : 2);
        });
        types["L"] = Btn("Lincoln", 205, 76, 94, 34, () => Pick("L"));
        types["A"] = Btn("Adam", 305, 76, 88, 34, () => Pick("A"));
        types["G"] = Btn("George", 399, 76, 94, 34, () => Pick("G"));
        Caption("Indicatif", 506, 78, 100, 26, muted, small);
        Add(call, 603, 79, 117, 26);
        call.MaxLength = 18;
        call.TabStop = false;
        call.CharacterCasing = CharacterCasing.Upper;
        unitInfo = Caption("", 734, 77, 215, 30, accent, bold);
        call.TextChanged += (s, e) => ApplyUnit();
        ApplyUnit();
        BuildScenes();
        Caption("Chercher", 611, 82, 72, 24, muted, small);
        Add(query, 683, 82, 262, 28);
        query.TabIndex = 0;
        Add(rows, 205, 121, 740, 312);
        rows.IntegralHeight = false;
        rows.Height = 312;
        rows.DrawMode = DrawMode.OwnerDrawFixed;
        rows.ItemHeight = 52;
        rows.DrawItem += Draw;
        rows.BackColor = panel;
        rows.BorderStyle = BorderStyle.None;
        rows.TabStop = false;
        empty = Caption("", 222, 212, 690, 66, muted, Font);
        empty.BackColor = panel;
        empty.BringToFront();
        Caption("Ta phrase", 205, 445, 138, 26, accent, bold);
        count = Caption("", 351, 445, 124, 26, muted, small);
        zoneButton = Btn("Quartier inconnu · Annoncer ma position", 473, 442, 332, 31, Position);
        fav = Btn("☆  Favori", 817, 442, 128, 31, () => Star());
        draft.Multiline = true;
        draft.ScrollBars = ScrollBars.Vertical;
        draft.AcceptsReturn = true;
        draft.WordWrap = true;
        draft.MaxLength = 2048;
        draft.TabIndex = 1;
        draft.Font = new Font("Segoe UI", 11);
        Add(draft, 205, 481, 740, 72);
        foreach (var tb in new[]
        {
            draft,
            query,
            call
        }

        )
        {
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.BackColor = panel;
            tb.ForeColor = ForeColor;
        }

        localNote=Caption("",205,555,738,24,Color.FromArgb(249,202,127),small);
        Add(hint, 205, 580, 491, 37);
        hint.ForeColor = muted;
        hint.Font = small;
        hint.TextAlign = ContentAlignment.MiddleLeft;
        var copy = copyBtn = Btn("Copier et revenir au jeu", 699, 578, 246, 38, () => Copy(draft.Text));
        copy.BackColor = Color.FromArgb(17, 119, 108);
        copy.Font = bold;
        UpdateButton();
        query.TextChanged += (s, e) => Filter();
        draft.TextChanged += (s, e) => UpdateDraft();
        rows.SelectedIndexChanged += (s, e) =>
        {
            UpdateButton();
            if (rows.SelectedItem != null)
                draft.Text = original = ((Row)rows.SelectedItem).msg;
        };
        rows.DoubleClick += (s, e) => Copy(draft.Text);
        KeyDown += (s, e) =>
        {
            if (ActiveControl is ComboBox && ((ComboBox)ActiveControl).DroppedDown) return;
            if (InScene && e.Control && !draft.Focused && !call.Focused && (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right))
                stepBox.SelectedIndex = Math.Max(0, Math.Min(stepBox.Items.Count-1, stepBox.SelectedIndex + (e.KeyCode == Keys.Left ? -1 : 1)));
            else if (e.KeyCode == Keys.F3)
                ShowSettings();
            else if (e.Control && e.KeyCode == Keys.P)
                Settings();
            else if (call.Focused && e.KeyCode == Keys.Enter)
                FinishUnit();
            else if (e.Control && e.KeyCode == Keys.R)
                Navigate(3);
            else if (e.Control && e.KeyCode == Keys.G)
                Navigate(5);
            else if (e.Control && e.KeyCode == Keys.H)
                Navigate(6);
            else if (e.KeyCode == Keys.F2)
            {
                draft.Focus();
                FocusSlot();
            }
            else if (e.Control && e.KeyCode == Keys.D)
                Star();
            else if (e.Control && e.KeyCode == Keys.J)
                Position();
            else if (e.Control && e.KeyCode == Keys.F)
            {
                query.Focus();
                query.SelectAll();
            }
            else if (e.KeyCode == Keys.F9)EditIdentity();
            else if (e.KeyCode == Keys.F5)
                RefreshContext();
            else if (e.KeyCode == Keys.Escape)
                CloseMenu();
            else if (e.KeyCode == Keys.Enter && !e.Shift && !(ActiveControl is Button))
                Copy(draft.Text);
            else if ((e.KeyCode == Keys.Down || e.KeyCode == Keys.Up) && !draft.Focused && rows.Items.Count > 0)
                rows.SelectedIndex = Math.Max(0, Math.Min(rows.Items.Count - 1, rows.SelectedIndex + (e.KeyCode == Keys.Down ? 1 : -1)));
            else
                return;
            e.SuppressKeyPress = true;
        };
        FormClosing += (s, e) =>
        {
            if (!exit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                CloseMenu();
            }
        };
    }

    void RefreshContext()
    {
        if (draft.Text != original && !String.IsNullOrEmpty(draft.Text) && MessageBox.Show(this, "Remplacer ta phrase en cours ?", "Actualiser", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;
        if (Reload(game))
        {
            original = draft.Text;
            Suggest();
            ResumeScene();
        }
    }
}
