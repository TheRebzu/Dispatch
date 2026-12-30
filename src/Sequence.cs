using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Radio
{
    const int MessageLimit = 128;
    const int DraftLimit = 2048;

    static Entry NewBinding(List<Entry> items, Entry source, string opening)
    {
        var entry = new Entry { key="1", enabled=false, action=source == null ? 0 : source.action, text=source == null ? "" : source.text };
        var used = new HashSet<string>(items.Where(a=>a.enabled).Select(a=>a.Label));
        foreach (int modifier in new[]{0,3,1,2,5,6,7})
        foreach (char c in "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ")
        {
            string key=c.ToString();
            if (key=="L" || key=="V" || key==opening) continue;
            string label=Mods[modifier]+" + "+key;
            if(used.Contains(label))continue;
            entry.mod=modifier;
            entry.key=key;
            entry.enabled=true;
            return entry;
        }
        return entry;
    }

    // One line, one message, sent as written. Only a line that is too long is cut, and its channel repeated.
    static string[] SplitChat(string message)
    {
        if (message.Length > DraftLimit) throw new Exception("Le texte dépasse 2 048 caractères.");
        var parts = new List<string>();
        foreach (string line in message.Replace("\r","").Split('\n'))
        {
            string prefix="";
            string text=line.Trim();
            if(text.Length==0)continue;
            if(text.Any(char.IsControl))throw new Exception("Caractère de contrôle interdit.");
            if(text.StartsWith("/"))
            {
                var match=channel.Match(text);
                if(!match.Success)
                {
                    if(text.Length>MessageLimit)throw new Exception("Une commande dépasse 128 caractères et ne peut pas être coupée.");
                    parts.Add(text);
                    continue;
                }
                prefix=match.Value.Trim()+" ";
                text=text.Substring(match.Length).Trim();
            }
            int room=MessageLimit-prefix.Length;
            while(text.Length>0)
            {
                if(text.StartsWith("/"))throw new Exception("Commande imprévue au début d’un segment.");
                int take=text.Length;
                if(take>room)
                {
                    int space=text.LastIndexOf(' ',room);
                    if(space<1)throw new Exception("Un mot dépasse la longueur disponible. Coupe-le dans le brouillon.");
                    take=space;
                    for(int i=space;i>0;i--)
                        if(text[i]==' ' && ".!?…".Contains(text[i-1])){take=i;break;}
                }
                string body=text.Substring(0,take).Trim();
                if(body.Length>0)parts.Add(prefix+body);
                text=text.Substring(take).TrimStart();
            }
        }
        if(parts.Count==0)throw new Exception("Phrase vide.");
        return parts.ToArray();
    }

    static bool IsPasteMode(int action)
    {
        return action==0 || action==1;
    }

    bool PickPassage(ref string[] parts)
    {
        using(var dialog=new Form { Text="Dispatch · Message long", Icon=Icon, Font=Font, BackColor=bg, ForeColor=ForeColor,
            TopMost=true, StartPosition=FormStartPosition.CenterParent, ClientSize=new Size(810,425), MinimizeBox=false, MaximizeBox=false, FormBorderStyle=FormBorderStyle.FixedDialog })
        {
            var title=new Label{Text="Choisis le passage à coller. Tu valides toi-même dans le chat.",ForeColor=accent,Font=bold};
            title.SetBounds(18,16,772,32);
            var view=new ListBox{BackColor=panel,ForeColor=ForeColor,BorderStyle=BorderStyle.None,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=58,IntegralHeight=false};
            view.SetBounds(18,57,774,290);
            view.Items.AddRange(parts);
            view.SelectionMode=SelectionMode.One;
            view.SelectedIndex=0;
            view.DrawItem+=(s,e)=>{
                if(e.Index<0)return;
                using(var brush=new SolidBrush((e.State&DrawItemState.Selected)!=0?sel:panel))e.Graphics.FillRectangle(brush,e.Bounds);
                TextRenderer.DrawText(e.Graphics,(e.Index+1)+".   "+view.Items[e.Index],Font,new Rectangle(10,e.Bounds.Top+5,e.Bounds.Width-22,50),ForeColor,TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak);
            };
            var back=new Button{Text="Retour",DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat};
            var start=new Button{Text="Coller ce passage",DialogResult=DialogResult.OK,FlatStyle=FlatStyle.Flat,BackColor=Color.Teal};
            back.SetBounds(425,367,140,38);start.SetBounds(577,367,215,38);
            dialog.Controls.AddRange(new Control[]{title,view,back,start});
            dialog.CancelButton=back;dialog.AcceptButton=start;
            if(dialog.ShowDialog(this)!=DialogResult.OK)return false;
            parts=new[]{(string)view.SelectedItem};
            return true;
        }
    }
}
