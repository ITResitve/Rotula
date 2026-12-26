#!/usr/bin/env python3
"""Builds the static online manual (docs/help) from the embedded F1 help in HelpCatalog.cs.

The app is the single source of truth: run this after changing a help topic:

    python tools/gen-help-site.py

Then publish docs/help (GitHub Pages workflow or copy to the website).
"""
from __future__ import annotations

import html
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "src" / "Rotula.App" / "Help" / "HelpCatalog.cs"
OUT = ROOT / "docs" / "help"

LANGS = [("sl", "Slovensko", "English"), ("en", "Slovenian", "English")]
TOPIC = re.compile(r'\["(?P<id>[a-z-]+)"\] = \("(?P<title>[^"]*)", """\n(?P<body>.*?)\n"""\),', re.S)


def dictionary(source: str, name: str) -> dict[str, tuple[str, str]]:
    start = source.index(f"Dictionary<string, (string Title, string Body)> {name}")
    section = source[start + 10 :]
    end = section.find("    };\n")
    assert end > 0, name
    result = {}
    for m in TOPIC.finditer(section[:end]):
        result[m["id"]] = (m["title"], m["body"])
    assert result, name
    return result


def inline(text: str) -> str:
    # Plain text only: mask examples such as **C - ** /*/ need their asterisks untouched.
    return html.escape(text, quote=False)


def body_html(body: str) -> str:
    out: list[str] = []
    in_list = False
    for raw in body.splitlines():
        line = raw.rstrip()
        if not line:
            if in_list:
                out.append("</ul>")
                in_list = False
            continue
        if line.startswith("# ") or line.startswith("## ") or line.startswith("### "):
            if in_list:
                out.append("</ul>")
                in_list = False
            level = len(line) - len(line.lstrip("#"))
            out.append(f"<h{level}>{inline(line[level + 1:])}</h{level}>")
        elif line.startswith("- "):
            if not in_list:
                out.append("<ul>")
                in_list = True
            out.append(f"<li>{inline(line[2:])}</li>")
        else:
            if in_list:
                out.append("</ul>")
                in_list = False
            cls = "step" if re.match(r"^\d+\. ", line) else "p"
            out.append(f'<p class="{cls}">{inline(line)}</p>')
    if in_list:
        out.append("</ul>")
    return "\n".join(out)


def page(language: str, other: str, topics: dict[str, tuple[str, str]], strings: dict[str, str]) -> str:
    toc = "\n".join(
        f'<a href="#{tid}">{html.escape(title)}</a>' for tid, (title, _) in topics.items()
    )
    sections = "\n".join(
        f'<section id="{tid}">\n<h1>{html.escape(title)}</h1>\n{body_html(body)}\n</section>'
        for tid, (title, body) in topics.items()
    )
    return f"""<!doctype html>
<html lang="{language}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{html.escape(strings["title"])}</title>
<link rel="stylesheet" href="../style.css">
</head>
<body>
<header class="top">
  <a class="brand" href="../index.html">Rotula <span>{html.escape(strings["subtitle"])}</span></a>
  <a class="lang" href="../{other}/index.html">{html.escape(strings["other"])}</a>
</header>
<div class="layout">
<nav class="side" aria-label="{html.escape(strings["topics"])}">
  <label class="search">{html.escape(strings["search"])}
    <input id="search" type="search" placeholder="{html.escape(strings["searchHint"])}" autocomplete="off">
  </label>
  <div id="toc">
{toc}
  </div>
  <p class="hint">{html.escape(strings["hint"])}</p>
</nav>
<main id="content">
{sections}
<footer>{html.escape(strings["footer"])}</footer>
</main>
</div>
<script src="../app.js"></script>
</body>
</html>
"""


STRINGS = {
    "sl": {
        "title": "Rotula – uporabniška navodila",
        "subtitle": "uporabniška navodila",
        "topics": "Teme",
        "search": "Iskanje",
        "searchHint": "npr. maska, slika, barcode …",
        "hint": "Pritisni F1 v aplikaciji in odprla se bo pomoč za to, kar trenutno urejaš.",
        "footer": "Vir: vgrajena pomoč aplikacije Rotula (F1). Vsebina je na voljo tudi brez povezave.",
        "other": "English",
    },
    "en": {
        "title": "Rotula – user guide",
        "subtitle": "user guide",
        "topics": "Topics",
        "search": "Search",
        "searchHint": "e.g. mask, image, barcode …",
        "hint": "Press F1 in the application to open the help for what you are working on.",
        "footer": "Source: the built-in help of Rotula (F1). The same text is available offline in the app.",
        "other": "Slovensko",
    },
}

LANDING = """<!doctype html>
<html lang="sl">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Rotula – navodila</title>
<link rel="stylesheet" href="style.css">
</head>
<body class="landing">
<main>
<h1>Rotula <span>navodila</span></h1>
<p>Uporabniška navodila za oblikovalnik etiket Rotula.</p>
<p class="languages"><a href="sl/index.html">Slovensko</a> · <a href="en/index.html">English</a></p>
<p class="small">Ista navodila so vgrajena v program: pritisni F1.</p>
</main>
</body>
</html>
"""

