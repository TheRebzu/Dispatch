using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

partial class Radio
{
    // Grammalecte in its own process, with the Python shipped next to it. Everything stays on this PC.
    const int CorrectKey=QuickBase+150;
    Process corrector;
    volatile bool correctorReady;
    volatile string corrected;
    string undoFrom, undoTo;

    // Steps and lengths only, never the typed text.
    static void Trace(string step)
    {
        if(Environment.GetCommandLineArgs().Contains("--test"))return;
        try
        {
            string path=Local(@"Correcteur\Journal.txt");
            if(File.Exists(path) && new FileInfo(path).Length>50000)File.Delete(path);
            File.AppendAllText(path,DateTime.Now.ToString("HH:mm:ss.fff")+" "+step+Environment.NewLine);
        }
        catch(IOException){}
        catch(UnauthorizedAccessException){}
    }

    static bool HasCorrector(string folder)
    {
        return File.Exists(Path.Combine(folder,"correcteur.py")) && Directory.Exists(Path.Combine(folder,"grammalecte"));
    }

    void StartCorrector(string folder)
    {
        if(!HasCorrector(folder) || (corrector!=null && !corrector.HasExited))return;
        correctorReady=false;
        try
        {
            string custom=Path.Combine(folder,"Python.txt");
            string bundled=Path.Combine(folder,@"python\python.exe");
            string python=File.Exists(custom)?File.ReadAllText(custom).Trim():File.Exists(bundled)?bundled:"python";
            string log=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),@"GTA San Andreas User Files\SAMP\chatlog.txt");
            corrector=new Process{StartInfo=new ProcessStartInfo(python,"-I \""+Path.Combine(folder,"correcteur.py")+"\" \""+log+"\" \""+Local("Mots.txt")+"\"")
                {UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8}};
            corrector.OutputDataReceived+=(s,e)=>{
                if(e.Data==null)return;
                if(!correctorReady){correctorReady=e.Data=="ready";Trace("moteur prêt : "+correctorReady);}
                else corrected=e.Data;
            };
            corrector.Start();
            corrector.BeginOutputReadLine();
        }
        catch(Exception e){corrector=null;Trace("démarrage impossible : "+e.Message);}
    }

    void StopCorrector()
    {
        // The worker leaves by itself once its input is closed.
        try{if(corrector!=null)corrector.StandardInput.Close();}
        catch(Exception){}
    }

    bool AskCorrector(string text)
    {
        corrected=null;
        try
        {
            var bytes=new UTF8Encoding(false).GetBytes(text+"\n");
            corrector.StandardInput.BaseStream.Write(bytes,0,bytes.Length);
            corrector.StandardInput.BaseStream.Flush();
            return true;
        }
        catch(Exception){return false;}
    }

    // A second press on an untouched corrected line gives the typed text back, only once.
    string TakeUndo(string line)
    {
        string original=undoFrom!=null && line==undoFrom?undoTo:null;
        undoFrom=undoTo=null;
        return original;
    }

    static bool GoodReply(string before,string after)
    {
        return !String.IsNullOrWhiteSpace(after) && after!=before && after.Length<=MessageLimit && !after.Any(char.IsControl);
    }

    static bool Chord(int modifier,int key)
    {
        if(Environment.GetCommandLineArgs().Contains("--test"))return false;
        uint extended=key==35 || key==36?1u:0u;
        var keys=new List<KeyInput>();
        if(modifier!=0)keys.Add(Key((ushort)modifier,false));
        foreach(bool up in new[]{false,true})
        {
            var k=Key((ushort)key,up);
            k.flags|=extended;
            keys.Add(k);
        }
        if(modifier!=0)keys.Add(Key((ushort)modifier,true));
        return SendInput((uint)keys.Count,keys.ToArray(),Marshal.SizeOf(typeof(KeyInput)))==keys.Count;
    }

    // The player often keeps Ctrl down: release it for the game, or every sent key becomes a shortcut.
    static void ReleaseCtrl()
    {
        if(Environment.GetCommandLineArgs().Contains("--test"))return;
        var left=Key(162,true);
        var right=Key(163,true);
        right.flags|=1u;
        SendInput(2,new[]{left,right},Marshal.SizeOf(typeof(KeyInput)));
    }

    void CorrectChat(IntPtr h)
    {
        Trace("touche reçue, chat "+inputMode+", occupé "+busy+", moteur "+correctorReady);
        if(busy || configuring || Visible || inputMode!=InputMode.Chat)return;
        if(!correctorReady || corrector==null || corrector.HasExited)
        {
            StartCorrector(Local("Correcteur"));
            System.Media.SystemSounds.Exclamation.Play();
            tray.ShowBalloonTip(1800,"Dispatch","Le correcteur démarre. Réessaie dans quelques secondes.",ToolTipIcon.Info);
            return;
        }
        busy=true;
        int phase=0;
        bool selected=false, retried=false;
        string before="", saved="", original=null;
        uint seq=0;
        var clock=Stopwatch.StartNew();
        var wait=new Timer{Interval=20};
        Action<string> end=problem=>{
            Trace("fin, étape "+phase+" : "+(problem==""?"ok":problem));
            wait.Stop();
            wait.Dispose();
            // Drop the selection, otherwise the next letter would replace the whole line.
            if(selected && h==GetForegroundWindow() && inputMode==InputMode.Chat && !DialogBlocked(h))Chord(0,35);
            if(phase>0 && GetClipboardSequenceNumber()!=seq)
                try{if(saved!="")Clipboard.SetDataObject(saved,true,5,30);else Clipboard.Clear();}
                catch(Exception){}
            busy=false;
            if(problem=="")return;
            System.Media.SystemSounds.Exclamation.Play();
            tray.ShowBalloonTip(1800,"Dispatch",problem,ToolTipIcon.Info);
        };
        wait.Tick+=(s,e)=>{
            try
            {
                if(h!=GetForegroundWindow() || !IsGame(h)){end("Correction annulée.");return;}
                GuardInput(h,true);
                if(inputMode!=InputMode.Chat || InputBoxOpen()==false){end("Correction annulée.");return;}
                long ms=clock.ElapsedMilliseconds;
                if(phase==0)
                {
                    // The shortcut stays registered here, so a held Space is not typed into the chat.
                    if(Held(32) || Held(16) || Held(18) || Held(91) || Held(92))
                    {
                        if(ms>10000)end("Relâche les touches.");
                        return;
                    }
                    Trace("touches relâchées après "+ms+" ms, Ctrl tenu "+Held(17));
                    Bind(false);
                    ReleaseCtrl();
                    saved=Clipboard.ContainsText()?Clipboard.GetText():"";
                    seq=GetClipboardSequenceNumber();
                    phase=1;
                    selected=true;
                    Chord(17,65);
                    Chord(17,67);
                    clock.Restart();
                }
                else if(phase==1)
                {
                    if(ms<40)return;
                    before=GetClipboardSequenceNumber()!=seq && Clipboard.ContainsText()?Clipboard.GetText():"";
                    if(before!="" || ms>250)Trace("copie : "+before.Length+" caractères, "+ms+" ms, essai "+(retried?2:1));
                    if(before.Trim()!="")
                    {
                        if(before.Length>MessageLimit || before.Any(char.IsControl)){end("Texte copié inattendu. Rien n’a été modifié.");return;}
                        original=TakeUndo(before);
                        if(original!=null){corrected=original;Trace("annulation demandée");}
                        else if(!AskCorrector(before)){end("Le correcteur ne répond plus.");return;}
                        phase=2;
                        clock.Restart();
                    }
                    else if(ms>250)
                    {
                        if(retried){end("Copie impossible depuis le chat.");return;}
                        // Some edit boxes ignore Ctrl + A.
                        retried=true;
                        Chord(0,35);
                        Chord(16,36);
                        Chord(17,67);
                        clock.Restart();
                    }
                }
                else if(phase==2)
                {
                    string reply=corrected;
                    if(reply==null)
                    {
                        if(ms<=3000)return;
                        // A late answer would land on the next line, so start again with a new worker.
                        try{corrector.Kill();}catch(Exception){}
                        end("Le correcteur ne répond pas. Réessaie.");
                        return;
                    }
                    if(!GoodReply(before,reply)){
                        Trace(reply==before?"rien à corriger":"réponse refusée");
                        end("");return;}
                    if(HeldMods()){if(ms>3000)end("Correction annulée.");return;}
                    Clipboard.SetDataObject(reply,true,5,30);
                    Trace("collage envoyé : "+Chord(17,86)+", "+reply.Length+" caractères");
                    if(original==null){undoFrom=reply;undoTo=before;}
                    selected=false;
                    phase=3;
                    clock.Restart();
                }
                else if(phase==3)
                {
                    if(ms<150)return;
                    seq=GetClipboardSequenceNumber();
                    selected=true;
                    phase=4;
                    Chord(17,65);
                    Chord(17,67);
                    clock.Restart();
                }
                else if(GetClipboardSequenceNumber()!=seq || ms>250)
                {
                    string now=Clipboard.ContainsText()?Clipboard.GetText():"";
                    bool copied=GetClipboardSequenceNumber()!=seq;
                    Trace("relecture : "+(!copied?"copie vide":now==corrected?"ligne corrigée":now==before?"ligne inchangée":"autre texte, "+now.Length+" caractères"));
                    seq=0;
                    end(copied && now!=corrected?"Le chat n’a pas pris la correction.":"");
                }
            }
            catch(ExternalException){end("Presse-papiers occupé. Réessaie.");}
        };
        wait.Start();
    }
}
