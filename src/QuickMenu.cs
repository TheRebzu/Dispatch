using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Radio
{
    // Fallback for windowed GTA when the optional Lua renderer is unavailable.
    class PassiveMenu : Form
    {
        public string[] lines;
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var p=base.CreateParams; p.ExStyle|=0x08000000|0x80|0x20; return p; }
        }
        public PassiveMenu()
        {
            // WS_EX_LAYERED + WS_EX_TRANSPARENT passes clicks across process boundaries.
            Opacity=0.998;
            FormBorderStyle=FormBorderStyle.None;
            ShowInTaskbar=false;
            BackColor=bg;
            TopMost=true;
            DoubleBuffered=true;
            ClientSize=new Size(848,446);
            Font=SystemFonts.MessageBoxFont;
            StartPosition=FormStartPosition.Manual;
        }
        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;} // HTTRANSPARENT
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;} // MA_NOACTIVATE
            base.WndProc(ref m);
        }
        static readonly Color ink=Color.FromArgb(242,246,251), sub=Color.FromArgb(160,181,203),
            gold=Color.FromArgb(249,202,127), line=Color.FromArgb(47,65,84), teal=Color.FromArgb(98,222,197);
        static void Box(Graphics g,Color c,int x,int y,int w,int h)
        {
            using(var brush=new SolidBrush(c))g.FillRectangle(brush,x,y,w,h);
        }
        static void LabelAt(Graphics g,string value,int x,int y,int w,int h,int size,Color c,bool strong=false,bool wrap=false)
        {
            using(var font=new Font("Segoe UI",size,strong?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
                TextRenderer.DrawText(g,value,font,new Rectangle(x,y,w,h),c,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
                    TextFormatFlags.EndEllipsis|(wrap?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if(lines==null)return;
            if(ClientSize.Width==848){Render(e.Graphics);return;}
            using(var bitmap=new Bitmap(848,446))
            {
                using(var canvas=Graphics.FromImage(bitmap))Render(canvas);
                e.Graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(bitmap,ClientRectangle);
            }
        }
        void Render(Graphics g)
        {
            bool list=lines[10]=="list", guide=lines[10]=="guide";
            Box(g,line,0,0,848,446);
            Box(g,bg,1,1,846,444);
            Box(g,teal,0,0,5,72);
            LabelAt(g,guide?"GUIDE":"Dispatch",21,10,78,27,17,teal,true);
            LabelAt(g,lines[0],104,7,586,32,20,ink,true);
            LabelAt(g,guide?"OOC":"",696,11,142,24,13,guide?gold:sub,true);
            LabelAt(g,lines[1],22,40,805,23,14,sub);
            Box(g,line,20,71,808,1);
            for(int i=0;i<6;i++)
            {
                string text=lines[i+2];
                int y=79+i*36;
                bool selected=text.StartsWith(">");
                if(selected){Box(g,sel,12,y,824,35);Box(g,teal,12,y,3,35);}
                if(list && text.Length>=15 && char.IsDigit(text[1]))
                {
                    Box(g,selected?teal:line,24,y+6,25,23);
                    LabelAt(g,text.Substring(1,1),32,y+4,18,26,14,selected?bg:ink,true);
                    string tag=text.Substring(4,11).Trim();
                    LabelAt(g,tag,63,y,106,35,13,tag=="RADIO"?Color.FromArgb(140,193,255):tag=="MÉGA"?gold:teal,true);
                    LabelAt(g,text.Substring(15),170,y,650,35,15,selected?ink:Color.FromArgb(213,225,238),selected);
                }
                else if(lines[10]=="form" && text.Length>=20)
                {
                    LabelAt(g,text.Substring(2,18).Trim(),25,y,173,35,13,teal,true);
                    string value=text.Substring(20);
                    LabelAt(g,value,204,y,610,35,16,value=="À préciser"?gold:ink,selected);
                }
                else
                {
                    bool caption=guide && i%2==0;
                    LabelAt(g,text.TrimStart('>',' '),24,y,804,35,caption?16:15,caption?teal:ink,caption || selected);
                }
            }
            Box(g,panel,1,301,846,102);
            LabelAt(g,lines[8],22,305,808,24,14,teal,true);
            if(list || lines[10]=="form")LabelAt(g,lines[11],22,332,800,43,16,ink,false,true);
            LabelAt(g,lines[9],22,list || lines[10]=="form"?373:339,802,24,14,gold);
            LabelAt(g,guide?"Flèches    Changer de page          H    Retour":
                list?"C Radio  N Notes  R Rapport  X Suggestions  I Fiche  J Scène  M Équipement  H Guide  P Profil  K Réglages  Pg Étape":
                "Flèches    Naviguer          Entrée    Valider          Échap    Retour",22,406,812,34,13,sub,true);
        }
    }

    IntPtr quick;
    PassiveMenu passive;
    string panelFile;
    int quickGroup, cursor;
    long nextPaint;
    readonly int[] quickKeys={38,40,37,39,13,27,75,76,88,73,74,49,50,51,52,53,54,77,72,33,34,80,55,56,57,48,78,82,67};
    readonly string[] quickGroups=new[]{"Raccourcis","Favoris","Suggestions"}.Concat(stages.Select(t=>t.scene).Distinct()).Concat(new[]{RecentGroup,MineGroup,ReplyGroup}).ToArray();
    List<Row> choices;
    const int QuickBase=0x6000;

    static string Ready(string line,long now)
    {
        long stamp;
        return long.TryParse(line,out stamp) && stamp<=now && now-stamp<=2 ? "yes" : "";
    }

    static readonly string[][] variants=new[]{"1 t01","v01 c01 r01","v02 r02 t27","v08 c05 r08","p06 u01","u09 r05"}.Select(x=>x.Split(' ')).ToArray();
    List<Row> Simplify(IEnumerable<Row> items)
    {
        var seen=new HashSet<string>();
        var output=new List<Row>();
        foreach(var r in items)
        {
            var family=variants.FirstOrDefault(g=>g.Contains(r.id));
            string key=family==null ? "text:"+norm(r.msg) : "group:"+family[0];
            if(seen.Add(key) || r.key!="-" || stars.Contains(r.id))output.Add(r);
        }
        return output;
    }
    // Where the menu was when it last closed: rubric, phrase, line. Kept until J or Fin de vacation.
    string placeGroup="", placeId="";
    int placeLine;
    bool detour, newCall;
    DateTime closedAt;

    void KeepPlace()
    {
        closedAt=DateTime.Now;
        usedFrom=detour?"Raccourci":quickGroups[quickGroup];
        if(detour || choices==null)return;
        placeGroup=quickGroups[quickGroup];
        placeId=choices.Count==0?"":choices[cursor].id;
        placeLine=cursor;
        SavePlace();
    }

    void ForgetPlace()
    {
        placeGroup=placeId="";
        SavePlace();
    }

    // Radio replies share one id, so the line is tried first. Suggestions move on after a send: back to the top.
    void RestorePlace()
    {
        if(quickGroups[quickGroup]!=placeGroup)return;
        cursor=placeLine<choices.Count && choices[placeLine].id==placeId?placeLine:Math.Max(0,choices.FindIndex(r=>r.id==placeId));
    }

    List<int> sections=new List<int>();
    int SectionStart()
    {
        return compact && quickGroup>=3 && sections.Count>0 ? sections.Last(i=>i<=cursor) : 0;
    }
    int SectionEnd()
    {
        return compact && quickGroup>=3 ? sections.Where(i=>i>cursor).DefaultIfEmpty(choices.Count).First() : choices.Count;
    }
    int PageStart(){int first=SectionStart();return first+(cursor-first)/6*6;}
    void PickGroup()
    {
        cursor=0;
        sections.Clear();
        formNote="";
        if(quickGroup==0) choices=data.Where(r=>r.key!="-").OrderBy(r=>int.Parse(r.key)).ToList();
        else if(quickGroup==1) choices=data.Where(r=>stars.Contains(r.id)).ToList();
        else if(quickGroup==2)
        {
            string ids=habit+" "+(compact ? (String.IsNullOrWhiteSpace(rec)?"p06 u05 u09 v02":rec) : rec+" c01 r02 r11 g01 d01 r23");
            choices=ids.Split(' ').Select(id=>data.Find(r=>r.id==id)).Where(r=>r!=null).Distinct().ToList();
            if(compact)choices=Simplify(choices).Take(6).ToList();
        }
        else if(quickGroups[quickGroup]==ReplyGroup)PickReplies();
        else if(quickGroups[quickGroup]==RecentGroup)
        {
            choices=RecentRows(uses);
            sections.AddRange(Enumerable.Range(0,(choices.Count+5)/6).Select(i=>i*6));
        }
        else if(quickGroups[quickGroup]==MineGroup)
        {
            choices=new List<Row>();
            foreach(var part in data.Where(r=>r.cat.StartsWith(MineGroup)).GroupBy(r=>r.cat))
            {
                sections.Add(choices.Count);
                choices.AddRange(part);
            }
        }
        else
        {
            choices=new List<Row>();
            foreach(var step in stages.Where(t=>t.scene==quickGroups[quickGroup]))
            {
                var rows=SceneRows(data,new[]{step}).Except(choices).ToList();
                if(rows.Count==0)continue;
                sections.Add(choices.Count);
                choices.AddRange(compact?Simplify(rows):rows);
            }
        }
    }

    static string Clip(string line,int size)
    {
        line=line.Replace('\r',' ').Replace('\n',' ').Replace('\t',' ');
        return line.Length>size ? line.Substring(0,size-3)+"..." : line;
    }

    string[] QuickLines(string info)
    {
        if(readingGuide)return GuideLines();
        if(editing!=null)return FormLines();
        if(passages!=null)return SequenceLines();
        var lines=Enumerable.Repeat(" ",10).ToArray();
        var current=choices.Count>0?choices[cursor]:null;
        var step=stages.FirstOrDefault(t=>t.scene==quickGroups[quickGroup] && current!=null && t.ids.Contains(current.id));
        lines[0]=quickGroups[quickGroup]+(step==null?"":" · "+step.name)+"     "+(current==null?0:cursor+1)+" / "+choices.Count;
        if(quickGroups[quickGroup]==ReplyGroup && sections.Count>0)
            lines[0]="Radio · "+(current.id=="reponse"?"Réponses et service":current.cat.Replace("Radio · ",""))+"     Pg "+(sections.FindLastIndex(i=>i<=cursor)+1)+" / "+sections.Count;
        if(step!=null && step.code=="body")info=CameraNote();
        lines[1]=Clip((unit==""?"Sans indicatif":unit)+"   ·   "+(zone==""?"Quartier inconnu":zone)+"   ·   "+info,87);
        int start=PageStart();
        for(int i=start;i<Math.Min(start+6,SectionEnd());i++)
        {
            Row row=choices[i];
            string badge=row.key=="-" ? Channel(row) : Badge(row).Replace(" + ","+");
            if(row.key!="-" && opt.entries[int.Parse(row.key)-1].alternate!="")badge+=toggled.Contains(row.id)?" B":" A";
            lines[2+i-start]=(i==cursor?">":" ")+(i-start+1)+"  "+Clip(badge,10).PadRight(11)+Clip(row.msg,73);
        }
        if(current==null){lines[2]=quickGroups[quickGroup]==MineGroup?"  Aucune phrase à toi pour l’instant":quickGroups[quickGroup]==RecentGroup?"  Rien d’envoyé pour l’instant":"  Aucun favori";lines[9]=CanResume?"0   Reprendre la suite en pause, reste "+pending.Length:formNote!=""?formNote:quickGroups[quickGroup]==MineGroup?"Crée-les avec l’IA : icône Dispatch près de l’horloge, Mes phrases avec l’IA.":quickGroups[quickGroup]==RecentGroup?"Tes derniers messages s’affichent ici, prêts à repartir.":Advice(null);return lines;}
        string action=slot.IsMatch(current.msg) ? "Compléter" : NeedsPicker(current) ? "Choisir un passage" : ShortAction[ActionFor(current)];
        if(ActionFor(current)==3 && !slot.IsMatch(current.msg) && current.msg.Length>MessageLimit)
            try{action="Envoyer "+SplitChat(current.msg).Length+" messages";}catch{action="Vérifier le texte";}
        lines[8]=Clip((autoRows.Contains(current)?"Rempli depuis le chat, I pour modifier   ·   ":"")+"Entrée   "+action+"   ·   "+(quickGroup==2?why:current.cat),88);
        lines[9]=Clip(formNote!=""?formNote:CanResume?"0   Reprendre la suite en pause, reste "+pending.Length:Advice(current),89);
        return lines;
    }

    static bool NeedsPicker(Row r)
    {
        return IsPasteMode(ActionFor(r)) && (r.msg.Length>MessageLimit || r.msg.Contains("\n"));
    }

    void PaintQuick()
    {
        nextPaint=weaponClock.ElapsedMilliseconds+380;
        var lines=QuickLines(WeaponInfo(quick));
        string mode=readingGuide?"guide":editing!=null?"form":passages!=null?"parts":"list";
        string preview=mode=="form" ? Clip(Fill(editing.template,edits),178) : mode=="list" && choices.Count>0 ? Clip(choices[cursor].msg,178) : "";
        if(noteForm)preview="Pour toi seul. La plaque et le véhicule remplissent les phrases, le lieu et le motif sont proposés dans les fiches.";
        if(profileForm)preview=field<4?"Gardé d’une vacation à l’autre. Page suivante : indicatif et équipage.":
            "Effacé avec Fin de vacation.";
        lines=lines.Concat(new[]{mode,preview}).ToArray();
        if(panelFile!=null)
        {
            try
            {
                if(ReadBridge(quick,@"Dispatch\ready",Ready)=="yes")
                {
                    long stamp=(long)(DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds;
                    File.WriteAllText(panelFile,stamp+"\n"+String.Join("\n",lines),Encoding.GetEncoding(1252));
                    return;
                }
            }
            catch(IOException){}
            catch(UnauthorizedAccessException){}
            panelFile=null;
        }
        if(passive==null)passive=new PassiveMenu();
        passive.lines=lines;
        var area=Screen.FromHandle(quick).Bounds;
        // On the side, so the road stays visible.
        int width=Math.Min(661,area.Width-12);
        passive.ClientSize=new Size(width,446*width/848);
        passive.Location=new Point(area.Right-passive.Width-Math.Min(16,(area.Width-passive.Width)/2),area.Top+(area.Height-passive.Height)/2);
        if(!passive.Visible)passive.Show();
        passive.Invalidate();
    }

    void CloseQuick()
    {
        if(quick==IntPtr.Zero)return;
        KeepPlace();
        readingGuide=false;
        EndForm();
        for(int i=0;i<quickKeys.Length;i++)UnregisterHotKey(IntPtr.Zero,QuickBase+i);
        if(passive!=null)passive.Hide();
        if(panelFile!=null)try{File.WriteAllText(panelFile,"");}catch(IOException){}catch(UnauthorizedAccessException){}
        quick=IntPtr.Zero;
        panelFile=null;
        ResetWeapon();
    }

    void StartQuick(IntPtr h,int preferred=-1,string directId=null)
    {
        if(!Reload(h))return;
        Bind(false);
        quick=h;
        for(int i=0;i<quickKeys.Length;i++)
            if(!RegisterHotKey(IntPtr.Zero,QuickBase+i,i==7?0x4001u:0x4000u,(uint)quickKeys[i]))
            {
                CloseQuick();
                tray.ShowBalloonTip(2000,"Dispatch","Une touche du menu est prise par un autre programme. Ctrl + Maj + L ouvre l’éditeur.",ToolTipIcon.Info);
                return;
            }
        if(ReadBridge(h,@"Dispatch\ready",Ready)=="yes")
        {
            try
            {
                uint pid;
                GetWindowThreadProcessId(h,out pid);
                using(var p=Process.GetProcessById((int)pid))
                    panelFile=Path.Combine(Path.GetDirectoryName(p.MainModule.FileName),"moonloader","Dispatch","panel");
            }
            catch{panelFile=null;}
        }
        Suggest();
        RefreshRows();
        string state=ReadBridge(h,@"Dispatch\weapon",WeaponState);
        string currentContext=rec;
        if(smart && (state=="43|ok" || state=="43")){rec="t22 g28 s01 "+rec;why="Appareil photo";}
        if(smart && state.EndsWith("|vehicle"))rec+=" v03 r11 t01 r17";
        var radio=smart?HeardRadio(ChatTail(),DateTime.Now,IdentityValue("nom")):null;
        var emergency=smart?Heard911(ChatTail(),DateTime.Now):null;
        detour=directId!=null;
        newCall=false;
        if(preferred>=0)quickGroup=preferred;
        else if(resume && placeGroup!="")
        {
            quickGroup=Array.IndexOf(quickGroups,placeGroup);
            var since=closedAt>sceneCutoff?closedAt:sceneCutoff;
            newCall=(radio!=null && radio.at>since) || (emergency!=null && emergency.at>since);
        }
        else if((radio!=null && radio.at>sceneCutoff) || (emergency!=null && emergency.at>sceneCutoff) || rec.Contains("q07") || rec.StartsWith("q"))quickGroup=quickGroups.Length-1;
        else if(smart && (lastContext!=currentContext || state=="43|ok" || state=="43"))quickGroup=2;
        lastContext=currentContext;
        PickGroup();
        // Alt + 0 asks for the latest call, not for the last page read.
        if(!detour && preferred!=quickGroups.Length-1)RestorePlace();
        if(newCall && !CanResume)formNote="Nouvel appel. C pour répondre.";
        if(directId!=null)
        {
            cursor=choices.FindIndex(r=>r.id==directId);
            if(cursor<0){CloseQuick();return;}
            if(slot.IsMatch(choices[cursor].msg))BeginForm(choices[cursor]);
            else if(NeedsPicker(choices[cursor]))PrepareQuick(choices[cursor],13);
        }
        if(quick==IntPtr.Zero)return;
        PaintQuick();
        Status("Menu rapide, "+(panelFile==null?"Windows sans activation":"MoonLoader"));
    }

    void PickSceneShortcut(int index)
    {
        quickGroup=Array.IndexOf(quickGroups,new[]{"Braquage","Négociation","Renfort"}[index-22]);
        PickGroup();
    }

    bool IsTextShortcut(int index)
    {
        int key=quickKeys[index];
        return index!=7 && (key>=65 && key<=90 || key>=48 && key<=57);
    }

    void QuickAction(int index)
    {
        IntPtr h=quick;
        if(h==IntPtr.Zero)return;
        if(GetForegroundWindow()!=h || !IsGame(h) || index==7){CloseQuick();return;}
        if(editing!=null && IsTextShortcut(index)){TypeField(quickKeys[index]);return;}
        if(index>=22)
        {
            if(readingGuide || passages!=null)return;
            if(index==25){ResumeSequence();if(quick!=IntPtr.Zero)PaintQuick();return;}
            if(index==26)BeginNotes();
            else if(index==27)MakeReport();
            else if(index==28){if(quickGroup==quickGroups.Length-1 && !newCall)ChangeSection(1);else{newCall=false;quickGroup=quickGroups.Length-1;PickGroup();}}
            else PickSceneShortcut(index);
            PaintQuick(); return;
        }
        if(readingGuide){GuideKey(index);PaintQuick();return;}
        if(editing!=null){FormKey(index);PaintQuick();return;}
        if(passages!=null){SequenceKey(index);if(quick!=IntPtr.Zero)PaintQuick();return;}
        if(index==5){CloseQuick();return;}
        if(index==6){CloseQuick();OpenMenu(h);ShowSettings();return;}
        formNote="";
        if(index==18)
        {
            readingGuide=true;
            guidePage=GuideFor(choices.Count==0?null:choices[cursor]);
            PaintQuick();return;
        }
        if(index==21){BeginIdentity();PaintQuick();return;}
        if(index==17)ToggleGear();
        if(index==19 || index==20)ChangeSection(index==19?-1:1);
        if(index==8){quickGroup=quickGroup==2?0:2;PickGroup();}
        if(index==10)
        {
            bool noted=notes.Count>0, saved=NewScene();
            UseZone(ReadZone(h));
            RefreshRows();
            Suggest();
            PickGroup();
            formNote=!saved?"Notes conservées : rapport impossible à enregistrer.":noted?"Nouvelle scène. Rapport enregistré dans Rapports.":"Nouvelle scène. Indicatif conservé.";
        }
        if(index==2 || index==3)
        {
            quickGroup=(quickGroup+(index==2?-1:1)+quickGroups.Length)%quickGroups.Length;
            PickGroup();
        }
        if(choices.Count>0)
        {
            if(index==0 || index==1)cursor=(cursor+(index==0?-1:1)+choices.Count)%choices.Count;
            if(index==9)
            {
                if(Names(choices[cursor]).Length!=0)BeginForm(choices[cursor]);
                else formNote="Rien à remplir dans cette phrase.";
            }
            if(index>=11 && index<=16)
            {
                int wanted=PageStart()+index-11;
                if(wanted>=SectionEnd())return;
                cursor=wanted;
                if(slot.IsMatch(choices[cursor].msg))BeginForm(choices[cursor]);
                else formNote="Entrée pour utiliser cette phrase.";
            }
            if(index==4)PrepareQuick(choices[cursor],13);
        }
        if(quick!=IntPtr.Zero)PaintQuick();
    }
}
