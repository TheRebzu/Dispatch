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
    public static void RunTests()
    {
        Application.EnableVisualStyles();
        if(File.Exists(Local("Binds.ini")) || File.Exists(Local("Phrases.txt")) || File.Exists(Local("Identite.ini")))
            throw new Exception("Exécuter les tests dans un dossier de compilation neuf.");
        InstallDefaults("test-v1");
        using (var f = new Radio())
        {
            foreach (string pf in Directory.GetFiles(Local("Profils"), "*.dispatch"))
            {
                var oo = Options.Parse(File.ReadAllLines(pf));
                if (oo.entries.Any(e => e.text.Length == 0))
                    throw new Exception("Profil vide");
            }

            foreach(int action in Enumerable.Range(0,4))
            {
                if(Allowed(InputMode.Chat,action,false) || Allowed(InputMode.Dialog,action,true) ||
                    Allowed(InputMode.Chat,action,true)!=(action==1) || Allowed(InputMode.Play,action,true)!=(action!=1))
                    throw new Exception("Protection du chat");
            }
            f.inputMode=InputMode.Dialog;
            f.InputEdges(false,false,false,true,false);
            f.InputEdges(false,false,false,false,false);
            f.InputEdges(true,false,false,false,false);
            f.InputEdges(false,false,false,false,false);
            if(f.inputMode!=InputMode.Dialog || Allowed(InputMode.Dialog,2,false) ||
               ExpectedChat(f.inputMode,Step.Paste,false) || ExpectedChat(f.inputMode,Step.Open,true) ||
               ExpectedChat(f.inputMode,Step.Enter,false) ||
               Reconcile(f.inputMode,"closed",true,false)!=InputMode.Play)throw new Exception("Dialogue modal");
            f.inputMode=InputMode.Play;
            if(!SupportedDialogBuild(LauncherBuild) || !SupportedDialogBuild(DialogBuild) || SupportedDialogBuild("inconnu")
               || Marshal.SizeOf(typeof(ModuleEntry))!=1080)throw new Exception("Clients SA-MP 32 bits");
            using(var self=OpenProcess(0x10,false,(uint)Process.GetCurrentProcess().Id))
            {
                IntPtr word=Marshal.AllocHGlobal(4);
                try
                {
                    uint value;
                    Marshal.WriteInt32(word,1);
                    if(!ReadFlagWord(self,word.ToInt64(),out value) || value!=1)throw new Exception("Lecture indicateur");
                    Marshal.WriteInt32(word,0);
                    if(!ReadFlagWord(self,word.ToInt64(),out value) || value!=0 ||
                       ModalFlag(self,word.ToInt64()).HasValue || ModalFlag(self,0).HasValue)throw new Exception("Dialogue indisponible");
                }
                finally{Marshal.FreeHGlobal(word);}
            }
            Console.WriteLine("OK dialogue, touches de fermeture, séquence, lecture seule et état indisponible");
            for(int key=0;key<3;key++)
            {
                f.InputEdges(key==0,key==1,key==2,false,false);
                if(f.inputMode!=InputMode.Chat || ExpectedChat(f.inputMode,Step.Open,true) ||
                    ExpectedChat(f.inputMode,Step.Open,false))throw new Exception("Ouverture chat");
                f.InputEdges(false,false,false,false,false);
                f.InputEdges(false,false,false,true,false);
                f.InputEdges(false,false,false,false,false);
                if(f.inputMode!=InputMode.Play || ExpectedChat(f.inputMode,Step.Enter,false))throw new Exception("Fermeture chat");
            }
            f.InputEdges(true,false,false,false,true);
            f.InputEdges(false,false,false,false,false);
            if(f.inputMode!=InputMode.Play || Reconcile(InputMode.Chat,"closed",true,true)!=InputMode.Chat ||
                Reconcile(InputMode.Play,"dialog",true,true)!=InputMode.Dialog ||
                ParseChat("C1|1800000000|typing|\n",1800000001)!="typing" ||
                ParseChat("C1|1800000000|open|\n",1800000003)!="" ||
                !ExpectedChat(InputMode.Chat,Step.Paste,false))throw new Exception("Signal chat");
            Console.WriteLine("OK T, F6, barre oblique, fermeture, saisie libre, combinaisons et interruption entre messages");
            var test = new Options();
            test.mode = 1;
            test.delay = 320;
            test.entries[0].text = "t/r [unité] disponible.~";
            var result = Options.Parse(test.Lines());
            if (result.mode != 1 || result.delay != 320 || result.entries[0].text != "/r [unité] disponible." || Clean("t/m Stop{ENTER}") != "/m Stop")
                throw new Exception("profil");
            test.entries[0].key = "2";
            bool rejected = false;
            try
            {
                Options.Parse(test.Lines());
            }
            catch
            {
                rejected = true;
            }

            if (!rejected)
                throw new Exception("doublon");
            if (Sequence(Step.Open).Concat(Sequence(Step.Paste)).Any(x => x.key == 13) || Sequence(Step.Open)[0].key != 117 || Sequence(Step.Paste)[1].key != 86 || Marshal.SizeOf(typeof(KeyInput)) != 40)
                throw new Exception("séquence");
            if (TargetOK(IntPtr.Zero, 0))
                throw new Exception("focus");
            opt.mode = 3;
            if (Options.Parse(opt.Lines()).mode != 3)
                throw new Exception("Persistance");
            var expected = new[]
            {
                "117,17,86",
                "17,86",
                "",
                "117,17,86,13"
            };
            for (int m = 0; m < 4; m++)
            {
                var presses = Plan(m).SelectMany(stage => Sequence(stage)).Where(k => k.flags == 0).Select(k => k.key);
                if (String.Join(",", presses) != expected[m])
                    throw new Exception("Mode " + m);
            }

            opt.chatKey = "T";
            if (Options.Parse(opt.Lines()).chatKey != "T") throw new Exception("Profil T");
            for (int m = 0; m < 4; m++)
            {
                var presses = Plan(m).SelectMany(stage => Sequence(stage)).Where(k => k.flags == 0).Select(k => k.key);
                if (String.Join(",", presses) != expected[m].Replace("117", "84")) throw new Exception("T : " + m);
            }
            var legacy = opt.Lines();
            legacy[0] = "3|160";
            if (Options.Parse(legacy).chatKey != "F6") throw new Exception("Ancien profil");
            Console.WriteLine("OK ouverture T et F6, profils et 4 actions");
            var solo = new Options();
            solo.entries[0].mod = 4;
            solo.entries[0].key = "F9";
            var tested = Options.Parse(solo.Lines()).entries[0];
            if (Masks[tested.mod] != 0 || tested.Label != "F9" || VK(tested.key) != 120 || VK("Num 3") != 99)
                throw new Exception("Touche seule");
            solo.entries[0].key = "F6";
            bool protectedKey = false;
            try
            {
                Options.Parse(solo.Lines());
            }
            catch
            {
                protectedKey = true;
            }

            if (!protectedKey)
                throw new Exception("F6");
            Console.WriteLine("OK 4 modes, séquence, sauvegarde, cible vide, touche seule, F6 réservé");
            if (Keyboard.Count < 120 || Keyboard.Values.Distinct().Count() != Keyboard.Count)
                throw new Exception("Clavier incomplet");
            foreach (var pair in Keyboard)
            {
                if (VK(pair.Value) != pair.Key) throw new Exception(pair.Value);
                var binding = new Options();
                binding.entries[0].mod = ModifierIndex(Keys.Shift | Keys.Control | Keys.Alt);
                binding.entries[0].key = pair.Value;
                var restored = Options.Parse(binding.Lines()).entries[0];
                if (Masks[restored.mod] != 7 || restored.key != pair.Value) throw new Exception("Clavier");
            }
            if (VK("Num +") != 107 || VK("Gauche") != 37 || VK("OEM 102") != 226 || ModifierIndex(Keys.Shift) != 5)
                throw new Exception("Touches étendues");
            Console.WriteLine("OK clavier : " + Keyboard.Count + " touches, " + Mods.Length + " modificateurs");
            using (var prompt = new KeyPrompt(f, 1))
            {
                prompt.CaptureShortcut(Keys.Control | Keys.Shift | Keys.Left);
                if (prompt.SelectedMod != 3 || prompt.SelectedKey != "Gauche")
                    throw new Exception("Capture de combinaison");
            }
            using (var prompt = new KeyPrompt(f, 2))
            {
                prompt.CaptureShortcut(Keys.Oem102);
                if (prompt.SelectedMod != 4 || prompt.SelectedKey != "OEM 102")
                    throw new Exception("Capture OEM");
            }
            Console.WriteLine("OK saisie directe sans entrée système");
            var comboTest = new Options
            {
                mode = 3
            };
            comboTest.entries[0].action = 0;
            comboTest.entries[1].action = 3;
            comboTest.entries[2].action = 1;
            comboTest.entries[3].action = 2;
            var oldLines = new Options().Lines().Select((x, i) => i == 0 ? x : x.Substring(0, x.LastIndexOf('|'))).ToArray();
            if (Options.Parse(oldLines).entries.Any(a => a.action != -1))
                throw new Exception("Compatibilité");
            opt = Options.Parse(comboTest.Lines());
            var items = new[]
            {
                "1",
                "2",
                "3",
                "4",
                "5",
                "-"
            }.Select(x => new Row { key = x, msg = "identique" }).ToArray();
            if (!items.Select(ActionFor).SequenceEqual(new[] { 0, 3, 1, 2, 3, 3 }))
                throw new Exception("Mode par ligne");
            opt.mode = 2;
            if (!items.Select(ActionFor).SequenceEqual(new[] { 0, 3, 1, 2, 2, 2 }))
                throw new Exception("Priorité");
            opt.mode = 3;
            Console.WriteLine("OK modes indépendants, texte identique, héritage, anciens profils");
            f.data = Read();
            f.page = 2;
            f.query.Text = "bas cote";
            if (f.rows.Items.Count != 1 || !f.draft.Text.StartsWith("/m LSPD"))
                throw new Exception("Recherche");
            f.query.Text = "";
            if (f.rows.Items.Count != 304 || f.data.Count(x => x.key != "-") != 9)
                throw new Exception("Données");
            foreach (var code in new[]
            {
                "1L12",
                "1 Lincoln 18",
                "ADAM 50",
                "1A12",
                "1G07",
                "GEORGE 07"
            }

            )
            {
                f.call.Text = code;
                if (f.unit != code.ToUpperInvariant() || f.kind == "")
                    throw new Exception(code);
            }

            f.Pick("A");
            if (f.unit != "")
                throw new Exception("ancienne unité");
            f.call.Text = "09";
            if (f.unit != "ADAM 09")
                throw new Exception("numéro");
            f.query.Text = "g03";
            if (!f.draft.Text.Contains("[george]"))
                throw new Exception("GEORGE");
            f.Pick("G");
            f.call.Text = "03";
            if (!f.draft.Text.Contains("GEORGE 03"))
                throw new Exception("G03");
            f.Pick("");
            if (vars.Any(kv => kv.Value != ""))
                throw new Exception("fin de vacation");
            f.query.Text = "v03";
            f.resumeDraft = true;
            f.call.Text = "1L12";
            f.FinishUnit();
            if (f.draft.SelectedText != "[zone]" || !f.draft.Text.Contains("1L12"))
                throw new Exception("Retour au brouillon");
            f.query.Text = "r11";
            f.Copy(f.draft.Text);
            if (f.draft.SelectedText != "[zone]" || !f.draft.Text.Contains("[nombre]"))
                throw new Exception("sélection");
            Console.WriteLine("OK indicatifs, changements, champs, recherche, 9 binds");
            var now = new DateTime(2026, 12, 25, 15, 0, 0);
            if (Recent("[14:58:10] ** [FREQ 1: CENTRAL] X dit: contrôle", now).IndexOf("r11") < 0 || Recent("[14:51:01] [Balise] Votre balise GPS est active", now) != "" || Detect("[SMS] X dit: avocat") != "" || Detect("[Casier] Vous avez pris : gilet") == "" || Detect("[OOC] X dit: contrôle") != "" || Detect("[MP] X dit: arme") != "")
                throw new Exception("Contexte");
            f.smart = true;
            f.last = "d01";
            f.copied = DateTime.Now;
            f.Suggest();
            f.Navigate(0);
            if (((Row)f.rows.SelectedItem).id != "d02")
                throw new Exception("Suite");
            for (int i = 2; i < f.pages.Length; i++)
            {
                f.Navigate(i);
                if (f.rows.Items.Count == 0)
                    throw new Exception("Groupe vide");
            }

            Console.WriteLine("Contexte, suite et catégories OK");
            f.last = "";
            f.rec = "v01 v02 c01 c09 c06 c05";
            f.why = "Suggestions de patrouille";
            f.Navigate(0);
            opt.chatKey = "T";
            long stamp = 1800000000;
            string sampleZone = "LS1|1800000000|Pershing Square|\n";
            if (ParseZone(sampleZone, stamp + 1) != "Pershing Square" ||
                ParseZone(sampleZone, stamp + 3) != "" || ParseZone(sampleZone, stamp - 5) != "" ||
                ParseZone("LS1|1800000000|/bad|\n", stamp) != "" || ParseZone("LS1|1800000000||\n", stamp) != "")
                throw new Exception("Position incorrecte");
            f.UseZone("Pershing Square");
            f.call.Text = "1L12";
            f.ApplyUnit();
            f.data = Read();
            f.query.Text = "p00";
            if (f.draft.Text != "/r 1L12, position actuelle : Pershing Square.") throw new Exception("Position radio");
            f.query.Text = "r04";
            if (!f.draft.Text.Contains("[lieu]")) throw new Exception("Destination");
            f.query.Text = "r11";
            if (!f.draft.Text.Contains("Pershing Square") || !f.draft.Text.Contains("[plaque]")) throw new Exception("Contrôle");
            f.query.Text = "p00";
            Console.WriteLine("OK quartier, position, contrôle, destination manuelle, données périmées");
            var saved = opt;
            opt = new Options();
            var cycle = opt.entries[0];
            cycle.text=kit[0].draw;
            cycle.alternate=kit[0].store;
            opt=Options.Parse(opt.Lines());
            if(Read()[0].msg!=kit[0].draw || !IsEquipment(opt.entries[0])) throw new Exception("Cycle A");
            Flip(cycle.id);
            if(Read()[0].msg!=kit[0].store || Read()[1].cat.Contains("2/2")) throw new Exception("Cycle B");
            Flip(cycle.id);
            if(Read()[0].msg!=kit[0].draw) throw new Exception("Cycle retour");
            opt=saved;
            if(ParseWeapon("W1|1800000000|24|\n",stamp)!="24" || ParseWeapon("W1|1800000000|24|\n",stamp+2)!="" ||
                ParseWeapon("W1|1800000000|/cmd|\n",stamp)!="" || ParseWeapon("W1|1800000000|-1|\n",stamp)!="-1")
                throw new Exception("Pont armes");
            if(f.ObserveWeapon(0,0)!=null || f.ObserveWeapon(29,200)!=null || f.ObserveWeapon(24,2400)!=null ||
                f.ObserveWeapon(24,5399)!=null || f.ObserveWeapon(24,5400)!=kit[0].draw ||
                f.ObserveWeapon(24,5500)!=null || f.ObserveWeapon(0,5600)!=null || f.ObserveWeapon(0,8600)!=null ||
                f.ObserveWeapon(0,10400)!=kit[0].store || f.ObserveWeapon(29,10600)!=null ||
                f.ObserveWeapon(-1,11600)!=null || f.ObserveWeapon(29,16000)!=null || f.ObserveWeapon(29,20000)!=null)
                throw new Exception("Transitions armes");
            foreach(var k in kit)
            {
                if(k.draw.Length>128 || k.store.Length>128 || !k.draw.StartsWith("/me ") || !k.store.StartsWith("/me "))
                    throw new Exception(k.name);
            }
            Console.WriteLine("OK cycles A/B, 8 modèles, molette, temporisation, interruption et rangement");
            var prior = opt;
            opt = new Options();
            for (int i=0; i<150; i++)
            {
                var a = NewBinding(opt.entries,null,"T");
                a.scene="papers";
                a.text="/r Test " + i + Environment.NewLine + "Suite.";
                opt.entries.Add(a);
            }
            opt.entries.RemoveAt(2);
            opt = Options.Parse(opt.Lines());
            f.data = Read();
            if (opt.entries.Count!=158 || f.data.Single(x=>x.key=="158").msg!=opt.entries.Last().text) throw new Exception("Profil étendu");
            foreach (var t in stages)
                foreach (var id in t.ids)
                    if (!f.data.Any(x=>x.id==id)) throw new Exception("Scène " + id);
            f.sceneBox.SelectedIndex=1;
            f.stepBox.SelectedIndex=3;
            if(f.rows.Items.Count!=158 || f.rows.Items.Cast<Row>().Any(x=>x.id=="r17")) throw new Exception("Scènes");
            f.query.Text="Test 149";
            if(f.rows.Items.Count!=1) throw new Exception("Recherche locale");
            opt=prior;
            f.data=Read();
            foreach (var row in f.data.Where(x=>x.id.StartsWith("l")))
            {
                var split=SplitChat(row.msg);
                if(split.Length<2 || split.Any(x=>x.Length>128 || (row.msg.StartsWith("/m ") && !x.StartsWith("/m ")))) throw new Exception("Séquence");
            }
            if (!SplitChat("/r Appel.\\nSuite.\\n/m Stop.".Replace("\\n",Environment.NewLine)).SequenceEqual(new[]{"/r Appel.","Suite.","/m Stop."}) || SplitChat(new string('a',128)).Length!=1) throw new Exception("Canal");
            // Plusieurs commandes à la suite : tout part dans l'ordre, tel qu'écrit.
            string chain="/me note la plaque.\r\n/v clock\r\n\r\nVous pouvez y aller.\r\n/r [unité] disponible.";
            if(!SplitChat(chain).SequenceEqual(new[]{"/me note la plaque.","/v clock","Vous pouvez y aller.","/r [unité] disponible."}) ||
               SplitChat("/r "+String.Join(" ",Enumerable.Repeat("appel",40))+"\n/v clock").Count(x=>x.StartsWith("/r "))!=2)throw new Exception("Suite de commandes");
            foreach(string wrong in new[]{"/me a\n/v "+new string('a',130),"/me a\n/r /v clock"})
            {
                bool denied=false;
                try{SplitChat(wrong);}catch(Exception){denied=true;}
                if(!denied || DraftSize(wrong)!="à vérifier")throw new Exception("Suite refusée");
            }
            if(DraftSize(chain)!="4 messages" || DraftSize("/v clock")!="8/128" || DraftSize(" ")!="vide")throw new Exception("Taille du brouillon");
            var chained=new Options();
            chained.entries[0].text=chain;
            if(Options.Parse(chained.Lines()).entries[0].text!=chain)throw new Exception("Suite enregistrée");
            string whole=File.ReadAllText(Local("Phrases.txt"));
            File.WriteAllText(Local("Phrases.txt"),whole.TrimEnd()+"\r\n-|Route|z77 suite|/me note la plaque.\\n/v clock\\n\r\n",new UTF8Encoding(true));
            if(Read().Single(x=>x.id=="z77").msg!="/me note la plaque.\r\n/v clock")throw new Exception("Suite dans une phrase");
            File.WriteAllText(Local("Phrases.txt"),whole,new UTF8Encoding(true));
            // Une réponse d'IA ne peut pas cacher une commande du serveur derrière une action.
            if(GoodPhrase("/me salue.\\n/v clock") || GoodPhrase("/v clock") || !GoodPhrase("/me salue."))throw new Exception("Suite venue d'une IA");
            Console.WriteLine("OK plusieurs commandes à la suite, ordre, refus et enregistrement");
            Console.WriteLine("OK 158 binds, 14 scènes, 54 étapes, séquences et canaux");
            f.Navigate(2);
            f.sceneBox.SelectedIndex=1;
            f.stepBox.SelectedIndex=3;
            for(int i=0;i<f.quickGroups.Length;i++)
            {
                f.quickGroup=i;
                f.PickGroup();
                var rendered=f.QuickLines("Auto OFF / Pistolet");
                if(rendered.Length!=10 || (i!=1 && f.quickGroups[i]!=MineGroup && f.quickGroups[i]!=RecentGroup && !rendered[2].StartsWith(">"))) throw new Exception("Menu rapide "+i);
            }
            if(f.stepBox.SelectedIndex!=3 || f.sceneBox.SelectedIndex!=1)throw new Exception("Scène modifiée");
            if(ParseWeapon("W2|1800000000|24|ok|\n",stamp)!="24" || ParseWeapon("W2|1800000000|24|typing|\n",stamp)!="-1"
                || Ready("1800000000",stamp+3)!="" || Ready("1800000000",stamp)!="yes")throw new Exception("Etat MoonLoader");
            Console.WriteLine("OK menu rapide, scènes préservées, signaux Lua et blocage chat");
            f.Configure(true);
            opt=Options.Parse(File.ReadAllLines(Local(@"Profils\Global.dispatch")));
            f.data=Read();
            f.quickGroup=0;
            f.PickGroup();
            if(opt.gap!=1000 || new Options().gap!=1000 || opt.delay!=160)throw new Exception("Temporisation Global");
            var rights=f.choices[8];
            if (NeedsPicker(rights) || ActionFor(rights)!=3 || IsPasteMode(3))throw new Exception("Envoi direct Alt+9");
            foreach(int mode in new[]{0,1,2,3})
            {
                opt.entries[8].action=mode;
                if(NeedsPicker(rights)!=(mode==0 || mode==1))throw new Exception("Sélection d’un passage");
            }
            opt.entries[8].action=-1;
            Console.WriteLine("OK Alt+9 sans confirmation, "+SplitChat(rights.msg).Length+" messages, sélection en collage manuel uniquement");
            if(f.data.Count!=304 || f.choices.Count!=9 || f.choices[0].id!="p00" || f.choices[7].id!="x35" ||
                f.choices[8].id!="l01" || SplitChat(f.choices[8].msg).Length<3)throw new Exception("Global");
            f.ClearScene();
            f.UseZone("Pershing Square");
            f.call.Text="";
            f.BeginForm(f.data.Single(x=>x.id=="r11"));
            f.FormKey(4);
            if(f.editing==null)throw new Exception("Champ obligatoire");
            f.edits["unité"]="1A12";
            f.edits["véhicule"]="Sultan noire";
            f.edits["plaque"]="LS-421";
            f.edits["nombre"]="2";
            f.FormKey(4);
            if(f.editing!=null || f.unit!="1A12" || !f.data.Single(x=>x.id=="c08").msg.Contains("LS-421") ||
                !f.data.Single(x=>x.id=="r14").msg.Contains("[nombre]") ||
                !f.data.Single(x=>x.id=="r11").msg.Contains("Pershing Square"))throw new Exception("Fiche contrôle");
            f.sceneUntil=DateTime.Now.AddSeconds(-1);
            f.RefreshRows();
            if(!f.data.Single(x=>x.id=="c08").msg.Contains("[plaque]"))throw new Exception("Expiration");
            foreach(var r in f.data.Where(x=>slot.IsMatch(x.template)))
            {
                f.BeginForm(r);
                if(f.FormLines().Length!=10)throw new Exception("Fiche "+r.id);
                f.EndForm();
            }
            if(!Detect("[FREQ 1: CENTRAL] X dit: accident").Contains("t15") || ValidValue("/q") || ValidValue("x\n/r"))throw new Exception("Contexte");
            Console.WriteLine("OK Global, 304 phrases, formulaires, partage plaque, isolation occupants, expiration");
            if(f.data.Select(r=>r.id).Distinct().Count()!=304 || stages.Length!=54)throw new Exception("Inventaire");
            if(Detect("[FREQ 1: CENTRAL] X dit: bodycam").IndexOf("e05")<0 || Detect("[OOC] X dit: bodycam")!="")throw new Exception("Guide");
            f.quickGroup=Array.IndexOf(f.quickGroups,"Équipement");
            f.PickGroup();
            f.ChangeSection(1);
            if(f.choices[f.cursor].id!="e07")throw new Exception("Étape insigne");
            f.ChangeSection(-1);
            f.quickGroup=3;
            f.PickGroup();
            f.cursor=3;
            f.NoteAction("e01");
            f.ToggleGear();
            if(f.choices[f.cursor].id!="e02")throw new Exception("Retour caméra");
            f.ToggleGear();
            if(f.quickGroup!=3 || f.cursor!=3)throw new Exception("Retour matériel");
            f.NoteAction("e02");
            f.ToggleGear();
            if(f.choices[f.cursor].id!="e01")throw new Exception("Début caméra");
            f.cameraDeclared=null;
            f.readingGuide=true;
            f.GuideKey(4);
            if(!f.readingGuide || f.QuickLines("")[1].IndexOf("Rien n’est envoyé")<0)throw new Exception("Guide privé");
            f.GuideKey(5);
            using(var pane=new PassiveMenu{ClientSize=new Size(661,347)})
            using(var bmp=new Bitmap(661,347))
            {
                pane.lines=f.QuickLines("Auto OFF / Pistolet").Concat(new[]{"list",f.choices[0].msg}).ToArray();
                pane.DrawToBitmap(bmp,new Rectangle(0,0,661,347));
                bmp.Save(Local("MenuCompact.png"));
            }
            using(var pane=new PassiveMenu())
            using(var bmp=new Bitmap(pane.Width,pane.Height))
            {
                pane.lines=f.QuickLines("Auto OFF / Pistolet").Concat(new[]{"list",f.choices[0].msg}).ToArray();
                pane.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                bmp.Save(Local("MenuRapide.png"));
                pane.lines=f.GuideLines().Concat(new[]{"guide",""}).ToArray();
                pane.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                bmp.Save(Local("Guide.png"));
                f.BeginForm(f.data.Single(x=>x.id=="r11"));
                pane.lines=f.FormLines().Concat(new[]{"form",Fill(f.editing.template,f.edits)}).ToArray();
                pane.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));
                bmp.Save(Local("Fiche.png"));
                f.EndForm();
            }
            f.sceneBox.SelectedItem="Équipement";
            f.stepBox.SelectedIndex=1;
            Console.WriteLine("OK guide privé, équipement, navigation par étape et rendu");
            f.BeginIdentity();
            f.edits["nom"]="Jordan MARTIN";
            f.edits["grade"]=ChangeCase("officier");
            f.edits["matricule"]="0042";
            f.edits["poste"]="Pershing Square";
            f.edits["unité"]="1G07";
            f.edits["numéro UPS"]="145";
            f.edits["collègue"]="A. Smith";
            f.FormKey(20);
            if(f.field!=4)throw new Exception("Page vacation");
            f.FormKey(4);
            f.EditIdentity(true);
            f.BeginIdentity();
            f.edits["grade"]="Annulé";
            f.FormKey(5);
            f.ClearScene();
            f.sceneValues["plaque"]="AB-123";
            f.sceneUntil=DateTime.Now.AddMinutes(9);
            f.SaveScene();
            using(var fresh=new Radio())
            {
                fresh.LoadIdentity();
                var restored=Read();
                if(!restored.Single(x=>x.id=="e07").msg.Contains("OFFICIER Jordan MARTIN") ||
                    !restored.Single(x=>x.id=="e07").msg.Contains("0042") || fresh.unit!="1G07" ||
                    fresh.IdentityValue("numéro UPS")!="145" || fresh.sceneValues["plaque"]!="AB-123" ||
                    Fill("[NOM] [GRADE]",vars)!="JORDAN MARTIN OFFICIER" || ChangeCase("équipe")!="ÉQUIPE")throw new Exception("Restauration");
                fresh.ClearScene();
                fresh.SaveIdentity(new Dictionary<string,string>{{"unité",""},{"collègue",""},{"numéro UPS",""}});
                fresh.LoadIdentity();
                if(fresh.unit!="" || fresh.IdentityValue("nom")!="Jordan MARTIN" || fresh.sceneValues.Count!=0 ||
                    fresh.IdentityValue("collègue")!="")throw new Exception("Fin de vacation");
            }
            f.AskAi(true);
            f.ShowAddons(true);
            f.ShowDebug(true);
            for(int i=0;i<250;i++)f.Event("essai "+i);
            string state=HideUser(f.DebugState()), home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if(f.events.Count!=200 || !f.events[0].EndsWith("essai 249") || f.debug!=null || !state.Contains("gta_sa.exe n’est pas lancé")
                || state.IndexOf(home,StringComparison.OrdinalIgnoreCase)>=0 || HideUser(home.ToUpperInvariant()+@"\x")!=@"%USERPROFILE%\x" || HideUser(home+".b")!=home+".b")throw new Exception("Debug : "+state);
            for(int i=0;i<3;i++)f.ShowSettings(i,true);
            Console.WriteLine("OK fiche personnelle, casse, validation, annulation et redémarrage");
            f.LoadIdentity();
            f.TopMost = false;
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-5000, -5000);
            f.Opacity = 0;
            f.Show();
            f.Refresh();
            using (var bitmap = new Bitmap(f.Width, f.Height))
            {
                f.DrawToBitmap(bitmap, new Rectangle(0, 0, f.Width, f.Height));
                bitmap.Save(Local("Apercu.png"));
            }
            opt.Save(Local("Binds.ini"));
            File.WriteAllText(Local("Favoris.txt"),"e07");
            File.WriteAllText(Local("Contexte.ini"),"off");
            File.WriteAllText(Local("Preferences.ini"),"1|1|7|0");
            using(var fresh=new Radio())
            {
                File.Delete(Local("Reglages.ini"));
                fresh.LoadPreferences();
                if(!fresh.autoWeapon || fresh.weaponSeconds!=7 || fresh.compact || fresh.smart || !fresh.resume || !fresh.memory)throw new Exception("Anciennes options");
                File.WriteAllText(Local("Reglages.ini"),"futur=42\r\nsuggestions=oui\r\narmes_secondes=99");
                fresh.LoadPreferences();
                if(fresh.autoWeapon || fresh.weaponSeconds!=3 || !fresh.compact || !fresh.smart)throw new Exception("Options par défaut");
                fresh.memory=false;
                fresh.weaponSeconds=4;
                fresh.SavePreferences();
                fresh.LoadPreferences();
                if(fresh.memory || fresh.weaponSeconds!=4 || !ReadPref("Reglages.ini").Contains("futur=42"))throw new Exception("Options gardées");
                fresh.LogUse(f.data[0],"rien",3,"Raccourci");
                if(fresh.uses.Count!=0 || File.Exists(Local("Usage.txt")))throw new Exception("Mémoire coupée");
                fresh.memory=true;
                fresh.SavePreferences();
            }
            string freq="[FREQ 1: CENTRAL] X dit: ";
            if(!Detect(freq+"braquage, renfort").Contains("b02") || !Detect(freq+"prise d'otages").Contains("n01")
                || !Detect(freq+"renfort").Contains("u05") || Detect(freq+"fin de braquage").Contains("b02")
                || Detect("[OOC] braquage")!="")throw new Exception("Radio scènes");
            for(int i=22;i<=24;i++)
            {
                f.PickSceneShortcut(i);
                if(f.quickKeys[i]!=55+i-22 || f.choices[0].id!=new[]{"b01","n01","p06"}[i-22]
                    || !f.QuickLines("")[2].StartsWith(">1"))throw new Exception("Navigation 7/8/9");
            }
            // Reprise du menu, y compris après un redémarrage.
            f.quickGroup=Array.IndexOf(f.quickGroups,"Renfort");
            f.PickGroup();
            f.cursor=4;
            string left=f.choices[4].id;
            f.KeepPlace();
            f.detour=true;
            f.quickGroup=0;
            f.PickGroup();
            f.KeepPlace();
            f.detour=false;
            using(var fresh=new Radio())
            {
                fresh.data=Read();
                fresh.LoadPlace();
                fresh.quickGroup=Array.IndexOf(fresh.quickGroups,fresh.placeGroup);
                fresh.PickGroup();
                fresh.RestorePlace();
                if(fresh.placeGroup!="Renfort" || fresh.choices[fresh.cursor].id!=left)throw new Exception("Reprise du menu");
                fresh.placeId="z99";
                fresh.placeLine=999;
                fresh.RestorePlace();
                if(fresh.cursor!=0)throw new Exception("Reprise d'une phrase disparue");
                fresh.ForgetPlace();
                fresh.LoadPlace();
                if(fresh.placeGroup!="")throw new Exception("Reprise effacée");
            }
            f.quickGroup=0;
            f.PickGroup();
            // Tout le contexte survit à un redémarrage, sauf si la reprise est coupée.
            var doubled=opt.entries.First(a=>a.alternate!="");
            var formerDraft=f.draft.Text;
            toggled.Clear();
            Flip(doubled.id);
            f.cameraDeclared=true;
            f.last="r11";
            f.copied=DateTime.Now;
            f.pending=new[]{"/r Suite un.","/r Suite deux."};
            f.pendingUntil=DateTime.Now.AddMinutes(5);
            f.Navigate(2);
            f.rows.SelectedIndex=5;
            string chosen=((Row)f.rows.SelectedItem).id;
            f.draft.Text="Une phrase\r\npas finie";
            f.SavePlace();
            toggled.Clear();
            using(var fresh=new Radio())
            {
                fresh.data=Read();
                fresh.LoadPlace();
                if(!toggled.Contains(doubled.id) || fresh.cameraDeclared!=true || fresh.last!="r11" || fresh.Next()=="" || !fresh.CanResume || fresh.pending.Length!=2)throw new Exception("Reprise du contexte");
                fresh.SavePlace();
                fresh.LoadPlace();
                fresh.RestoreEditor();
                if(fresh.page!=2 || ((Row)fresh.rows.SelectedItem).id!=chosen || fresh.draft.Text!="Une phrase\r\npas finie")throw new Exception("Reprise de l'éditeur");
                fresh.resume=false;
                fresh.pending=null;
                fresh.LoadPlace();
                if(fresh.placeGroup!="" || fresh.CanResume)throw new Exception("Reprise coupée");
            }
            toggled.Clear();
            f.cameraDeclared=null;
            f.pending=null;
            f.last="";
            f.draft.Text=formerDraft;
            Console.WriteLine("OK menu, éditeur, brouillon et contexte repris");
            // Ce qui est utilisé, comment, et ce qui en est tiré.
            f.memory=true;
            f.uses.Clear();
            Row stop=f.data.Single(r=>r.id=="r11"), papers=f.data.Single(r=>r.id=="4");
            for(int i=0;i<2;i++)
            {
                f.LogUse(stop,"/r 1L12, contrôle.",3,"Raccourci");
                f.LogUse(papers,"Vos papiers.\r\nMerci.",0,"Contrôle routier");
            }
            using(var fresh=new Radio())
            {
                fresh.data=f.data;
                fresh.LoadUsage();
                if(fresh.uses.Count!=4 || fresh.uses[1].text!="Vos papiers.\r\nMerci." || fresh.uses[1].from!="Contrôle routier" || fresh.uses[1].action!=0)throw new Exception("Mémoire relue");
                if(Habits(fresh.uses,"r11","")!="4" || Habits(fresh.uses,"","")!="" || Habits(fresh.uses,"z99","")!="")throw new Exception("Habitudes de suite");
                fresh.uses[0].heard=fresh.uses[2].heard="Braquage";
                if(Habits(fresh.uses,"","Braquage")!="r11")throw new Exception("Habitudes de scène");
                fresh.quickGroup=Array.IndexOf(fresh.quickGroups,RecentGroup);
                fresh.PickGroup();
                if(fresh.choices.Count!=2 || fresh.choices[0].id!="4" || fresh.choices[1].msg!="/r 1L12, contrôle." || !fresh.QuickLines("")[2].StartsWith(">1"))throw new Exception("Récentes");
                if(fresh.UsageLines(9).Count!=2 || !fresh.UsageLines(9).Any(l=>l.StartsWith("2 fois") && l.Contains("Braquage") && l.Contains("[plaque]")))throw new Exception("Résumé : "+String.Join(" / ",fresh.UsageLines(9)));
                File.AppendAllText(Local("Usage.txt"),"ligne coupée\t");
                fresh.LoadUsage();
                if(fresh.uses.Count!=4)throw new Exception("Mémoire abîmée");
                f.ShowSettings(1,true);
                fresh.ForgetUsage();
                if(fresh.uses.Count!=0 || File.Exists(Local("Usage.txt")))throw new Exception("Mémoire effacée");
            }
            // Une réponse radio ne retient ni l'appel entendu ni son auteur, et ne compte pas dans les habitudes.
            f.uses.Clear();
            for(int i=0;i<3;i++)f.LogUse(new Row{id="reponse",cat="Jean Tiers : braquage"},"/r Jean Tiers, reçu.",3,"Radio");
            if(f.uses.Any(u=>u.cat!=ReplyGroup) || f.UsageLines(9).Count!=0)throw new Exception("Réponse radio retenue");
            // Suite reprise après un redémarrage : même effet qu'un envoi terminé.
            f.uses.Clear();
            f.pending=new[]{"/r Fin."};
            f.pendingInfo=new[]{"r11","Radio","","Raccourci","oui","/r Début.\r\nFin."};
            f.pendingUntil=DateTime.Now.AddMinutes(5);
            f.SavePlace();
            using(var fresh=new Radio())
            {
                fresh.data=Read();
                fresh.LoadPlace();
                fresh.pendingDone();
                if(fresh.uses.Count!=1 || fresh.uses[0].text!="/r Début.\r\nFin." || fresh.uses[0].from!="Raccourci")throw new Exception("Suite terminée");
                // Le brouillon survit même si la phrase a quitté les suggestions.
                fresh.page=0;
                fresh.Filter();
                string away=fresh.data.First(r=>!fresh.rows.Items.Cast<Row>().Any(x=>x.id==r.id)).id;
                fresh.editorPlace=new[]{"0","","",away,"Pas fini"};
                fresh.RestoreEditor();
                if(((Row)fresh.rows.SelectedItem).id!=away || fresh.draft.Text!="Pas fini")throw new Exception("Brouillon hors liste");
                fresh.editorPlace=new[]{"0","","","x9999","Orphelin"};
                fresh.RestoreEditor();
                if(fresh.draft.Text!="Orphelin")throw new Exception("Brouillon sans phrase");
            }
            f.pending=null;
            f.pendingInfo=null;
            f.SavePlace();
            // Effacer vaut aussi pour ce qui reste dans le chat du jeu.
            string said="[02:10:00] Paul Morel dit: Bonsoir monsieur";
            if(OwnWords(said,"Paul Morel").Count!=1 || OwnWords(said,"Paul Morel",DateTime.Now.AddDays(1)).Count!=0)throw new Exception("Messages oubliés");
            f.uses.Clear();
            f.quickGroup=0;
            f.PickGroup();
            Console.WriteLine("OK phrases, rubriques et contexte retenus, récentes et habitudes");
            // Phrases écrites par une IA.
            string talk="[02:10:00] Paul Morel dit: Bonsoir, coupez le moteur.\n[02:10:05] Luc Petit dit: Je suis pressé moi.\n[02:10:09] (( Paul Morel dit: je reviens ))\n";
            var habits=OwnWords(talk,"Paul Morel");
            if(!habits.SequenceEqual(new[]{"Bonsoir, coupez le moteur."}))throw new Exception("Habitudes : "+String.Join(" / ",habits));
            if(!MergeWords(new List<string>{"a","b"},new List<string>{"a","c"}).SequenceEqual(new[]{"b","a","c"}))throw new Exception("Habitudes cumulées");
            var added=new List<string>();
            var ai=Options.Parse(opt.Lines());
            int already=ai.entries.Count;
            int refused=ReadAnswer("Voici tes phrases :\n```\nraccourci | catégorie | mots-clés | phrase\n--- | --- | --- | ---\n"+
                "- | Contrôle | r11 papiers | Bonsoir, vos papiers.\n| - | Contrôle | papiers | Bonsoir, vos papiers. |\n"+
                "Ctrl + F5 | Radio | dispo | /r [unité], dispo sur [zone].\nAlt + 1 | Radio | pause | /r [unité], en pause.\n"+
                "- | Admin | x | /quit maintenant\n- | Test | x | Un [crochet cassé\n```",new HashSet<string>(),added,ai);
            if(refused!=2 || added.Count!=1 || added[0]!="-|Mes phrases · Contrôle|papiers|Bonsoir, vos papiers.")throw new Exception("Réponse IA : "+refused+" "+String.Join(" / ",added));
            if(ai.entries.Count!=already+2 || ai.entries[already].Label!="Ctrl + F5" || ai.entries[already+1].Label=="Alt + 1" || !ai.entries[already+1].enabled)throw new Exception("Raccourcis IA");
            Options.Parse(ai.Lines());
            if(!AiRequest("","",habits,opt.entries,new List<string>()).Contains("coupez le moteur") || AiRequest("","",new List<string>(),opt.entries,new List<string>{"9 fois · Radio · test"}).Contains("Mes messages en jeu") || !AiRequest("","",new List<string>(),opt.entries,new List<string>{"9 fois · Radio · test"}).Contains("9 fois · Radio"))throw new Exception("Demande IA");
            string phrases=File.ReadAllText(Local("Phrases.txt")), shortcuts=File.ReadAllText(Local("Binds.ini"));
            var former=opt;
            f.AddPhrases(added,ai);
            f.quickGroup=Array.IndexOf(f.quickGroups,MineGroup);
            f.PickGroup();
            if(f.choices.Count!=1 || f.choices[0].msg!="Bonsoir, vos papiers." || !File.ReadAllText(Local("Phrases.txt")).StartsWith(phrases.TrimEnd()))throw new Exception("Ajout IA");
            File.WriteAllText(Local("Phrases.txt"),phrases,new UTF8Encoding(true));
            File.WriteAllText(Local("Binds.ini"),shortcuts,new UTF8Encoding(true));
            opt=former;
            f.data=Read();
            string gta=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"gta");
            Directory.CreateDirectory(gta);
            if(!InstallScript(gta).Contains("pas installé"))throw new Exception("MoonLoader absent");
            Directory.CreateDirectory(Path.Combine(gta,"moonloader"));
            File.WriteAllText(Path.Combine(gta,"moonloader","LSPD_menu.lua"),"");
            if(!InstallScript(gta).Contains("LSPD_menu.lua") || !SameFile(Local(@"MoonLoader\Dispatch.lua"),Path.Combine(gta,"moonloader","Dispatch.lua")))throw new Exception("Script MoonLoader");
            InstallScript(gta);
            if(File.ReadAllText(Local("MoonLoader.txt"))!=gta+"\r\n")throw new Exception("Dossier du jeu retenu");
            Console.WriteLine("OK phrases écrites par une IA, habitudes et script MoonLoader");
            // Notes, rapport et réponse radio.
            var clock=new DateTime(2026,1,1,2,20,0);
            var card=DispatchFacts("[02:19:55] [Nom complet]:{DEDEDE} Alex Martin\n[02:19:55] [Numéro de sécurité sociale]: 1111\n[02:19:55] [Permis de conduire]:{DEDEDE} {3FC62F}Oui",clock,DateTime.MinValue);
            if(card.Count!=2 || card["personne"]!="Alex Martin" || card["permis"]!="Oui" ||
               ActionFor(QueryRow("lookupPlate","/rechercherplaque [plaque]"))!=0)throw new Exception("Retour permis et recherche manuelle");
            using(var preview=new Radio())
            {
                preview.smart=true;
                preview.data=Read();
                var testRow=preview.data.Single(x=>x.id=="q08");
                var visual=VisualState("LV1|1800000000|V|Sultan rouge|nord|\n",1800000001);
                preview.ApplyFacts(preview.AutoFacts("",clock,visual));
                if(!preview.autoRows.Contains(testRow) || !testRow.msg.Contains("Sultan rouge") ||
                   !testRow.msg.Contains("[plaque]") || !testRow.msg.Contains("nord") ||
                   VisualState("LV1|1800000000|V|Sultan rouge|nord|\n",1800000003)!="")throw new Exception("Visuel véhicule");
                preview.ApplyFacts(preview.AutoFacts("",clock,"P|personne en course|est"));
                if(!preview.data.Single(x=>x.id=="q17").msg.Contains("personne en course") ||
                   !preview.data.Single(x=>x.id=="q14").msg.Contains("direction est") ||
                   !preview.data.Single(x=>x.id=="q23").msg.Contains("[personne]"))throw new Exception("Visuel piéton");
                preview.ApplyFacts(preview.AutoFacts("[02:19:55] [MDC] Modèle: Primo | Plaque: LS-123",clock,visual));
                if(!testRow.msg.Contains("Primo") || !testRow.msg.Contains("LS-123") || testRow.msg.Contains("Sultan"))throw new Exception("Priorité MDC");
                preview.sceneValues["véhicule"]="Buffalo";
                preview.sceneUntil=DateTime.Now.AddMinutes(2);
                preview.ApplyFacts(preview.AutoFacts("",clock,visual));
                if(!testRow.msg.Contains("Buffalo"))throw new Exception("Priorité saisie");
                preview.smart=false;
                if(preview.AutoFacts("",clock,visual).Count!=0)throw new Exception("Contexte désactivé");
            }
            Console.WriteLine("OK aperçu automatique, expiration, cible unique, priorité de la saisie et des fiches");
            string urgent="[02:19:15] {[ [LSPD] Tom_Doe (Officier III) a activé sa balise GPS (n°2). ]}\n"+
                "[02:19:21] ** [FREQ 1: CENTRAL] Tom_Doe (Officier III) dit: TIRS\n"+
                "[02:19:31] ** [FREQ 1: CENTRAL] Bob_Dupont (Officier) dit: prise de service.";
            if(!Replies(HeardRadio(urgent,clock,"X"),"Y")[0].msg.Contains("sur votre balise") ||
               District("sur Willwofield?")!="Willowfield")throw new Exception("Appel et balise");
            if(!Advice(Replies(HeardRadio(urgent,clock,"X"),"Y")[0]).Contains("radio libre") ||
                !Advice(f.data.Single(x=>x.id=="q12")).Contains("r20") ||
                !Advice(f.data.Single(x=>x.id=="q22")).Contains("Plaque") ||
                f.data.Any(x=>x.id.StartsWith("q") && Advice(x).Length>89))throw new Exception("Conseils radio");
            string vehicle="[02:19:47] [MDC] Modèle: Sultan | Couleur: noire | Plaque: LS-123 | Occupants: 2\n";
            var vehicleFields=DispatchFacts(vehicle,clock,DateTime.MinValue);
            if(vehicleFields["véhicule"]!="Sultan noire" || vehicleFields["plaque"]!="LS-123" || vehicleFields["nombre"]!="2"
                || DispatchFacts(vehicle+"[02:19:48] [RADAR] Plaque: ZZ-555",clock,DateTime.MinValue).ContainsKey("véhicule")
                || DispatchFacts(vehicle,clock,clock).Count!=0 || DispatchFacts(vehicle,clock.AddMinutes(3),DateTime.MinValue).Count!=0)
                throw new Exception("Fiches véhicule");
            var person=DispatchFacts("[02:19:30] [STATS] Nom: Hill | Prénom: Alex | Âge: 24 | Taille: 180 cm | Tenue: blouson noir\n"+
                "[02:19:31] [SMS] Plaque: TEST\n[02:19:32] [OOC] Nom: bidon",clock,DateTime.MinValue);
            if(person["personne"]!="Alex Hill" || !person["description"].Contains("24 ans") || person.ContainsKey("nom") ||
               person.ContainsKey("plaque"))throw new Exception("Champs RP");
            if(!Delivery(Step.Paste,true,true).Where(k=>k.flags==0).Select(k=>(int)k.key).SequenceEqual(new[]{35,16,36,17,86,13}) ||
               Delivery(Step.Paste,true,false).Any(k=>k.key==13) || Delivery(Step.Paste,false,false).Length!=4)
                throw new Exception("Collage groupé");
            Console.WriteLine("OK radio urgente, fiches isolées, expiration, brouillon conservé et envoi groupé");
            string heardChat="[02:18:00] ** [FREQ 1: CENTRAL] Jordan_Martin (Officier) dit: renfort à Ganton\n"+
                "[02:19:00] ** [FREQ 1: CENTRAL] Erik_Tandel (Inspecteur II) dit: Besoin de renfort vers East Los Santos\n"+
                "[02:19:30] ** [FREQ 1: CENTRAL] Paul_Morel (Inspecteur I) dit: reçu\n[02:19:40] John Doe{FFFFFF} dit: renfort";
            var heard=HeardRadio(heardChat,clock,"Paul MOREL");
            var answer=Replies(heard,"Morel");
            if(heard.sender!="Erik Tandel" || answer[0].msg!="/r Tandel de Morel, reçu, en route vers East Los Santos."
                || answer.Count!=6 || answer[1].msg!="/r Tandel de Morel, reçu.")throw new Exception("Réponse renfort : "+answer[0].msg);
            if(HeardRadio(heardChat,clock.AddMinutes(4),"Paul Morel")!=null || Replies(null,"x").Count!=0)throw new Exception("Radio périmée");
            var beacon=Replies(HeardRadio("[02:19:35] {[ [LSPD] Hugo_Petit (Officier probatoire) a activé sa balise GPS (n°1). ]}\r\n",clock,"X"),"Morel");
            if(!beacon[0].msg.EndsWith("en route sur votre balise."))throw new Exception("Balise");
            if(Replies(new Call{sender="Erik Tandel",text="Merci d'arrêter avec vos balises !"},"Morel")[0].msg!="/r Tandel de Morel, reçu.")throw new Exception("Radio simple");
            // Appels tels que les joueurs les passent : message coupé, officier à terre, indicatif de celui qui parle.
            var cut=HeardRadio("[02:19:10] ** [FREQ 1: CENTRAL] Tom_Doe (Officier) dit: U12, besoin de renfort, on est deux sur\n[02:19:10] Willow.\n[02:19:10] * Bob Dupont court.\n",clock,"X");
            if(cut.place!="Willowfield" || !cut.text.EndsWith("sur Willow."))throw new Exception("Radio coupée : "+cut.text);
            var down=new Call{sender="Tom Doe",text="U12 Officier à terre sur Idlewood, demande d'une unité médicalisé",place="Idlewood"};
            if(Replies(down,"Morel")[0].msg!="/r Doe de Morel, reçu, en route vers Idlewood." || !Detect("[FREQ 1: CENTRAL] X dit: "+down.text).StartsWith("Secours") ||
               Detect("[FREQ 1: CENTRAL] X dit: Doe de Morel, reçu, en route sur votre balise.")!="")throw new Exception("Officier à terre");
            if(Replies(new Call{sender="Tom Doe",text="L12 pour la SAM14 parlez."},"Morel")[0].msg!="/r Doe de Morel, transmettez." ||
               !Replies(new Call{sender="Tom Doe",text="Morel pour Doe, vous êtes où ?"},"Morel")[0].msg.Contains("[zone]"))throw new Exception("Interpellation radio");
            string later="\n[02:19:20] ** [FREQ 1: CENTRAL] Tom_Doe (Officier) dit: ";
            if(HeardRadio(later+"besoin de renfort"+later+"Ici Union 12, débute la patrouille depuis\n[02:19:20] Market.",clock,"X").text!="besoin de renfort")throw new Exception("Annonce de service");
            foreach(var pair in new Dictionary<string,string>{{"Ici Union 12 composé de deux agents","UNION 12"},{"L12 pour la SAM14 parlez","SAM14"},{"Supervision de U12, départ","U12"},
                {"1L12 contrôle d'un véhicule","1L12"},{"LINCOLN14, à toutes les unités","LINCOLN14"},{"Doe de Morel, reçu",""}})
                if(SpokenUnit(pair.Key)!=pair.Value)throw new Exception("Indicatif entendu : "+pair.Key);
            Console.WriteLine("OK appels radio coupés, officier à terre, interpellation et indicatifs");
            string tower="[02:12:36] [Tour de Contrôle au 911]: De: 555 - 0100\n[02:12:36] [Localisation] Main Street, Commerce, 206, Los Santos\n"+
                "[02:12:36] [Description]: La propriété est en train d'être cambriolée !\n";
            var emergency=Heard911(tower,clock);
            if(emergency.place!="Main Street, Commerce" || !emergency.text.StartsWith("La propriété") ||
                Replies(emergency,"Morel")[0].msg!="/r Supervision de Morel, je prends l'appel à Main Street, Commerce.")throw new Exception("Appel 911");
            if(Heard911("[02:12:36] [Localisation de l'appel]: Rosemont Avenue, Jefferson\n",clock).place!="Rosemont Avenue, Jefferson"
                || Heard911(tower,clock.AddMinutes(5))!=null || !Detect("[02:12:36] [Localisation] Main Street, Commerce").Contains("h01"))throw new Exception("Formats 911");
            string source;
            string fixedUnit="[03:02:07] { [LSPD] Paul_Morel (Inspecteur I) a fixe son unité a \"1H07\" }\n[03:02:17] { [LSPD] Paul_Morel (Inspecteur I) a fixe son unité a \"H07\" }\n"+
                "[03:02:57] { [LSPD] Marc_Lenoir (Sergent I) a fixe son unité a \"H08\" }\n";
            if(ServerUnit(fixedUnit,"Paul Morel",out source)!="H07" || ServerUnit(fixedUnit,"X",out source)!="")throw new Exception("Indicatif serveur");
            var mine=OwnLines("[02:10:00] * Paul Morel ouvre la portière et\n[02:10:00] recule.\n[02:11:00] Paul Morel dit: Bonsoir\n"+
                "[02:12:00] ** [FREQ 1: CENTRAL] Paul_Morel (Inspecteur I) dit: reçu\n[02:12:00] ** [FREQ 1: CENTRAL] X_Y (Z) dit: ok\n"+
                "[02:13:00] Paul Morel dit: Vous avez le droit de garder le silence.\n",clock,clock.AddMinutes(-30),"Paul Morel");
            if(mine.Count!=3 || mine[0].Value!="Action : ouvre la portière et recule." || mine[1].Value!="Radio : reçu")throw new Exception("Déroulé du chat");
            f.quickGroup=Array.IndexOf(f.quickGroups,ReplyGroup);
            f.PickGroup();
            if(f.choices.Count!=37 || ServiceCalls("Inspecteur","Morel")[0].msg!="/r Ici l'inspecteur Morel, prise de service, en attente d'affectation." ||
               ServiceCalls("Sergent","X")[1].msg!="/r Ici [unité], composé du sergent X et de [collègue]. Début de patrouille depuis [zone]." ||
               ServiceCalls("","X")[3].msg!="/r Ici X, fin de service. Bonne soirée à tous.")throw new Exception("Radio vide");
            f.ChangeSection(1);
            if(f.choices[f.cursor].id!="q07" || f.QuickLines("")[2].IndexOf("refus")<0)throw new Exception("Page poursuite");
            f.ChangeSection(-1);
            if(f.quickKeys.Any(k=>k>=112 && k<=123) || f.quickKeys.Distinct().Count()!=f.quickKeys.Length ||
               !new[]{8,9,6,10,17,18,21}.Select(i=>(char)f.quickKeys[i]).SequenceEqual("XIKJMHP") ||
               !new[]{8,9,6,10,17,18,21,26,27,28,11,25}.All(i=>f.IsTextShortcut(i)) || f.IsTextShortcut(7))
                throw new Exception("Navigation sans touches de fonction");
            Console.WriteLine("OK touches F1-F12 libres, lettres en saisie et Alt+L");
            if(f.quickKeys[26]!=78 || f.quickKeys[27]!=82 || f.quickKeys[28]!=67)throw new Exception("Touches N, R et C");
            f.ClearScene();
            f.UseZone("Idlewood");
            f.BeginNotes();
            if(f.edits["lieu"]!="Idlewood" || f.edits["heure"]=="")throw new Exception("Notes proposées");
            f.edits["personne"]="Marcus Hill";
            f.edits["plaque"]="LS-777";
            f.FormKey(4);
            if(f.editing!=null || f.noteForm || !f.data.Single(x=>x.id=="c08").msg.Contains("LS-777"))throw new Exception("Plaque notée");
            f.UseZone("");
            f.RefreshRows();
            if(!f.data.Single(x=>x.id=="r20").msg.Contains("[lieu]"))throw new Exception("Lieu non confirmé");
            f.BeginForm(f.data.Single(x=>x.id=="r20"));
            if(f.edits["lieu"]!="Idlewood")throw new Exception("Lieu proposé");
            f.EndForm();
            f.NoteSent("Vous avez le droit de garder le silence.");
            f.notes.Clear();
            f.journal.Clear();
            f.LoadNotes();
            string report=f.ReportText();
            if(!report.Contains("Personne : Marcus Hill") || !report.Contains("Plaque : LS-777") || !report.Contains("Saisies : À compléter")
                || !report.Contains("Droits lus : oui") || f.journal.Count!=1)throw new Exception("Rapport : "+report);
            f.notesEdit=DateTime.Now.AddHours(-3);
            f.RefreshRows();
            if(!f.data.Single(x=>x.id=="c08").msg.Contains("[plaque]"))throw new Exception("Plaque ancienne");
            if(!f.NewScene() || f.notes.Count!=0 || f.journal.Count!=0 || Directory.GetFiles(Local("Rapports")).Length!=1
                || !File.ReadAllText(Directory.GetFiles(Local("Rapports"))[0]).Contains("LS-777"))throw new Exception("Rapport archivé");
            Console.WriteLine("OK bloc-notes, rapport, archivage et réponse radio");
            var trio=new[]{"un","deux","trois"};
            if(!Remaining(trio,1,0,false).SequenceEqual(new[]{"deux","trois"}) || !Remaining(trio,1,2,false).SequenceEqual(new[]{"deux","trois"})
                || !Remaining(trio,1,2,true).SequenceEqual(new[]{"trois"}) || !Remaining(trio,1,0,true).SequenceEqual(new[]{"deux","trois"})
                || Remaining(trio,2,2,true).Length!=0)throw new Exception("Reste de la suite");
            if(!TimedOut(0,0,2201) || TimedOut(1,0,60000) || !TimedOut(1,1,2201) || TimedOut(1,2,2200))throw new Exception("Attente touches");
            f.pending=trio;
            f.pendingUntil=DateTime.Now.AddMinutes(1);
            if(f.quickKeys[25]!=48 || !f.QuickLines("")[9].Contains("reste 3"))throw new Exception("Reprise affichée");
            f.pendingUntil=DateTime.Now.AddSeconds(-1);
            if(f.CanResume || f.QuickLines("")[9].Contains("reste"))throw new Exception("Reprise expirée");
            f.pendingUntil=DateTime.Now.AddMinutes(1);
            f.ClearScene();
            if(f.CanResume)throw new Exception("Reprise après nouvelle scène");
            if(GoodReply("a","a") || GoodReply("a","") || GoodReply("a","b\n") || GoodReply("a",new string('b',129)) || !GoodReply("a","à"))throw new Exception("Réponse du correcteur");
            f.undoFrom="corrigé"; f.undoTo="corriger";
            if(f.TakeUndo("corrigé")!="corriger" || f.TakeUndo("corrigé")!=null)throw new Exception("Annulation unique");
            f.undoFrom="corrigé"; f.undoTo="corriger";
            if(f.TakeUndo("corrigé !")!=null || f.undoFrom!=null)throw new Exception("Annulation d'une ligne modifiée");
            {
                f.StartCorrector(Local("Correcteur"));
                Func<Func<bool>,bool> until=ok=>{for(int i=0;i<200 && !ok();i++)System.Threading.Thread.Sleep(50);return ok();};
                if(!until(()=>f.correctorReady) || !f.AskCorrector("il a pas respecter l'arrêt") || !until(()=>f.corrected!=null)
                    || f.corrected!="il a pas respecté l'arrêt")throw new Exception("Correcteur : "+f.corrected);
                f.StopCorrector();
                if(!f.corrector.WaitForExit(5000))throw new Exception("Arrêt du correcteur");
                Console.WriteLine("OK correcteur, accents et arrêt");
            }
            Console.WriteLine("OK suite en pause, reste à envoyer, expiration et nouvelle scène");
            Console.WriteLine("OK navigation 7/8/9 et aperçu des trois scènes");
            f.quickGroup=Array.IndexOf(f.quickGroups,"Renfort");
            f.PickGroup();
            if(f.choices.Any(r=>r.id=="u01") || f.SectionEnd()!=6)throw new Exception("Doublon compact");
            f.ChangeSection(1);
            if(f.choices[f.PageStart()].id!="u05" || !f.QuickLines("")[2].StartsWith(">1"))throw new Exception("En route");
            f.ChangeSection(1);
            if(f.choices[f.PageStart()].id!="u09")throw new Exception("Arrivée");
            f.compact=false;
            f.PickGroup();
            if(!f.choices.Any(r=>r.id=="u01"))throw new Exception("Mode complet");
            var personal=File.ReadAllLines(Local("Phrases.txt")).Where(l=>!System.Text.RegularExpressions.Regex.IsMatch(l,@"^-\|[^|]*\|[bnu]\d\d\b")).ToList();
            personal.Add("-|Personnel|b01 local|Ma phrase");
            File.WriteAllLines(Local("Phrases.txt"),personal.ToArray());
            var merged=Read(false);
            if(merged.Count!=304 || merged.Single(r=>r.id=="b01").msg!="Ma phrase" || !merged.Any(r=>r.id=="n16"))
                throw new Exception("Fusion personnalisée");
            Console.WriteLine("OK préférences ON/OFF, scènes radio, étapes compactes et fusion personnalisée");
            File.AppendAllText(Local("Phrases.txt"),"\r\n# personnalisation");
            File.WriteAllText(Local(@"Profils\Global.dispatch"),"profil modifié");
            File.WriteAllText(Local(@"Profils\Local.dispatch"),"profil personnel");
            string backup=InstallDefaults("test-v2");
            foreach(string name in new[]{"Reglages.ini","Preferences.ini","Binds.ini","Favoris.txt","Contexte.ini","Identite.ini","Phrases.txt",@"Profils\Global.dispatch",@"Profils\Local.dispatch"})
                if(!File.ReadAllBytes(Local(name)).SequenceEqual(File.ReadAllBytes(Path.Combine(backup,name))))
                    throw new Exception("Migration : "+name);
            if(InstallDefaults("test-v2")!="" || !ReadPref("Phrases.txt").Contains("personnalisation") ||
                ReadPref(@"Profils\Global.dispatch")!="profil modifié")throw new Exception("Mise à jour répétée");
            // Mise à jour des phrases : seules les lignes jamais modifiées suivent la nouvelle version.
            var next=MergePhrases(
                new[]{"# à moi","1|Contrôle|stop|Arrête-toi.","-|Radio|r01 dispo|Dispo.","-|Radio|r02 pause|Ma pause.","-|Moi|sans code|Ma phrase."},
                new[]{"1|Contrôle|stop|Arrête-toi.","-|Radio|r01 dispo|Dispo.","-|Radio|r02 pause|Pause.","-|Radio|r03 retiré|Retiré."},
                new[]{"1|Contrôle|stop|Stop.","-|Radio|r01 dispo|De retour.","-|Radio|r02 pause|En pause.","-|Radio|r03 retiré|Revenu ?","-|Radio|r04 neuf|Neuf."});
            if(!next.SequenceEqual(new[]{"# à moi","1|Contrôle|stop|Stop.","-|Radio|r01 dispo|De retour.","-|Radio|r02 pause|Ma pause.","-|Moi|sans code|Ma phrase.","-|Radio|r04 neuf|Neuf."}))
                throw new Exception("Fusion : "+String.Join(" / ",next));
            string current=File.ReadAllText(Local("Phrases.txt")), shipped=File.ReadAllText(Local(@"Modeles\Phrases.txt"));
            File.WriteAllText(Local("Phrases-origine.txt"),shipped.Replace("-|Équipement · Caméra piéton · Début|e01","-|Ancien|e01"),new UTF8Encoding(true));
            InstallDefaults("test-v2");
            if(File.ReadAllText(Local("Phrases-origine.txt"))!=shipped || !File.ReadAllText(Local("Phrases.txt")).Contains("Ma phrase"))throw new Exception("Origine suivie");
            WritePhrases(null);
            if(File.ReadAllText(Local("Phrases.txt")).Contains("|b01 local|") || !File.ReadAllText(Local("Phrases.txt")).Contains("# personnalisation"))throw new Exception("Phrases d'origine");
            File.WriteAllText(Local("Phrases.txt"),current,new UTF8Encoding(true));
            // Ancien dossier : réglages dans Donnees ou à côté du programme, profils .lspd. Il n'est jamais modifié.
            string old=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ancien");
            foreach(string sub in new[]{"Donnees","Profils","Rapports","Correcteur"})Directory.CreateDirectory(Path.Combine(old,sub));
            File.WriteAllText(Path.Combine(old,"Identite.ini"),"nom=Paul Ancien");
            File.WriteAllText(Path.Combine(old,"Phrases.txt"),"périmé");
            File.WriteAllText(Path.Combine(old,"Donnees","Phrases.txt"),current+"\r\n# ancien dossier");
            File.WriteAllText(Path.Combine(old,"Donnees","Binds.ini"),File.ReadAllText(Local("Binds.ini")));
            File.WriteAllText(Path.Combine(old,"Correcteur","Mots.txt"),"boulanjer");
            File.WriteAllText(Path.Combine(old,"Profils","Vieux.lspd"),"vieux profil");
            File.WriteAllText(Path.Combine(old,"Rapports","Rapport-1.txt"),"rapport");
            File.WriteAllText(Path.Combine(old,"Autre.ini"),"autre");
            var untouched=Directory.GetFiles(old,"*",SearchOption.AllDirectories);
            f.ReplaceData(Path.Combine(old,"Donnees"));
            if(f.IdentityValue("nom")!="Paul Ancien" || !ReadPref("Phrases.txt").Contains("ancien dossier") || ReadPref("Mots.txt")!="boulanjer"
                || ReadPref(@"Profils\Vieux.dispatch")!="vieux profil" || ReadPref(@"Rapports\Rapport-1.txt")!="rapport" || File.Exists(Local("Autre.ini"))
                || !Directory.GetFiles(old,"*",SearchOption.AllDirectories).SequenceEqual(untouched))throw new Exception("Ancien dossier repris");
            // Rien ne reste des données précédentes, et une seule question par ancien dossier.
            if(File.Exists(Local("Reglages.ini")) || File.Exists(Local("Favoris.txt")))throw new Exception("Mélange de données");
            if(!OldDataBeside(old))throw new Exception("Ancien dossier non signalé");
            RememberFolder(old);
            if(OldDataBeside(old))throw new Exception("Ancien dossier signalé deux fois");
            string kept=ReadPref("Phrases.txt"), name1=ReadPref("Identite.ini");
            File.Delete(Local("Mots.txt"));
            File.WriteAllText(Path.Combine(old,"Donnees","Phrases.txt"),"illisible");
            bool failed=false;
            try{f.ReplaceData(old);}catch(Exception){failed=true;}
            if(!failed || ReadPref("Phrases.txt")!=kept || ReadPref("Identite.ini")!=name1 || File.Exists(Local("Mots.txt")))throw new Exception("Retour après une reprise ratée");
            failed=false;
            try{f.ReplaceData(Path.Combine(old,"Rapports"));}catch(IOException){failed=true;}
            if(!failed || ReadPref("Phrases.txt")!=kept)throw new Exception("Dossier sans données");
            // Phrases.txt supprimé : seules les phrases reviennent. Autre encodage : le fichier n'est pas touché.
            File.Delete(Local("Phrases.txt"));
            InstallDefaults("test-v3");
            if(!SameFile(Local("Phrases.txt"),Local(@"Modeles\Phrases.txt")) || ReadPref("Identite.ini")!=name1)throw new Exception("Phrases supprimées");
            var ansi=Encoding.GetEncoding(1252).GetBytes("-|Moi|m01|Arrêté.\r\n");
            File.WriteAllBytes(Local("Phrases.txt"),ansi);
            File.WriteAllText(Local("Phrases-origine.txt"),"ancienne");
            InstallDefaults("test-v4");
            if(!File.ReadAllBytes(Local("Phrases.txt")).SequenceEqual(ansi) || ReadPref("Phrases-origine.txt")!="ancienne")throw new Exception("Encodage");
            File.WriteAllText(Local("Phrases.txt"),kept,new UTF8Encoding(true));
            Console.WriteLine("OK données hors du programme, phrases mises à jour sans toucher aux tiennes, ancien dossier repris");
            Console.WriteLine("OK installation neuve, sauvegarde automatique, profils modifiés préservés, pas de doublon");
        }
    }
}

static class Checks
{
    [STAThread]
    static void Main()
    {
        if (!Environment.GetCommandLineArgs().Contains("--test"))
            throw new InvalidOperationException("Run with --test.");
        Radio.RunTests();
    }
}
