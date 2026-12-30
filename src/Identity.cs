using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Radio
{
    static readonly string[] personal={"nom","grade","matricule","poste","unité","collègue","numéro UPS"};
    readonly Dictionary<string,string> identity=new Dictionary<string,string>();
    bool profileForm;
    string IdentityValue(string key)
    {
        if(key=="unité")return unit;
        string value;
        return identity.TryGetValue(key,out value)?value:"";
    }
    static string IdentityError(string name,string value)
    {
        if(value=="")return "";
        if(!ValidValue(value))return name+" : texte simple, 64 caractères maximum.";
        if(name=="unité" && (value.Length>18 || !value.Any(char.IsDigit) || !value.Any(char.IsLetter) || !System.Text.RegularExpressions.Regex.IsMatch(value,@"^[A-Z0-9 -]+$")))
            return "Indicatif incomplet. Exemples : 1A12, 1G07, LINCOLN 09.";
        return "";
    }

    void LoadIdentity()
    {
        identity.Clear();
        if(File.Exists(Local("Identite.ini")))
        {
            foreach(string line in File.ReadAllLines(Local("Identite.ini"),new UTF8Encoding(false,true)))
            {
                if(line=="")continue;
                int index=line.IndexOf('=');
                if(index<=0)throw new IOException("Format incorrect dans Identite.ini.");
                string name=line.Substring(0,index), value=line.Substring(index+1);
                if(!personal.Contains(name) || IdentityError(name,value)!="" || identity.ContainsKey(name))
                    throw new IOException("Champ incorrect dans Identite.ini. L’original a été conservé.");
                identity.Add(name,value);
            }
        }
        string saved;
        kind="";
        call.Text=identity.TryGetValue("unité",out saved)?saved:"";
        ApplyUnit();
        LoadScene();
    }

    void SaveIdentity(IDictionary<string,string> changes)
    {
        var next=new Dictionary<string,string>(identity);
        foreach(var pair in changes)
        {
            string key=pair.Key=="george"?"unité":pair.Key;
            if(!personal.Contains(key))continue;
            string value=pair.Value.Trim();
            if(key=="unité")value=value.ToUpperInvariant();
            string error=IdentityError(key,value);
            if(error!="")throw new IOException(error);
            if(value.Length==0)next.Remove(key);
            else next[key]=value;
        }
        string text=String.Join(Environment.NewLine,personal.Where(next.ContainsKey).Select(k=>k+"="+next[k]));
        if(text!=ReadPref("Identite.ini"))
        {
            string backup=File.Exists(Local("Identite.ini"))?Path.Combine(SnapshotFolder("fiche"),"Identite.ini"):null;
            AtomicText(Local("Identite.ini"),text,backup);
        }
        identity.Clear();
        foreach(var pair in next)identity.Add(pair.Key,pair.Value);
        if(changes.ContainsKey("george") || changes.ContainsKey("unité"))
        {
            string value;
            kind="";
            call.Text=identity.TryGetValue("unité",out value)?value:"";
        }
        ApplyUnit();
    }

    bool SaveCall()
    {
        if(call.Text.Trim()!="" && unit=="")return false;
        string saved;
        if(!identity.TryGetValue("unité",out saved))saved="";
        if(unit==saved)return true;
        try {SaveIdentity(new Dictionary<string,string>{{"unité",unit}});return true;}
        catch(Exception ex){hint.Text=ex.Message;return false;}
    }

    void SaveScene()
    {
        try
        {
            if(sceneValues.Count==0 && !File.Exists(Local("Scene.ini")))return;
            var lines=sceneValues.Where(x=>!x.Key.Any(char.IsControl) && !x.Key.Contains("|") && ValidValue(x.Value))
                .Select(x=>x.Key+"|"+x.Value);
            AtomicText(Local("Scene.ini"),sceneValues.Count==0?"":sceneUntil.ToUniversalTime().Ticks+"\n"+String.Join("\n",lines));
        }
        catch(IOException){formNote="Scène en mémoire uniquement. Vérifie le dossier.";}
        catch(UnauthorizedAccessException){formNote="Sauvegarde de la scène inaccessible.";}
    }

    void LoadScene()
    {
        sceneValues.Clear();
        sceneUntil=DateTime.MinValue;
        string[] lines=ReadPref("Scene.ini").Split('\n');
        long ticks;
        if(!long.TryParse(lines[0],out ticks))return;
        if(ticks<=DateTime.UtcNow.Ticks || ticks>DateTime.UtcNow.AddMinutes(10).Ticks){SaveScene();return;}
        sceneUntil=new DateTime(ticks,DateTimeKind.Utc).ToLocalTime();
        foreach(string line in lines.Skip(1))
        {
            var a=line.Split('|');
            if(a.Length==2 && !personal.Contains(a[0]) && ValidValue(a[1]))sceneValues[a[0]]=a[1];
        }
    }

    void BeginIdentity()
    {
        profileForm=true;
        BeginForm(new Row{id="identity",cat="Mon profil",
            template="[nom]   /   [grade]   /   [matricule]   /   [poste]   /   [unité]   /   [collègue]   /   [numéro UPS]"});
        field=0;
    }

    static string ChangeCase(string value)
    {
        return value==value.ToUpperInvariant()?value.ToLowerInvariant():value.ToUpperInvariant();
    }

    void EditIdentity(bool preview=false)
    {
        if(configuring || busy || quick!=IntPtr.Zero)return;
        configuring=true;
        Bind(false);
        try
        {
            using(var box=DialogBox("Dispatch · Mon profil",550,preview))
            {
                var inputs=new Dictionary<string,TextBox>();
                Action<string,int,int,int,Color,Font> caption=(text,x,y,w,c,font)=>{
                    var label=new Label{Text=text,ForeColor=c,Font=font};
                    label.SetBounds(x,y,w,26);
                    box.Controls.Add(label);
                };
                caption("Identité",22,15,140,accent,bold);
                caption("Conservée entre les vacations",179,17,430,muted,small);
                caption("Vacation",22,251,150,accent,bold);
                caption("Effacée avec « Fin de vacation »",179,253,445,muted,small);
                int i=0;
                foreach(string key in personal)
                {
                    int y=48+i*48+(i>=4?43:0);
                    caption(Char.ToUpper(key[0])+key.Substring(1),22,y+4,143,ForeColor,Font);
                    var tb=new TextBox{Text=IdentityValue(key),Font=Font,BackColor=panel,ForeColor=ForeColor,
                        AccessibleName=key,MaxLength=key=="unité"?18:64,BorderStyle=BorderStyle.FixedSingle};
                    tb.SetBounds(178,y,359,30);
                    var toggle=new Button{Text="Aa / AA",FlatStyle=FlatStyle.Flat,BackColor=sel,Font=small,
                        AccessibleName="Modifier la casse de "+key};
                    toggle.SetBounds(548,y-2,80,30);
                    toggle.Click+=(s,e)=>{tb.Text=ChangeCase(tb.Text);tb.Focus();tb.SelectionStart=tb.TextLength;};
                    tb.KeyDown+=(s,e)=>{if(e.Control && e.KeyCode==Keys.U){toggle.PerformClick();e.SuppressKeyPress=true;}};
                    box.Controls.AddRange(new Control[]{tb,toggle});
                    inputs.Add(key,tb);
                    i++;
                }
                caption("Tout est facultatif. Ctrl + U passe le champ en majuscules ou en minuscules.",22,443,610,muted,small);
                caption("En jeu, J efface les détails de l’intervention en cours.",22,466,610,muted,small);
                DialogButtons(box);
                ((Button)box.AcceptButton).Text="Enregistrer";
                if(preview)
                {
                    box.TopMost=false;
                    box.StartPosition=FormStartPosition.Manual;
                    box.Location=new Point(-5000,-5000);
                    box.Opacity=0;
                    box.Show();
                    box.Refresh();
                    using(var bmp=new Bitmap(box.Width,box.Height))
                    {
                        box.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                        bmp.Save(Local("Identite.png"));
                    }
                    return;
                }
                while((Visible?box.ShowDialog(this):box.ShowDialog())==DialogResult.OK)
                {
                    try {SaveIdentity(inputs.ToDictionary(x=>x.Key,x=>x.Value.Text));break;}
                    catch(Exception ex){MessageBox.Show(ex.Message,"Mon profil");}
                }
            }
        }
        finally {configuring=false;}
    }
}