CSS = """*{box-sizing:border-box}
:root{--ink:#1c2430;--muted:#5b6675;--line:#d8dee6;--accent:#0b6e99;--bg:#f6f8fb}
html{scroll-behavior:smooth;scroll-padding-top:16px}
body{margin:0;color:var(--ink);background:var(--bg);font:16px/1.55 "Segoe UI",system-ui,-apple-system,sans-serif}
a{color:var(--accent)}
.top{position:sticky;top:0;z-index:2;display:flex;justify-content:space-between;align-items:center;padding:12px 24px;background:#fff;border-bottom:1px solid var(--line)}
.brand{font-size:22px;font-weight:700;text-decoration:none;color:var(--ink)}
.brand span{font-weight:400;color:var(--muted);font-size:15px;margin-left:8px}
.lang{text-decoration:none;font-weight:600}
.layout{display:grid;grid-template-columns:290px minmax(0,1fr);gap:0;max-width:1240px;margin:0 auto}
.side{position:sticky;top:59px;align-self:start;max-height:calc(100vh - 59px);overflow:auto;padding:20px 16px 28px 24px}
.search{display:block;font-size:12px;text-transform:uppercase;letter-spacing:.06em;color:var(--muted)}
.search input{display:block;width:100%;margin-top:6px;padding:8px 10px;border:1px solid var(--line);border-radius:6px;font:inherit;text-transform:none;letter-spacing:0}
#toc{display:flex;flex-direction:column;margin-top:14px;border-left:2px solid var(--line)}
#toc a{padding:6px 10px;text-decoration:none;color:var(--ink);border-left:2px solid transparent;margin-left:-2px}
#toc a:hover,#toc a.active{border-left-color:var(--accent);color:var(--accent);background:#eef6fa}
#toc a.hidden{display:none}
.hint{font-size:13px;color:var(--muted);margin-top:18px}
main{padding:20px 32px 60px 24px;min-width:0}
section{background:#fff;border:1px solid var(--line);border-radius:10px;padding:22px 28px;margin-bottom:20px;scroll-margin-top:16px}
section.hidden{display:none}
h1{font-size:28px;line-height:1.2;margin:0 0 14px}
section h2{font-size:20px;margin:24px 0 8px}
section h3{font-size:16px;margin:18px 0 6px}
ul{margin:6px 0 12px;padding-left:24px}
li{margin:5px 0}
p{margin:8px 0}
p.step{margin-left:18px}
footer{font-size:13px;color:var(--muted);padding:8px 0 24px}
.landing{display:grid;place-items:center;min-height:100vh}
.landing main{background:#fff;border:1px solid var(--line);border-radius:12px;padding:36px 44px;max-width:560px}
.landing h1{font-size:36px;margin:0}
.landing h1 span{font-weight:400;color:var(--muted);font-size:20px;display:block}
.languages{font-size:20px;margin:22px 0}
.small{color:var(--muted);font-size:14px}
@media(max-width:820px){.layout{display:block}.side{position:static;max-height:none}.search{display:none}#toc{flex-direction:row;flex-wrap:wrap;border-left:0;gap:4px}#toc a{border:1px solid var(--line);border-radius:14px;padding:2px 10px;font-size:14px}main{padding:14px}section{padding:16px}}
"""

JS = """// Client-side filtering of the topic list and sections; the page works without it too.
(function(){
  const input=document.getElementById('search');
  if(!input) return;
  const links=[...document.querySelectorAll('#toc a')];
  const sections=[...document.querySelectorAll('section')];
  function filter(){
    const q=input.value.trim().toLowerCase();
    links.forEach(a=>{const id=a.getAttribute('href').slice(1);const sec=document.getElementById(id);const hit=!q||a.textContent.toLowerCase().includes(q)||sec.textContent.toLowerCase().includes(q);a.classList.toggle('hidden',!hit);if(sec)sec.classList.toggle('hidden',!hit);});
  }
  input.addEventListener('input',filter);
  // Highlight the topic that is currently in view in the sidebar.
  const nav=new Set(links);
  if('IntersectionObserver' in window){
    const obs=new IntersectionObserver(es=>{es.forEach(e=>{if(e.isIntersecting){links.forEach(a=>a.classList.remove('active'));const a=links.find(a=>a.getAttribute('href')==='#'+e.target.id);if(a)a.classList.add('active');}})},{rootMargin:'-10% 0px -80% 0px'});
    sections.forEach(s=>obs.observe(s));
  }
})();
"""


def main() -> None:
    source = SOURCE.read_text(encoding="utf-8")
    sl = dictionary(source, "Sl")
    en = dictionary(source, "En")
    assert list(sl) == list(en), "both languages must have the same topics"
    OUT.mkdir(parents=True, exist_ok=True)
    for lang, data in (("sl", sl), ("en", en)):
        (OUT / lang).mkdir(exist_ok=True)
        other = "en" if lang == "sl" else "sl"
        (OUT / lang / "index.html").write_text(page(lang, other, data, STRINGS[lang]), encoding="utf-8")
    (OUT / "index.html").write_text(LANDING, encoding="utf-8")
    (OUT / "style.css").write_text(CSS, encoding="utf-8")
    (OUT / "app.js").write_text(JS, encoding="utf-8")
    print(f"Wrote {len(sl)} topics × {len(LANGS)} languages to {OUT}")


if __name__ == "__main__":
    main()
