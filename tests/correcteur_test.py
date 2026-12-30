"""python -I tests/correcteur_test.py <dossier contenant correcteur.py, Mots-base.txt et grammalecte>"""
import os
import subprocess
import sys
import tempfile

sys.stdout.reconfigure(encoding="utf-8")
sys.path.insert(0, sys.argv[1])
from correcteur import Corrector

with tempfile.TemporaryDirectory() as d:
    log = os.path.join(d, "chat.txt")
    with open(log, "w", encoding="cp1252") as f:
        f.write("[LSPD] Nicolas Ferrand a invité Erik Boulanjer dans la faction.\n")
    words = os.path.join(d, "Mots.txt")
    with open(words, "w", encoding="utf-8") as f:
        f.write("dépaneuze\nbjr=bonjour\n")
    c = Corrector(log, words)
    cases = {
        "T'as déjà trop travaillez pour être assez assis?": "T'as déjà trop travaillé pour être assez assis?",
        "Un peut d'énérgie, la soirée va encore être très longue!": "Un peu d'énergie, la soirée va encore être très longue!",
        "les dépaneuse pour les con": "les dépanneuses pour les cons",
        "c'est vous qui a appeler?": "c'est vous qui a appelé?",
        "boulanjer est avec ferrand": "boulanjer est avec ferrand",
        "Boulanjer va a Idlewood": "Boulanjer va à Idlewood",
        "/r 1L12, controle routier": "/r 1L12, contrôle routier",
        "/pm 24 jarive dans 2 minute": "/pm 24 jarive dans 2 minute",
        "/q": "/q",
        "bjr, la dépaneuze arrive": "bonjour, la dépaneuze arrive",
        "Bon je vais ranger le pompe.": "Bon je vais ranger le pompe.",
        "Prêt à former les bleu bites?": "Prêt à former les bleu bites?",
        "LACHEZ VOTRE ARME!": "LACHEZ VOTRE ARME!",
        "": "",
    }
    bad = [(k, v, c.line(k)) for k, v in cases.items() if c.line(k) != v]
    long = "controler " * 12 + "etat"
    assert len(c.line(long)) <= 128
    run = subprocess.run([sys.executable, "-I", os.path.join(sys.argv[1], "correcteur.py"), log, words],
                         input="\ufeffil a pas respecter l'arrêt\n".encode(), stdout=subprocess.PIPE, timeout=60)
    assert run.stdout.decode().split("\n") == ["ready", "il a pas respecté l'arrêt", ""], run.stdout
assert not bad, bad
print("OK correcteur :", len(cases), "phrases, noms, commandes privées et longueur")
