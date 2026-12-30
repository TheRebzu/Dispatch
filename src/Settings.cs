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
    bool configuring, busy;
    class PreviewForm : Form
    {
        protected override bool ShowWithoutActivation
        {
            get
            {
                return true;
            }
        }
    }

    void Configure(bool preview = false)
    {
        if (configuring || busy)
            return;
        configuring = true;
        Bind(false);
        try
        {
            var baseline = Read(false);
            var picked = rows.SelectedItem as Row;
            using (var form = preview ? (Form)new PreviewForm() : new Form())
            {
                form.Text = "Dispatch · Raccourcis";
                form.Icon = Icon;
                form.Font = Font;
                form.BackColor = bg;
                form.ForeColor = ForeColor;
                form.TopMost = true;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.StartPosition = FormStartPosition.CenterScreen;
                form.ClientSize = new Size(1084, 616);
                Action<Control, int, int, int, int> add = (c, x, y, w, h) =>
                {
                    c.SetBounds(x, y, w, h);
                    form.Controls.Add(c);
                };
                Action<string, int, int, int> title = (t, x, y, w) => add(new Label { Text = t, ForeColor = accent, Font = bold }, x, y, w, 24);
                Func<string[], ComboBox> combo = choices =>
                {
                    var c = SceneCombo("");
                    c.Items.AddRange(choices);
                    return c;
                };
                Func<string, int, int, int, Button> button = (t, x, y, w) =>
                {
                    var b = new Button
                    {
                        Text = t,
                        FlatStyle = FlatStyle.Flat,
                        BackColor = sel,
                        Font = small
                    };
                    b.FlatAppearance.BorderSize = 0;
                    add(b, x, y, w, 33);
                    return b;
                };
                title("Action par défaut", 20, 16, 260);
                title("Entre les étapes (ms)", 306, 16, 191);
                var mode = combo(Choices);
                add(mode, 20, 45, 268, 28);
                var delay = new NumericUpDown
                {
                    BackColor = panel, ForeColor = ForeColor, BorderStyle = BorderStyle.FixedSingle,
                    Minimum = 60,
                    Maximum = 1000,
                    Increment = 20
                };
                add(delay, 306, 45, 154, 28);
                title("Ouvrir le chat", 490, 16, 158);
                var opening = combo(new[] { "T", "F6" });
                add(opening, 490, 45, 136, 28);
                add(new Label { Text = "Échap interrompt une séquence.", ForeColor = muted, Font=small }, 834, 43, 230, 44);
                title("Intervalle des messages (ms)", 659, 16, 280);
                var gap = new NumericUpDown{BackColor=panel,ForeColor=ForeColor,BorderStyle=BorderStyle.FixedSingle,Minimum=1000,Maximum=30000,Increment=500,Value=1000};
                add(gap,659,45,158,28);
                var defaults = baseline.Where(r => r.key != "-").ToDictionary(r => r.id, r => r.template);
                var items = new List<Entry>();
                var removed = new Stack<Tuple<int, Entry>>();
                var filter = new TextBox { BackColor = panel, ForeColor = ForeColor, BorderStyle = BorderStyle.FixedSingle };
                var list = new ListBox { DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false, ItemHeight = 67, BorderStyle = BorderStyle.None, BackColor = panel, ForeColor = ForeColor };
                var tally = new Label { ForeColor = accent, Font = bold };
                add(tally, 20, 92, 147, 26);
                var addPair = button("+ Double", 168, 86, 112);
                addPair.BackColor = Color.Teal;
                var plus = button("+ Simple", 289, 86, 119);
                add(filter, 20, 126, 388, 27);
                filter.AccessibleName = "Rechercher un raccourci";
                add(list, 20, 163, 388, 336);
                var status = new Label { ForeColor = muted, Font = small };
                add(status, 20, 509, 390, 40);
                var enabled = new CheckBox { Text = "Actif", ForeColor = accent, Font = bold };
                add(enabled, 438, 91, 100, 25);
                var cycleBtn = button("Modèles", 545, 86, 132);
                var duplicate = button("Dupliquer", 687, 86, 120);
                var remove = button("Retirer", 817, 86, 105);
                var undo = button("Annuler retrait", 932, 86, 132);
                title("Combinaison", 438, 130, 300);
                var mod = combo(Mods);
                var key = combo(KeyNames);
                add(mod, 438, 156, 194, 28);
                add(key, 644, 156, 220, 28);
                key.MaxDropDownItems = 15;
                key.FormattingEnabled = true;
                key.Format += (sender, args) => args.Value = DisplayKey((string)args.ListItem);
                var record = button("Saisir les touches", 877, 152, 187);
                title("Action du raccourci", 438, 197, 270);
                var action = combo(new[] { "Par défaut", "Ouvrir + coller", "Coller (chat ouvert)", "Copier uniquement", "Envoyer" });
                add(action, 438, 223, 330, 28);
                var actual = new Label { ForeColor = muted, Font = small };
                add(actual, 783, 223, 280, 30);
                title("A   ·   Premier appui", 438, 263, 275);
                var next = new Label { ForeColor=accent, Font=small };
                add(next,650,266,150,22);
                var use = button("Reprendre la sélection du menu", 805, 254, 259);
                var text = new TextBox { Multiline = true, MaxLength = DraftLimit, ScrollBars=ScrollBars.Vertical, AcceptsReturn=true, BackColor = panel, ForeColor = ForeColor, Font = new Font("Segoe UI", 11), BorderStyle = BorderStyle.FixedSingle };
                add(text, 438, 291, 626, 60);
                text.AccessibleName="Action A";
                title("B   ·   Appui suivant",438,358,203);
                add(new Label{Text="Facultatif",ForeColor=muted,Font=small},644,361,420,22);
                var alternate = new TextBox { Multiline=true, MaxLength=DraftLimit, ScrollBars=ScrollBars.Vertical,
                    AcceptsReturn=true, BackColor=panel, ForeColor=ForeColor, Font=text.Font, BorderStyle=BorderStyle.FixedSingle, AccessibleName="Action B" };
                add(alternate,438,385,626,60);
                var length = new Label { ForeColor = muted, Font = small };
                add(length, 438, 450, 615, 27);
                title("Scène et étape", 438, 485, 164);
                var group = combo(new[]{"Aucune"}.Concat(stages.Select(t=>t.Label)).ToArray());
                add(group, 605, 483, 459, 28);
                add(new Label { Text = "Ctrl + N   Ajouter      Ctrl + D   Dupliquer      Ctrl + F   Rechercher", ForeColor = muted, Font = small }, 438, 526, 630, 26);
                var active = InScene ? ActiveStages().FirstOrDefault(t => stepBox.SelectedIndex > 0 || (picked != null && t.ids.Contains(picked.id))) : null;

                Entry current = null;
                bool loading = false;
                Func<Entry,bool> nextB = a => {
                    if(a == null || a.alternate=="" || !toggled.Contains(a.id)) return false;
                    var saved=opt.entries.Find(x=>x.id==a.id);
                    string original;
                    return saved!=null && saved.alternate==a.alternate &&
                        a.text==(saved.text=="" && defaults.TryGetValue(a.id,out original) ? original : saved.text);
                };
                Action describe = () =>
                {
                    if (mode.SelectedIndex < 0) return;
                    int index = action.SelectedIndex;
                    action.Items[0] = "Défaut · " + ShortAction[mode.SelectedIndex];
                    action.SelectedIndex = index;
                    int result = index < 1 ? mode.SelectedIndex : index - 1;
                    actual.Text = !enabled.Checked ? "Raccourci désactivé" : new[] { opening.Text + " puis Ctrl + V", "Ctrl + V", "Presse-papiers", opening.Text + " puis Ctrl + V puis Entrée" }[result];
                    bool paired = alternate.Text.Trim().Length>0;
                    next.Text = !paired ? "" : nextB(current) ? "Prochain appui : B" : "Prochain appui : A";
                    bool chain = text.Text.Trim().Contains("\n") || alternate.Text.Trim().Contains("\n");
                    length.Text = "A  "+DraftSize(text.Text)+"     B  "+DraftSize(alternate.Text)+"     ·     "+
                        (chain && result<2 ? "Choisis l’action Envoyer pour tout envoyer à la suite" : "Une ligne = un message ou une commande");
                    undo.Enabled = removed.Count > 0;
                    tally.Text = "Raccourcis   ·   " + items.Count;
                    status.Text = list.Items.Count == 0 ? (items.Count == 0 ? "Clique sur + Simple ou + Double." : "Aucun résultat.") : "Recherche par touche ou par phrase";
                    list.Invalidate();
                };
                Action select = () =>
                {
                    loading = true;
                    current = list.SelectedItem as Entry;
                    bool has = current != null;
                    foreach (Control c in new Control[] { enabled, cycleBtn, duplicate, remove, mod, key, record, action, text, alternate, group }) c.Enabled = has;
                    use.Enabled = has && picked != null;
                    enabled.Checked = has && current.enabled;
                    mod.SelectedIndex = has ? current.mod : -1;
                    key.SelectedItem = has ? current.key : null;
                    action.SelectedIndex = has ? current.action + 1 : -1;
                    group.SelectedIndex = has ? Array.FindIndex(stages,t=>t.code==current.scene)+1 : -1;
                    alternate.Text = has ? current.alternate : "";
                    text.Text = has ? current.text : "";
                    describe();
                    loading = false;
                };
                Action update = () =>
                {
                    if (loading || current == null) return;
                    current.enabled = enabled.Checked;
                    current.mod = mod.SelectedIndex;
                    current.key = (string)key.SelectedItem;
                    current.action = action.SelectedIndex - 1;
                    current.text = text.Text;
                    current.alternate = alternate.Text;
                    current.scene = group.SelectedIndex > 0 ? stages[group.SelectedIndex-1].code : "";
                    loading = true;
                    describe();
                    loading = false;
                };
                Action<Entry> refresh = wanted =>
                {
                    loading = true;
                    var words = norm(filter.Text).Split(new[]{' '}, StringSplitOptions.RemoveEmptyEntries);
                    list.BeginUpdate();
                    list.Items.Clear();
                    foreach (var a in items)
                    {
                        if (words.Length == 0 || words.All(w => norm(a.Label + " " + a.text + " " + a.alternate).Contains(w))) list.Items.Add(a);
                    }
                    if (list.Items.Count > 0) list.SelectedIndex = wanted == null ? 0 : Math.Max(0, list.Items.IndexOf(wanted));
                    list.EndUpdate();
                    select();
                };
                Action<Entry> reveal = wanted =>
                {
                    loading = true;
                    filter.Clear();
                    refresh(wanted);
                };
                list.DrawItem += (sender,e) =>
                {
                    if (e.Index < 0 || e.Index >= list.Items.Count) return;
                    var a = (Entry)list.Items[e.Index];
                    var rect = e.Bounds;
                    using (var fill = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? sel : panel))
                        e.Graphics.FillRectangle(fill,rect);
                    var style = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
                    string keyboard = (a.mod == 4 ? "" : Mods[a.mod] + " + ") + DisplayKey(a.key);
                    string effect = !a.enabled ? "Désactivé" : ShortAction[a.action < 0 ? Math.Max(0, mode.SelectedIndex) : a.action];
                    bool paired = a.alternate.Trim()!="";
                    bool second = nextB(a);
                    string header = keyboard + "    ·    " + effect + (paired ? (second ? "    ·    Suivant B" : "    ·    Suivant A") : "");
                    TextRenderer.DrawText(e.Graphics,header,small,new Rectangle(9,rect.Y+2,rect.Width-18,19),a.enabled ? accent : muted,style);
                    string first = a.text.Length==0 ? "Nouvelle phrase" : a.text;
                    TextRenderer.DrawText(e.Graphics,(paired?"A   ":"")+first,Font,new Rectangle(9,rect.Y+21,rect.Width-18,21),second?muted:ForeColor,style);
                    if(paired) TextRenderer.DrawText(e.Graphics,"B   "+a.alternate,Font,new Rectangle(9,rect.Y+41,rect.Width-18,21),second?ForeColor:muted,style);
                };
                list.SelectedIndexChanged += (sender,e) => { if (!loading) select(); };
                filter.TextChanged += (sender,e) => { if (!loading) refresh(current); };
                enabled.CheckedChanged += (sender,e) => update();
                mod.SelectedIndexChanged += (sender,e) => update();
                key.SelectedIndexChanged += (sender,e) => update();
                action.SelectedIndexChanged += (sender,e) => update();
                group.SelectedIndexChanged += (sender,e) => update();
                alternate.TextChanged += (sender,e) => update();
                text.TextChanged += (sender,e) => update();
                mode.SelectedIndexChanged += (sender,e) => { if (!loading) update(); };
                opening.SelectedIndexChanged += (sender,e) => { if (!loading) update(); };
                record.Click += (sender,e) =>
                {
                    using (var prompt = new KeyPrompt(form, items.IndexOf(current)+1, opening.Text))
                    {
                        if (prompt.ShowDialog(form) != DialogResult.OK) return;
                        mod.SelectedIndex = prompt.SelectedMod;
                        key.SelectedItem = prompt.SelectedKey;
                    }
                };
                cycleBtn.Click += (sender,e) => {
                    if(current == null) return;
                    EditCycle(form,current);
                    select();
                };
                use.Click += (sender,e) => { text.Text = picked.template; if(active!=null)group.SelectedItem=active.Label; text.Focus(); };
                Action<Entry> create = source =>
                {
                    var a = NewBinding(items, source, opening.Text);
                    a.alternate = source == null ? "" : source.alternate;
                    a.scene = source != null ? source.scene : active == null ? "" : active.code;
                    items.Add(a);
                    reveal(a);
                    text.Focus();
                    text.SelectAll();
                };
                addPair.Click += (sender,e) => {
                    using (var prompt = new KeyPrompt(form, items.Count+1, opening.Text))
                    {
                        if (prompt.ShowDialog(form) != DialogResult.OK) return;
                        create(null);
                        mod.SelectedIndex=prompt.SelectedMod;
                        key.SelectedItem=prompt.SelectedKey;
                        enabled.Checked=true;
                        text.Text=kit[0].draw;
                        alternate.Text=kit[0].store;
                        text.SelectAll();
                    }
                };
                plus.Click += (sender,e) => create(null);
                duplicate.Click += (sender,e) => create(current);
                Action drop = () =>
                {
                    int i = items.IndexOf(current);
                    if (i < 0) return;
                    removed.Push(Tuple.Create(i,current));
                    items.RemoveAt(i);
                    refresh(items.Count == 0 ? null : items[Math.Min(i,items.Count-1)]);
                };
                remove.Click += (sender,e) => drop();
                undo.Click += (sender,e) =>
                {
                    var pair = removed.Pop();
                    items.Insert(Math.Min(items.Count,pair.Item1),pair.Item2);
                    reveal(pair.Item2);
                };
                form.KeyPreview = true;
                form.KeyDown += (sender,e) =>
                {
                    if (e.Control && e.KeyCode == Keys.N) create(null);
                    else if (e.Control && e.KeyCode == Keys.D && current != null) create(current);
                    else if (e.Control && e.KeyCode == Keys.F) { filter.Focus(); filter.SelectAll(); }
                    else return;
                    e.SuppressKeyPress = true;
                };
                Action<Options> show = o =>
                {
                    loading = true;
                    mode.SelectedIndex = o.mode;
                    delay.Value = o.delay;
                    gap.Value = o.gap;
                    opening.SelectedItem = o.chatKey;
                    items.Clear();
                    removed.Clear();
                    foreach(var a in o.entries)
                    {
                        string template;
                        var value = a.text.Length == 0 && defaults.TryGetValue(a.id,out template) ? template : a.text;
                        items.Add(new Entry { id=a.id,alternate=a.alternate,scene=a.scene,mod=a.mod,key=a.key,action=a.action,text=value,enabled=a.enabled });
                    }
                    reveal(picked==null ? null : items.Find(a=>a.id==picked.id));
                };
                Func<Options> collect = () =>
                {
                    var o = new Options { mode=mode.SelectedIndex,chatKey=opening.Text,delay=(int)delay.Value,gap=(int)gap.Value };
                    o.entries.Clear();
                    foreach(var a in items)
                    {
                        string template;
                        string value;
                        try
                        {
                            value = Clean(a.text);
                            // Fields change the length : those texts are checked once filled, when they are sent.
                            if(a.enabled && (a.action<0?mode.SelectedIndex:a.action)!=2)
                                foreach(string t in new[]{value,Clean(a.alternate)})if(t!="" && !slot.IsMatch(t))SplitChat(t);
                        }
                        catch { reveal(a); throw; }
                        if(value.Length==0){reveal(a);throw new Exception("Écris une phrase ou retire la ligne vide.");}
                        if(defaults.TryGetValue(a.id,out template) && template==value) value="";
                        o.entries.Add(new Entry{id=a.id,alternate=Clean(a.alternate),scene=a.scene,action=a.action,enabled=a.enabled,mod=a.mod,key=a.key,text=value});
                    }
                    return Options.Parse(o.Lines());
                };
                show(opt);
                var reset = button("Par défaut", 20, 560, 112);
                reset.Click += (s, e) => show(new Options());
                button("Charger…", 143, 560, 110).Click += (s, e) =>
                {
                    using (var d = new OpenFileDialog
                    {
                        InitialDirectory = Local("Profils"),
                        Filter = "Profil Dispatch|*.dispatch;*.lspd"
                    }

                    )
                        if (d.ShowDialog(form) == DialogResult.OK)
                            try
                            {
                                show(Options.Parse(File.ReadAllLines(d.FileName)));
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show(form, ex.Message);
                            }
                };
                button("Exporter…", 264, 560, 115).Click += (s, e) =>
                {
                    using (var d = new SaveFileDialog
                    {
                        InitialDirectory = Local("Profils"),
                        Filter = "Profil Dispatch|*.dispatch;*.lspd",
                        DefaultExt = "dispatch",
                        FileName = "Patrouille.dispatch"
                    }

                    )
                        if (d.ShowDialog(form) == DialogResult.OK)
                            try
                            {
                                var o = collect();
                                for (int k = 0; k < o.entries.Count; k++)
                                    if (o.entries[k].text == "")
                                        o.entries[k].text = defaults[o.entries[k].id];
                                o.Save(d.FileName);
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show(form, ex.Message);
                            }
                };
                var cancel = button("Annuler", 785, 560, 120);
                cancel.DialogResult = DialogResult.Cancel;
                form.CancelButton = cancel;
                var save = button("Enregistrer", 916, 560, 148);
                save.BackColor = Color.Teal;
                save.Click += (s, e) =>
                {
                    try
                    {
                        var o = collect();
                        foreach(var entry in o.entries.Where(x=>x.enabled))
                        {
                            if(entry.mod==4 && ReservedChatKey(VK(entry.key)))
                                throw new Exception(entry.key+" est réservé au chat. Choisis une autre touche.");
                            if((entry.action<0?o.mode:entry.action)==1 && (Masks[entry.mod]&3)==0)
                                throw new Exception("Pour coller dans le chat ouvert, ajoute Ctrl ou Alt à "+entry.Label+".");
                        }
                        if (File.Exists(Local("Binds.ini")))
                        {
                            Directory.CreateDirectory(Local("Sauvegardes"));
                            File.Copy(Local("Binds.ini"), Local("Sauvegardes/Binds-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".ini"));
                        }
                        o.Save(Local("Binds.ini"));
                        foreach (var a in o.entries)
                        {
                            var old = opt.entries.Find(x=>x.id==a.id);
                            if (old==null || old.text!=a.text || old.alternate!=a.alternate) toggled.Remove(a.id);
                        }
                        opt = o;
                        form.DialogResult = DialogResult.OK;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(form, ex.Message);
                    }
                };
                if (preview)
                {
                    form.TopMost = false;
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-5000, -5000);
                    form.Opacity = 0;
                    form.Show();
                    var initial = collect();
                    reveal(items[0]);
                    text.Text=kit[0].draw;
                    alternate.Text=kit[0].store;
                    mod.SelectedIndex=4;
                    key.SelectedItem="F9";
                    var pairCheck=collect().entries[0];
                    if(pairCheck.mod!=4 || pairCheck.key!="F9" || pairCheck.alternate!=kit[0].store || pairCheck.text!=kit[0].draw)throw new Exception("Cycle manuel F9");
                    form.Refresh();
                    using (var bmp = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                        bmp.Save(Local("Parametres.png"));
                    }

                    alternate.Clear();
                    if(collect().entries[0].alternate!="") throw new Exception("Retour simple");
                    show(initial);
                    var old = collect();
                    opening.SelectedItem = "T";
                    if (Options.Parse(collect().Lines()).chatKey != "T") throw new Exception("Touche du chat");
                    show(old);
                    reveal(items[0]);
                    key.SelectedItem = "OEM 102";
                    if (collect().entries[0].key != "OEM 102") throw new Exception("Disposition clavier");
                    show(old);
                    reveal(items[0]);
                    action.SelectedIndex=4;
                    text.Text="/v "+new string('a',130);
                    bool blocked=false;
                    try{collect();}catch(Exception){blocked=true;}
                    text.Text="/v [nom] "+new string('a',130);
                    collect();
                    text.Text="/v "+new string('a',130);
                    enabled.Checked=false;
                    collect();
                    if(!blocked)throw new Exception("Commande trop longue");
                    show(old);
                    create(null);
                    text.Text="/r [unité] à [zone].";
                    var added=current;
                    action.SelectedIndex=4;
                    create(current);
                    if (collect().entries.Count != old.entries.Count+2 || current.id==added.id || current.action!=3)throw new Exception("Duplication");
                    drop();
                    if(collect().entries.Count!=old.entries.Count+1)throw new Exception("Retrait");
                    undo.PerformClick();
                    if(items.Count!=old.entries.Count+2)throw new Exception("Annulation");
                    filter.Text="à [zone]";
                    if(list.Items.Count<2)throw new Exception("Recherche");
                    show(old);
                    return;
                }

                if ((Visible ? form.ShowDialog(this) : form.ShowDialog()) == DialogResult.OK)
                {
                    UpdateButton();
                    if (Visible && Reload(game))
                    {
                        if (InScene) ResumeScene();
                        else Navigate(11);
                    }
                }
            }
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, "Dispatch");
        }
        finally
        {
            configuring = false;
        }
    }

    static string DraftSize(string text)
    {
        if(text.Trim()=="")return "vide";
        try
        {
            int n=SplitChat(text).Length;
            return n>1?Plural(n,"message"):text.Length+"/128";
        }
        catch(Exception){return "à vérifier";}
    }

    void UpdateButton()
    {
        if (copyBtn == null)
            return;
        int action = ActionFor(rows.SelectedItem as Row);
        copyBtn.Text = game == IntPtr.Zero ? "Copier et fermer" : new[]
        {
            opt.chatKey + " + coller sans envoyer",
            "Coller dans le chat ouvert",
            "Copier uniquement",
            "Envoyer dans SA-MP"
        }[action];
        if (game != IntPtr.Zero && action != 2 && (draft.TextLength > MessageLimit || draft.Text.Contains("\n")))
            copyBtn.Text = action == 3 ? "Envoyer la séquence" : "Choisir un passage";
        copyBtn.BackColor = game != IntPtr.Zero && action == 3 ? Color.FromArgb(166, 70, 37) : Color.FromArgb(17, 119, 108);
    }
}
