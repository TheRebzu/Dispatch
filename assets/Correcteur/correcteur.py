"""Corrige une ligne de chat par ligne reçue. Local, sans réseau. Grammalecte (GPL 3) est à placer à côté."""
import os
import re
import sys
import unicodedata

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
CHANNEL = re.compile(r"/(r|m|me|do|s|b|low|radio|d)\s+", re.I)
OFF = ("apos", "nbsp", "typo", "esp", "tab", "unit", "num", "maj", "minis", "virg", "poncfin", "liga", "chim", "redon1", "redon2")


def bare(word):
    return "".join(c for c in unicodedata.normalize("NFD", word.lower()) if not unicodedata.combining(c))


def near(a, b):
    """Une lettre ajoutée, retirée, remplacée, ou deux voisines inversées."""
    if abs(len(a) - len(b)) > 1:
        return False
    i = 0
    while i < min(len(a), len(b)) and a[i] == b[i]:
        i += 1
    return a[i + 1:] == b[i + 1:] or a[i:] == b[i + 1:] or a[i + 1:] == b[i:] or (
        a[i:i + 2] == b[i:i + 2][::-1] and a[i + 2:] == b[i + 2:])


def load_words(path):
    keep, swap = set(), {}
    if os.path.isfile(path):
        for line in open(path, encoding="utf-8-sig"):
            line = line.strip()
            if not line or line.startswith("#"):
                continue
            left, sep, right = (p.strip() for p in line.partition("="))
            if sep and left and right:
                swap[left.lower()] = right
            elif left:
                keep.add(left.lower())
    return keep, swap


def chat_names(path):
    """Noms de joueurs vus récemment, pour ne pas corriger « boulanjer » en « boulanger »."""
    try:
        with open(path, "rb") as f:
            f.seek(max(0, os.path.getsize(path) - 200000))
            text = f.read().decode("cp1252", "replace")
    except OSError:
        return set()
    found = re.findall(r"\b([A-Z][a-z'-]+)[ _]([A-Z][a-z'-]+)\b", text)
    return {part.lower() for pair in found for part in pair}


def spelling(text, error, keep):
    word = text[error["nStart"]:error["nEnd"]]
    if word.lower() in keep or word.isupper() or not word.isalpha():
        return None
    choices = [s for s in error.get("aSuggestions", ()) if s.isalpha()]
    if any(s.lower() == word.lower() for s in choices):
        return None  # Nom propre connu, seule la majuscule diffère.
    capital = word[0].isupper()
    if capital and not re.search(r"(^|[.!?]\s*)$", text[:error["nStart"]]):
        return None
    same = [s for s in choices if bare(s) == bare(word)]
    if same:
        return same[0]
    if capital or len(word) < 5:
        return None
    return next((s for s in choices if s[0].islower() and bare(s)[0] == bare(word)[0] and near(bare(s), bare(word))), None)


def grammar(text, errors, keep):
    errors = sorted(errors, key=lambda e: e["nStart"])
    result = []
    for i, e in enumerate(errors):
        word = text[e["nStart"]:e["nEnd"]]
        if not e["aSuggestions"] or word.lower() in keep or word.isupper():
            continue
        if word[0].isupper() and e["nStart"] > 0 and not re.search(r"[.!?]\s*$", text[:e["nStart"]]):
            continue
        group = e["sRuleId"].rsplit("_a", 1)[0]
        rivals = [o for o in errors if o is not e and o["sRuleId"].rsplit("_a", 1)[0] == group and -1 <= max(o["nStart"], e["nStart"]) - min(o["nEnd"], e["nEnd"]) < 3]
        if e["sType"] == "gn" and rivals:
            continue  # « leurs période » : singulier ou pluriel, le joueur décide.
        if "à_a" in e["sRuleId"] and any(o["sType"] == "ppas" and 0 < o["nStart"] - e["nEnd"] < 3 for o in errors):
            continue  # « a appeler » : on corrige le verbe, pas « a ».
        result.append((e["nStart"], e["nEnd"], e["aSuggestions"][0]))
    return result


def apply(text, edits):
    limit = len(text)
    for start, end, new in sorted(edits, reverse=True):
        if end <= limit and not re.search(r"[\u00a0\u202f\r\n]", new):
            text = text[:start] + new.replace("’", "'") + text[end:]
            limit = start
    return text


class Corrector:
    def __init__(self, chatlog="", words=""):
        import grammalecte
        self.checker = grammalecte.GrammarChecker("fr")
        self.checker.gce.setOptions({name: False for name in OFF})
        self.chatlog = chatlog
        self.words = words

    def body(self, text, keep, swap):
        for old, new in swap.items():
            def put(m, new=new):
                return new[0].upper() + new[1:] if m.group()[0].isupper() else new
            text = re.sub(r"(?<![\w'])" + re.escape(old) + r"(?![\w'])", put, text, flags=re.I)
        frozen = [m.span() for k in keep if " " in k for m in re.finditer(re.escape(k), text, re.I)]
        for _ in range(3):  # Un mot réparé révèle souvent un accord.
            gram, spell = self.checker.getParagraphErrors(text, bSpellSugg=True)
            spell = list(spell)
            edits = [(e["nStart"], e["nEnd"], s) for e in spell for s in [spelling(text, e, keep)] if s]
            if not edits:
                edits = [g for g in grammar(text, list(gram), keep) if not any(a < g[1] and g[0] < b for a, b in frozen)]
            fixed = apply(text, edits)
            if fixed == text:
                break
            text = fixed
            frozen = [m.span() for k in keep if " " in k for m in re.finditer(re.escape(k), text, re.I)]
        return text

    def line(self, text):
        prefix = ""
        if text.startswith("/"):
            m = CHANNEL.match(text)
            if not m:
                return text
            prefix, text = m.group(), text[m.end():]
        keep, swap = load_words(os.path.join(HERE, "Mots-base.txt"))
        mine, changes = load_words(self.words)  # Fichier du joueur, jamais fourni ni écrasé.
        keep |= mine
        swap.update(changes)
        fixed = prefix + self.body(text, keep | chat_names(self.chatlog), swap)
        return fixed if len(fixed) <= 128 else prefix + text


def main():
    # .NET écrit une marque d'ordre des octets en tête quand la console est en UTF-8.
    sys.stdin.reconfigure(encoding="utf-8-sig", newline="\n")
    sys.stdout.reconfigure(encoding="utf-8", newline="\n")
    corrector = Corrector(*sys.argv[1:3])
    corrector.line("Il a pas respecter le stop.")  # Le premier passage charge les règles.
    print("ready", flush=True)
    for line in sys.stdin:
        text = line.rstrip("\r\n")
        try:
            print(corrector.line(text), flush=True)
        except Exception:
            print(text, flush=True)


if __name__ == "__main__":
    main()
