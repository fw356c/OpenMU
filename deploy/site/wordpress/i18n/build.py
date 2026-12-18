#!/usr/bin/env python3
"""Builds the Portuguese (pt_BR) translations of the theme OpenMU Classic and the plugin OpenMU WP Connect.

The translations are kept as JSON (English text -> Portuguese text, or a list of two forms for plurals) next to this
script. The script reads the .pot file of the theme or the plugin, takes the msgctxt and plural of each entry from it,
and writes a .po and a .mo into ../languages/{themes,plugins}/, where install-site.sh copies them into WordPress.

Usage: python3 build.py <openmu-wp-classic-theme folder> <openmu-wp-connect folder>
"""

import json
import re
import struct
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
OUT = HERE.parent / "languages"
HEADER = (
    "Content-Type: text/plain; charset=UTF-8\n"
    "Content-Transfer-Encoding: 8bit\n"
    "Language: pt_BR\n"
    "Plural-Forms: nplurals=2; plural=(n > 1);\n"
)


def unquote(text):
    return json.loads('"' + text + '"')


def read_pot(path):
    """Yields (msgctxt, msgid, msgid_plural) of each entry of a .pot file."""
    for block in path.read_text(encoding="utf-8").split("\n\n"):
        def field(name):
            match = re.search(r'^' + name + r' "((?:[^"\\]|\\.)*)"\n?((?:"(?:[^"\\]|\\.)*"\n?)*)', block, re.M)
            if not match:
                return None
            parts = [match.group(1)] + re.findall(r'"((?:[^"\\]|\\.)*)"', match.group(2))
            return "".join(unquote(part) for part in parts)

        msgid = field("msgid")
        if msgid:
            yield field("msgctxt"), msgid, field("msgid_plural")


def po_quote(text):
    return json.dumps(text, ensure_ascii=False)


def build(domain, pot, kind):
    translations = json.loads((HERE / f"{domain}.pt_BR.json").read_text(encoding="utf-8"))
    entries = []
    seen = set()
    for context, msgid, plural in read_pot(pot):
        if msgid not in translations or (context, msgid) in seen:
            continue
        seen.add((context, msgid))
        entries.append((context, msgid, plural, translations[msgid]))
    missing = sorted(set(translations) - {msgid for _, msgid, _, _ in entries})
    if missing:
        sys.exit(f"{domain}: not in {pot.name}: {missing}")

    target = OUT / kind
    target.mkdir(parents=True, exist_ok=True)
    name = f"{domain}-pt_BR"

    lines = ['msgid ""', 'msgstr ""'] + [po_quote(line + "\n") for line in HEADER.splitlines()] + [""]
    for context, msgid, plural, text in entries:
        if context:
            lines.append("msgctxt " + po_quote(context))
        lines.append("msgid " + po_quote(msgid))
        if plural:
            forms = text if isinstance(text, list) else [text, text]
            lines.append("msgid_plural " + po_quote(plural))
            lines += [f"msgstr[{i}] " + po_quote(form) for i, form in enumerate(forms)]
        else:
            lines.append("msgstr " + po_quote(text))
        lines.append("")
    (target / f"{name}.po").write_text("\n".join(lines), encoding="utf-8")

    # The .mo: the header entry and the messages, sorted by their key, as GNU gettext writes it.
    messages = {"": HEADER}
    for context, msgid, plural, text in entries:
        key = (context + "\x04" if context else "") + msgid + ("\x00" + plural if plural else "")
        value = "\x00".join(text if isinstance(text, list) else [text, text]) if plural else text
        messages[key] = value
    keys = sorted(messages)
    ids = b""
    strs = b""
    offsets = []
    for key in keys:
        k = key.encode("utf-8")
        v = messages[key].encode("utf-8")
        offsets.append((len(ids), len(k), len(strs), len(v)))
        ids += k + b"\x00"
        strs += v + b"\x00"
    count = len(keys)
    keys_start = 7 * 4
    values_start = keys_start + count * 8
    ids_start = values_start + count * 8
    strs_start = ids_start + len(ids)
    data = struct.pack("Iiiiiii", 0x950412DE, 0, count, keys_start, values_start, 0, 0)
    data += b"".join(struct.pack("ii", length, ids_start + offset) for offset, length, _, _ in offsets)
    data += b"".join(struct.pack("ii", length, strs_start + offset) for _, _, offset, length in offsets)
    data += ids + strs
    (target / f"{name}.mo").write_bytes(data)
    print(f"{domain}: {len(entries)} strings")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    build("openmu-classic", Path(sys.argv[1]) / "languages" / "openmu-classic.pot", "themes")
    build("openmu-wp-connect", Path(sys.argv[2]) / "languages" / "openmu-wp-connect.pot", "plugins")
