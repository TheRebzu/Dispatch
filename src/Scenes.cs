using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Radio
{
    class Stage
    {
        public string code, scene, name;
        public string[] ids;
        public Stage(string code, string scene, string name, string ids)
        {
            this.code = code;
            this.scene = scene;
            this.name = name;
            this.ids = ids.Split(' ');
        }
        public string Label { get { return scene + "   /   " + name; } }
    }

    static readonly Stage[] stages = {
        new Stage("stop", "Contrôle routier", "Sommations", "1 x13 2 3 x14 x15 l02 t01"),
        new Stage("plate", "Contrôle routier", "Annonce radio", "q21 q20 q22 q23 v03 c06 c07 r11 v04 c08 r12"),
        new Stage("papers", "Contrôle routier", "Contact et papiers", "x32 x20 4 x21 c13 5 t02 t03"),
        new Stage("end", "Contrôle routier", "Restitution et fin", "c14 x36 x22 6 r13 t04 t05"),
        new Stage("foot", "Contrôle piéton", "Prise de contact", "x32 x19 l03 t06 t07"),
        new Stage("foothelp", "Contrôle piéton", "Appui et départ", "v06 r23 r28 r02 t08"),
        new Stage("chase", "Poursuite", "Refus et départ", "q07 q08 r17 r23 r30 x17"),
        new Stage("track", "Poursuite", "Suivi radio", "q09 q10 q11 q15 q22 r18 r19 r31 r32 t09 t10"),
        new Stage("lost", "Poursuite", "Perte ou abandon", "q12 q14 q16 r20 r21 r28"),
        new Stage("halt", "Poursuite", "Immobilisation", "q13 r22 2 x15 x16 7 t11"),
        new Stage("secure", "Interpellation", "Mise en sécurité", "7 x24 x23 x35 i03 r35 t29"),
        new Stage("search", "Interpellation", "Palpation et effets", "i01 i02 i06 t12 t13 h22 h23"),
        new Stage("rights", "Interpellation", "Lecture des droits", "x25 d01 l01 d02 d03 d04 d05 d06"),
        new Stage("lawyer", "Interpellation", "Réponse et avocat", "d07 d08 d09 d10 d11 d12"),
        new Stage("ride", "Interpellation", "Transport et remise", "e13 i04 i05 r36 r37 e14 r38 t14"),
        new Stage("traffic", "Accident", "Balisage", "r14 8 x18 x26 r16 l04 t15"),
        new Stage("care", "Accident", "Victimes et secours", "x30 x31 r27 9 s05 s06 t16"),
        new Stage("tow", "Accident", "Témoins et dépannage", "x27 x34 r33 r15 t17"),
        new Stage("george", "Anti-gangs", "Briefing GEORGE", "c16 g01 g02 g03 g04"),
        new Stage("observe", "Anti-gangs", "Observation", "g05 g07 g10 g20 g26 g27 g28 t19"),
        new Stage("contact", "Anti-gangs", "Contact terrain", "g06 g14 e08 g15 g16 g17 g18 g19 t18 h21"),
        new Stage("crowd", "Anti-gangs", "Groupe et appui", "g08 g09 g11 g31 g32"),
        new Stage("intel", "Anti-gangs", "Entretien et bilan", "g21 g22 g23 g24 g25 g29 g30 g12 g13 t20"),
        new Stage("complaint", "Enquête", "Plainte", "p01 p02 p03 p04 p05"),
        new Stage("witness", "Enquête", "Témoignage", "q17 q18 q19 x27 x34 x28 x29 c15 r33 r31 r32 t21"),
        new Stage("hearing", "Enquête", "Audition", "a01 a02 a03 a04 a05 a06 a07 t23"),
        new Stage("proof", "Enquête", "Scellés", "s01 s02 s03 s04 r34 t22"),
        new Stage("help", "Renfort", "Demander", "p06 u01 u02 u03 u04 c09 r23"),
        new Stage("respond", "Renfort", "En route", "u05 u06 u07 u08 r04 c10"),
        new Stage("onsite", "Renfort", "Sur place et relève", "u09 u10 t24 u11 u12 v06 r05"),
        new Stage("danger", "Renfort", "Urgence", "r24 r25 r26 r27 r30"),
        new Stage("perimeter", "Renfort", "Périmètre et fin", "r29 8 x26 r28 c11 t25 t26"),
        new Stage("start", "Patrouille", "Prise de service", "q01 q02 v01 c01 c02 r01 v02 r02 t27"),
        new Stage("radio", "Patrouille", "Liaison radio", "q03 q04 q05 q06 q24 p00 p06 v05 x33 r03 r06 c12 r10"),
        new Stage("break", "Patrouille", "Pause et relève", "c03 c04 v07 r07 r09"),
        new Stage("off", "Patrouille", "Fin de service", "c05 v08 r08 t28"),
        new Stage("partner", "Patrouille", "Entre collègues", "h07 h08 h09"),
        new Stage("local", "Patrouille", "Vie du quartier", "h10 h11 h12 h13"),
        new Stage("call", "Appel 911", "Premier contact", "r05 h01 h02 h03 h06"),
        new Stage("follow", "Appel 911", "Suivi de l’appel", "h21 h24 h04 h05 r02"),
        new Stage("body", "Équipement", "Caméra piéton", "e01 e02 e03 e04 e05 e06"),
        new Stage("badge", "Équipement", "Insigne", "e07 e08 x32"),
        new Stage("ups", "Équipement", "Patrouilleuse", "e09 e10 e11 e12 e13 e14"),
        new Stage("dash", "Équipement", "Vidéo et identification", "e15 e16 e17"),
        new Stage("public", "Relations", "Public et presse", "h21 h16 h15 h14"),
        new Stage("command", "Relations", "Hiérarchie", "h17 h18 h25"),
        new Stage("county", "Relations", "Autres services", "h19 h20"),
        new Stage("alert", "Braquage", "Appel et arrivée", "b01 b02 u09 b03 b04 b05"),
        new Stage("people", "Braquage", "Civils et témoins", "b06 b07 b08 b09 b10 r27"),
        new Stage("report", "Braquage", "Bilan", "b11 b12 r28 c11"),
        new Stage("talk", "Négociation", "Contact", "n01 n02 n03 n04"),
        new Stage("hostages", "Négociation", "Otages et soins", "n05 n06 n07 n08"),
        new Stage("terms", "Négociation", "Demandes", "n09 n10 n11 n12"),
        new Stage("resume", "Négociation", "Reprise et sortie", "n13 n14 n15 n16 b09")
    };

    ComboBox sceneBox, stepBox;
    bool InScene { get { return sceneBox != null && sceneBox.SelectedIndex > 0; } }
    IEnumerable<Stage> ActiveStages()
    {
        return stages.Where(s => s.scene == sceneBox.Text && (stepBox.SelectedIndex <= 0 || stepBox.Text == s.name));
    }

    List<Row> SceneRows(List<Row> matches, IEnumerable<Stage> selection=null)
    {
        var result = new List<Row>();
        var byId = matches.ToLookup(r => r.id);
        var custom = opt.entries.Where(a => a.scene != "").ToDictionary(a => a.id, a => a.scene);
        foreach (var step in selection ?? ActiveStages())
        {
            foreach (var id in step.ids)
                if (!custom.ContainsKey(id)) result.AddRange(byId[id]);
            foreach (var a in custom.Where(pair => pair.Value == step.code))
                result.AddRange(byId[a.Key]);
        }
        return result.Distinct().ToList();
    }

    ComboBox SceneCombo(string name)
    {
        var box=new ComboBox { AccessibleName=name, FlatStyle=FlatStyle.Flat, BackColor=panel,
            ForeColor=ForeColor, DropDownStyle=ComboBoxStyle.DropDownList, DrawMode=DrawMode.OwnerDrawFixed, ItemHeight=22 };
        // Windows ignores BackColor on a closed list unless the text is drawn here.
        box.DrawItem+=(s,e)=>{
            using(var brush=new SolidBrush((e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0?sel:panel))e.Graphics.FillRectangle(brush,e.Bounds);
            if(e.Index>=0)TextRenderer.DrawText(e.Graphics,box.GetItemText(box.Items[e.Index]),box.Font,e.Bounds,box.Enabled?ForeColor:muted,
                TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
            if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
        };
        return box;
    }
    void BuildScenes()
    {
        sceneBox = SceneCombo("Situation");
        stepBox = SceneCombo("Étape");
        sceneBox.Items.Add("Toutes les scènes");
        sceneBox.Items.AddRange(stages.Select(s=>s.scene).Distinct().ToArray());
        sceneBox.SelectedIndex = 0;
        stepBox.Items.Add("Toutes les étapes");
        stepBox.SelectedIndex = 0;
        stepBox.Enabled = false;
        Add(sceneBox,205,82,184,28);
        Add(stepBox,398,82,202,28);
        sceneBox.SelectedIndexChanged += (s,e) => {
            page = 2;
            stepBox.Items.Clear();
            stepBox.Items.Add("Toutes les étapes");
            stepBox.Items.AddRange(stages.Where(x=>x.scene==sceneBox.Text).Select(x=>x.name).ToArray());
            stepBox.Enabled = InScene;
            stepBox.SelectedIndex = 0;
        };
        stepBox.SelectedIndexChanged += (s,e) => {
            if (stepBox.SelectedIndex < 0) return;
            query.Clear();
            Filter();
            query.Focus();
        };
    }

    void ResumeScene()
    {
        var row = rows.SelectedItem as Row;
        string typed = draft.Text;
        bool changed = typed != original;
        if (!InScene && page == 0 && !smart) page = 2;
        Filter();
        Reselect(row == null ? "" : row.id, changed ? typed : null);
        query.Focus();
        query.SelectAll();
    }
}
