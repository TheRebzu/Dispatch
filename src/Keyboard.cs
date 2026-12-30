using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

partial class Radio
{
    // Stable identifiers for settings, translated key labels for the current layout.
    static readonly Dictionary<int, string> Keyboard = BuildKeyboard();
    static readonly string[] KeyNames = Keyboard.Values.ToArray();
    static Dictionary<int, string> BuildKeyboard()
    {
        var keys = new Dictionary<int, string>();
        foreach (char c in "1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ")
            keys.Add(c, c.ToString());
        for (int i = 1; i <= 24; i++)
            keys.Add(111 + i, "F" + i);
        for (int i = 0; i < 10; i++)
            keys.Add(96 + i, "Num " + i);
        foreach (var pair in new Dictionary<int, string>
        {
            {
                106,
                "Num *"
            },
            {
                107,
                "Num +"
            },
            {
                108,
                "Séparateur"
            },
            {
                109,
                "Num -"
            },
            {
                110,
                "Num ."
            },
            {
                111,
                "Num /"
            },
            {
                32,
                "Espace"
            },
            {
                9,
                "Tab"
            },
            {
                8,
                "Retour arrière"
            },
            {
                13,
                "Entrée"
            },
            {
                27,
                "Échap"
            },
            {
                37,
                "Gauche"
            },
            {
                38,
                "Haut"
            },
            {
                39,
                "Droite"
            },
            {
                40,
                "Bas"
            },
            {
                36,
                "Début"
            },
            {
                35,
                "Fin"
            },
            {
                33,
                "Page haut"
            },
            {
                34,
                "Page bas"
            },
            {
                45,
                "Insertion"
            },
            {
                46,
                "Supprimer"
            },
            {
                20,
                "Verr. maj."
            },
            {
                144,
                "Verr. num."
            },
            {
                145,
                "Arrêt défil."
            },
            {
                19,
                "Pause"
            },
            {
                44,
                "Impr. écran"
            },
            {
                93,
                "Menu"
            },
            {
                12,
                "Effacer"
            },
            {
                3,
                "Interruption"
            },
            {
                41,
                "Sélection"
            },
            {
                42,
                "Imprimer"
            },
            {
                43,
                "Exécuter"
            },
            {
                47,
                "Aide"
            },
            {
                166,
                "Web précédent"
            },
            {
                167,
                "Web suivant"
            },
            {
                168,
                "Web actualiser"
            },
            {
                169,
                "Web arrêter"
            },
            {
                170,
                "Web rechercher"
            },
            {
                171,
                "Web favoris"
            },
            {
                172,
                "Web accueil"
            },
            {
                173,
                "Son muet"
            },
            {
                174,
                "Volume -"
            },
            {
                175,
                "Volume +"
            },
            {
                176,
                "Piste suivante"
            },
            {
                177,
                "Piste précédente"
            },
            {
                178,
                "Arrêt média"
            },
            {
                179,
                "Lecture / pause"
            },
            {
                180,
                "Courrier"
            },
            {
                181,
                "Multimédia"
            },
            {
                182,
                "Application 1"
            },
            {
                183,
                "Application 2"
            },
            {
                21,
                "Kana"
            },
            {
                23,
                "Junja"
            },
            {
                24,
                "Final"
            },
            {
                25,
                "Hanja"
            },
            {
                28,
                "Conversion"
            },
            {
                29,
                "Non-conversion"
            },
            {
                30,
                "Accepter"
            },
            {
                31,
                "Changer de mode"
            }
        }

        )
            keys.Add(pair.Key, pair.Value);
        foreach (var k in new[]
        {
            186,
            187,
            188,
            189,
            190,
            191,
            192,
            219,
            220,
            221,
            222,
            223,
            226
        }

        )
            keys.Add(k, k == 226 ? "OEM 102" : "OEM " + k);
        keys.Add(22, "Activer IME");
        keys.Add(26, "Désactiver IME");
        keys.Add(229, "Traitement IME");
        keys.Add(246, "Attn");
        keys.Add(247, "CrSel");
        keys.Add(248, "ExSel");
        keys.Add(249, "Effacer EOF");
        keys.Add(250, "Lecture");
        keys.Add(251, "Zoom");
        keys.Add(253, "PA1");
        keys.Add(254, "Effacer OEM");
        return keys;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern uint MapVirtualKey(uint code, uint type);
    static int VK(string s)
    {
        return Keyboard.First(p => p.Value == s).Key;
    }

    static string DisplayKey(string name)
    {
        if (!name.StartsWith("OEM "))
            return name;
        char c = (char)(MapVirtualKey((uint)VK(name), 2) & 65535);
        return c == 0 || char.IsControl(c) ? name : c + "   (" + name + ")";
    }

    static int ModifierIndex(Keys data)
    {
        uint mask = ((data & Keys.Alt) != 0 ? 1u : 0u) | ((data & Keys.Control) != 0 ? 2u : 0u) | ((data & Keys.Shift) != 0 ? 4u : 0u);
        return Array.IndexOf(Masks, mask);
    }

    sealed class KeyPrompt : Form
    {
        public string SelectedKey;
        public int SelectedMod;
        readonly Label info = new Label();
        public KeyPrompt(Form owner, int line, string opening = "F6")
        {
            Text = "Raccourci " + line;
            Icon = owner.Icon;
            Font = owner.Font;
            BackColor = owner.BackColor;
            ForeColor = owner.ForeColor;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(460, 155);
            info.SetBounds(18, 14, 424, 75);
            info.Text = "Appuie sur une touche ou une combinaison.\nExemples : Maj + F9, Ctrl + flèche gauche, Num +.";
            Controls.Add(info);
            var cancel = new Button
            {
                Text = "Annuler",
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel
            };
            cancel.SetBounds(314, 102, 126, 34);
            Controls.Add(cancel);
            Deactivate += (sender, e) =>
            {
                if (DialogResult == DialogResult.None)
                    DialogResult = DialogResult.Cancel;
            };
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys data)
        {
            return CaptureShortcut(data);
        }

        protected override bool ProcessKeyPreview(ref Message message)
        {
            if (message.Msg == 0x100 || message.Msg == 0x104)
                return CaptureShortcut((Keys)message.WParam.ToInt32() | Control.ModifierKeys);
            return base.ProcessKeyPreview(ref message);
        }

        public bool CaptureShortcut(Keys data)
        {
            int code = (int)(data & Keys.KeyCode);
            if (code == 16 || code == 17 || code == 18)
                return true;
            if (data == (Keys.Alt | Keys.F4))
            {
                DialogResult = DialogResult.Cancel;
                return true;
            }

            SelectedMod = ModifierIndex(data);
            if (SelectedMod < 0 || !Keyboard.TryGetValue(code, out SelectedKey))
            {
                info.Text = "Touche indisponible. Essaie une autre combinaison.";
                return true;
            }

            if (SelectedMod == 4 && ReservedChatKey(code))
            {
                info.Text = "T, F6, / du pavé, Entrée et Échap sont réservés au chat.";
                return true;
            }

            DialogResult = DialogResult.OK;
            return true;
        }
    }
}
