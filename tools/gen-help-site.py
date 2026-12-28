#!/usr/bin/env python3
"""Builds the static online manual (docs/help) from the embedded F1 help in HelpCatalog.cs.

The app is the single source of truth: run this after changing a help topic:

    python tools/gen-help-site.py

Then publish docs/help (GitHub Pages workflow or copy to the website).
"""
from __future__ import annotations

import html
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / "src" / "Rotula.App" / "Help" / "HelpCatalog.cs"
OUT = ROOT / "docs" / "help"
KB_SOURCE = ROOT / "tools" / "kb-content.json"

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
<body data-page="manual">
<header class="top">
  <a class="brand" href="index.html">Rotula <span>{html.escape(strings["subtitle"])}</span></a>
  <a class="lang" href="../{other}/manual.html">{html.escape(strings["other"])}</a>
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
<p class="kb-back"><a href="index.html">← Knowledge Base / How-To</a></p>
{sections}
<footer>{html.escape(strings["footer"])}</footer>
</main>
</div>
<script src="../app.js"></script>
</body>
</html>
"""


KB_STRINGS = {
    "sl": {
        "home": "Domov",
        "kicker": "Knowledge Base · How-To",
        "title": "Kako lahko pomagamo?",
        "lead": "Kratki odgovori po korakih za pogoste naloge in težave v programu Rotula. Za podrobnosti odprite referenčni priročnik ali pritisnite F1 v programu.",
        "search": "Iskanje po navodilih",
        "searchHint": "npr. EAN-13, Excel, ZPL, šumniki …",
        "problem": "Problem",
        "solution": "Rešitev",
        "checks": "Preverite še",
        "related": "Sorodni članki",
        "read": "Preberite članek →",
        "noResults": "Za to iskanje ni članka. Poskusite z drugo besedo ali odprite referenčni priročnik.",
        "manualCta": "Iskate celoten priročnik?",
        "manualHint": "Podroben opis vseh orodij, gumbov in nastavitev – enako kot pomoč F1 v programu.",
        "manualLink": "Odprite referenčni priročnik",
        "detail": "Podrobna referenca v priročniku",
        "back": "Nazaj na Knowledge Base",
        "count": "člankov",
    },
    "en": {
        "home": "Home",
        "kicker": "Knowledge Base · How-To",
        "title": "How can we help?",
        "lead": "Short, step-by-step answers for common tasks and problems in Rotula. For full detail, open the reference manual or press F1 in the application.",
        "search": "Search the guides",
        "searchHint": "e.g. EAN-13, Excel, ZPL, fonts …",
        "problem": "Problem",
        "solution": "Solution",
        "checks": "Check these too",
        "related": "Related articles",
        "read": "Read article →",
        "noResults": "No article matched your search. Try another word or open the reference manual.",
        "manualCta": "Looking for the full manual?",
        "manualHint": "Detailed reference for every tool, button and setting – the same content as the built-in F1 help.",
        "manualLink": "Open the reference manual",
        "detail": "Detailed reference in the manual",
        "back": "Back to Knowledge Base",
        "count": "articles",
    },
}


def load_kb() -> dict:
    data = json.loads(KB_SOURCE.read_text(encoding="utf-8"))
    slugs = {a["slug"] for a in data["articles"]}
    category_ids = {c["id"] for c in data["categories"]}
    assert len(slugs) == len(data["articles"]), "KB article slugs must be unique"
    for article in data["articles"]:
        assert article["category"] in category_ids, article["slug"]
        assert set(article["related"]) <= slugs, article["slug"]
    return data


def md(text: str) -> str:
    """Escape plain text, then allow inline code marked with backticks."""
    escaped = html.escape(text, quote=False)
    return re.sub(r"`([^`]+)`", r"<code>\1</code>", escaped)


def kb_hub(lang: str, kb: dict, strings: dict[str, str]) -> str:
    other = "en" if lang == "sl" else "sl"
    other_label = STRINGS[lang]["other"]
    by_cat: dict[str, list[dict]] = {c["id"]: [] for c in kb["categories"]}
    for article in kb["articles"]:
        by_cat[article["category"]].append(article)

    cards_sections = []
    for category in kb["categories"]:
        items = by_cat[category["id"]]
        if not items:
            continue
        cards = "".join(
            f'<a class="kb-card" href="kb/{article["slug"]}.html">'
            f'<span class="kb-card__cat">{html.escape(category[lang])}</span>'
            f'<h3>{html.escape(article[lang]["title"])}</h3>'
            f'<p>{html.escape(article[lang]["summary"])}</p>'
            f'<span class="kb-card__read">{html.escape(strings["read"])}</span></a>'
            for article in items
        )
        cards_sections.append(
            f'<section class="kb-category" id="cat-{category["id"]}">'
            f'<div class="kb-cat-head"><h2>{html.escape(category[lang])}</h2>'
            f'<p>{html.escape(category["desc_" + lang])}</p></div>'
            f'<div class="kb-grid">{cards}</div></section>'
        )

    return f"""<!doctype html>
<html lang="{lang}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Rotula – Knowledge Base / How-To</title>
<link rel="stylesheet" href="../style.css">
</head>
<body data-page="kb-hub">
<header class="top">
  <a class="brand" href="../index.html">Rotula <span>Knowledge Base</span></a>
  <a class="lang" href="../{other}/index.html">{html.escape(other_label)}</a>
</header>
<main id="content" class="kb-hub">
  <nav class="crumbs" aria-label="Breadcrumb"><a href="../index.html">{html.escape(strings["home"])}</a><span>/</span><span aria-current="page">Knowledge Base</span></nav>
  <p class="eyebrow">{html.escape(strings["kicker"])}</p>
  <h1>{html.escape(strings["title"])}</h1>
  <p class="lead">{html.escape(strings["lead"])}</p>
  <label class="kb-search"><span class="search">{html.escape(strings["search"])}</span>
    <input id="search" type="search" placeholder="{html.escape(strings["searchHint"])}" autocomplete="off">
  </label>
  <div id="kb-cats">
    {''.join(cards_sections)}
  </div>
  <p id="kb-no-results" hidden>{html.escape(strings["noResults"])}</p>
  <aside class="kb-manual-cta">
    <div><strong>{html.escape(strings["manualCta"])}</strong><p>{html.escape(strings["manualHint"])}</p></div>
    <a class="btn" href="manual.html">{html.escape(strings["manualLink"])}</a>
  </aside>
  <footer>{html.escape(strings["manualHint"])}</footer>
</main>
<script src="../app.js"></script>
</body>
</html>
"""


def kb_article(lang: str, article: dict, kb: dict, strings: dict[str, str]) -> str:
    other = "en" if lang == "sl" else "sl"
    other_label = STRINGS[lang]["other"]
    cats = {c["id"]: c for c in kb["categories"]}
    articles = {a["slug"]: a for a in kb["articles"]}
    category = cats[article["category"]]
    content = article[lang]

    sidebar_parts = []
    for cat in kb["categories"]:
        links = []
        for item in kb["articles"]:
            if item["category"] != cat["id"]:
                continue
            current = ' aria-current="page"' if item["slug"] == article["slug"] else ""
            active_class = ' class="active"' if current else ""
            links.append(
                f'<a href="{item["slug"]}.html"{active_class}{current}>'
                f'{html.escape(item[lang]["title"])}</a>'
            )
        if links:
            sidebar_parts.append(
                f'<div class="kb-nav__group"><span>{html.escape(cat[lang])}</span>{"".join(links)}</div>'
            )

    problems = "".join(f"<p>{md(p)}</p>" for p in content["problem"])
    steps = "".join(
        f'<li><strong>{md(step["title"])}</strong><p>{md(step["body"])}</p></li>'
        for step in content["steps"]
    )
    checks = "".join(f"<li>{md(check)}</li>" for check in content["checks"])
    related = "".join(
        f'<a class="kb-related-card" href="{slug}.html"><strong>{html.escape(articles[slug][lang]["title"])}</strong>'
        f'<span>{html.escape(articles[slug][lang]["summary"])}</span></a>'
        for slug in article["related"] if slug in articles
    )
    related_html = (
        f'<section class="kb-related"><h2>{html.escape(strings["related"])}</h2><div class="kb-related-grid">{related}</div></section>'
        if related else ""
    )

    return f"""<!doctype html>
<html lang="{lang}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{html.escape(content["title"])} – Rotula Knowledge Base</title>
<link rel="stylesheet" href="../../style.css">
</head>
<body data-page="kb-article">
<header class="top">
  <a class="brand" href="../index.html">Rotula <span>Knowledge Base</span></a>
  <a class="lang" href="../../{other}/kb/{article["slug"]}.html">{html.escape(other_label)}</a>
</header>
<div class="layout">
<nav class="side" aria-label="Knowledge Base">
  <a class="kb-side-back" href="../index.html">← {html.escape(strings["back"])}</a>
  <div class="kb-nav">{''.join(sidebar_parts)}</div>
</nav>
<main id="content">
  <nav class="crumbs" aria-label="Breadcrumb"><a href="../index.html">Knowledge Base</a><span>/</span><span>{html.escape(category[lang])}</span></nav>
  <article class="kb-entry">
    <p class="eyebrow">{html.escape(category[lang])} · How-To</p>
    <h1>{html.escape(content["title"])}</h1>
    <p class="lead">{html.escape(content["summary"])}</p>
    <section class="kb-block kb-problem"><h2>{html.escape(strings["problem"])}</h2>{problems}</section>
    <section class="kb-block kb-solution"><h2>{html.escape(strings["solution"])}</h2><p>{md(content["solution"])}</p><ol class="kb-steps">{steps}</ol></section>
    <section class="kb-block kb-checks"><h2>{html.escape(strings["checks"])}</h2><ul>{checks}</ul></section>
    {related_html}
    <p class="kb-manual-link"><a href="../manual.html#{article["manual"]}">{html.escape(strings["detail"])} →</a></p>
  </article>
  <footer><a href="../index.html">{html.escape(strings["back"])}</a></footer>
</main>
</div>
<script src="../../app.js"></script>
</body>
</html>
"""


STRINGS = {
    "sl": {
        "title": "Rotula – referenčni priročnik",
        "subtitle": "referenčni priročnik",
        "topics": "Teme",
        "search": "Iskanje",
        "searchHint": "npr. maska, slika, barcode …",
        "hint": "Pritisni F1 v aplikaciji in odprla se bo pomoč za to, kar trenutno urejaš.",
        "footer": "Vir: vgrajena pomoč aplikacije Rotula (F1). Vsebina je na voljo tudi brez povezave.",
        "other": "English",
    },
    "en": {
        "title": "Rotula – reference manual",
        "subtitle": "reference manual",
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
<title>Rotula – Knowledge Base in navodila</title>
<link rel="stylesheet" href="style.css">
</head>
<body class="landing">
<main>
<h1>Rotula <span>Knowledge Base</span></h1>
<p>Rešitve po korakih in referenčni priročnik za oblikovalnik etiket Rotula.</p>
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

KB_CSS = """
[hidden]{display:none!important}
.kb-hub{max-width:1120px;margin:0 auto;padding:34px 28px 56px}
.crumbs{display:flex;flex-wrap:wrap;gap:8px;font-size:13px;color:var(--muted);margin:0 0 18px}
.crumbs a{text-decoration:none}
.eyebrow{margin:0;color:var(--accent);font-size:12px;font-weight:700;letter-spacing:.1em;text-transform:uppercase}
.kb-hub h1{font-size:40px;margin:8px 0 10px}
.lead{font-size:18px;color:#394655;max-width:76ch;line-height:1.55}
.kb-search{display:block;max-width:640px;margin:22px 0 34px}
.kb-search .search{display:block;font-size:12px;text-transform:uppercase;letter-spacing:.06em;color:var(--muted)}
.kb-search input{display:block;width:100%;margin-top:6px;padding:13px 16px;border:1px solid var(--line);border-radius:8px;font:inherit;background:#fff}
.kb-category{margin:0 0 34px}
.kb-cat-head{display:flex;flex-wrap:wrap;align-items:baseline;gap:6px 12px;margin-bottom:12px}
.kb-cat-head h2{font-size:22px;margin:0}
.kb-cat-head p{margin:0;color:var(--muted);font-size:14px}
.kb-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(260px,1fr));gap:14px}
.kb-card{display:flex;flex-direction:column;padding:18px 20px;border:1px solid var(--line);border-radius:10px;background:#fff;text-decoration:none;color:var(--ink);transition:border-color .15s,box-shadow .15s}
.kb-card:hover{border-color:var(--accent);box-shadow:0 4px 16px rgba(11,110,153,.1)}
.kb-card__cat{font-size:11px;text-transform:uppercase;letter-spacing:.07em;color:var(--muted);font-weight:600}
.kb-card h3{font-size:18px;line-height:1.3;margin:6px 0 8px}
.kb-card p{margin:0 0 14px;color:#4b5868;font-size:14px;flex:1}
.kb-card__read{font-size:14px;font-weight:600;color:var(--accent)}
.kb-manual-cta{display:flex;align-items:center;justify-content:space-between;gap:20px;margin-top:30px;padding:22px 24px;background:#fff;border:1px solid var(--line);border-radius:10px}
.kb-manual-cta strong{font-size:18px}
.kb-manual-cta p{margin:4px 0 0;color:var(--muted);font-size:14px}
.kb-manual-cta .btn,.kb-card__read{white-space:nowrap}
.btn{display:inline-block;padding:10px 16px;border-radius:6px;background:var(--accent);color:#fff!important;text-decoration:none;font-weight:600;font-size:14px}
.btn:hover{filter:brightness(.94)}
.kb-back{margin:0 0 14px;font-size:14px}
.kb-side-back{display:block;margin-bottom:14px;font-size:14px;text-decoration:none;font-weight:600}
.kb-nav__group{margin:16px 0 0}
.kb-nav__group>span{display:block;font-size:11px;text-transform:uppercase;letter-spacing:.06em;color:var(--muted);margin:0 0 4px}
.kb-nav a{display:block;padding:5px 4px;text-decoration:none;color:var(--ink);font-size:14px;line-height:1.35}
.kb-nav a:hover,.kb-nav a.active{color:var(--accent);font-weight:600}
.kb-entry{background:#fff;border:1px solid var(--line);border-radius:10px;padding:28px 32px}
.kb-entry h1{font-size:32px;line-height:1.2}
.kb-block{margin-top:26px}
.kb-block h2{font-size:20px;margin:0 0 8px}
.kb-problem{background:#fff7ed;border-left:3px solid #f59e0b;padding:14px 18px;border-radius:6px}
.kb-problem h2{color:#92400e}
.kb-problem p{margin:6px 0}
.kb-steps{padding-left:24px;margin:12px 0}
.kb-steps>li{margin:0 0 16px;padding-left:4px}
.kb-steps>li strong{display:block;font-size:16px;margin-bottom:3px}
.kb-steps>li p{margin:0;color:#394655}
.kb-checks ul{background:#f0fdf4;border-left:3px solid #22c55e;padding:12px 18px 12px 38px;border-radius:6px}
.kb-related{margin-top:30px}
.kb-related h2{font-size:20px}
.kb-related-grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(240px,1fr));gap:12px}
.kb-related-card{display:flex;flex-direction:column;gap:4px;padding:14px 16px;border:1px solid var(--line);border-radius:8px;text-decoration:none;color:var(--ink)}
.kb-related-card span{font-size:13px;color:var(--muted)}
.kb-manual-link{margin-top:26px;font-weight:600}
code{font-size:.9em;background:#eef2f7;padding:1px 4px;border-radius:3px;overflow-wrap:anywhere}
@media(max-width:820px){
  .kb-hub{padding:20px 16px 40px}
  .kb-hub h1{font-size:32px}
  .kb-entry{padding:20px 18px}
  .kb-entry h1{font-size:27px}
  .kb-manual-cta{align-items:flex-start;flex-direction:column}
  .kb-nav{display:none}
}
@media print{
  .top,.side,footer,.kb-related,.kb-manual-cta,.kb-hub .kb-search{display:none!important}
  .layout{display:block}
  .kb-entry{border:0;padding:0}
  .kb-hub{padding:0}
}
"""

KB_JS = """// Search on the Knowledge Base hub and compatibility with old manual anchors.
(function(){
  const input=document.getElementById('search');
  const cards=[...document.querySelectorAll('.kb-card')];
  if(input && cards.length){
    const cats=[...document.querySelectorAll('.kb-category')];
    const none=document.getElementById('kb-no-results');
    function filterKb(){
      const q=input.value.trim().toLowerCase();
      let shown=0;
      cards.forEach(card=>{
        const hit=!q || card.textContent.toLowerCase().includes(q);
        card.hidden=!hit;
        if(hit) shown++;
      });
      cats.forEach(cat=>{cat.hidden=![...cat.querySelectorAll('.kb-card')].some(c=>!c.hidden);});
      if(none) none.hidden=shown!==0;
    }
    input.addEventListener('input',filterKb);
  }
  if(document.body.dataset.page==='kb-hub' && location.hash && /^#[A-Za-z0-9_-]+$/.test(location.hash) && !document.querySelector(location.hash)){
    location.replace('manual.html'+location.hash);
  }
})();
"""


def main() -> None:
    source = SOURCE.read_text(encoding="utf-8")
    sl = dictionary(source, "Sl")
    en = dictionary(source, "En")
    assert list(sl) == list(en), "both languages must have the same topics"
    kb = load_kb()
    OUT.mkdir(parents=True, exist_ok=True)
    for lang, data in (("sl", sl), ("en", en)):
        (OUT / lang).mkdir(exist_ok=True)
        other = "en" if lang == "sl" else "sl"
        (OUT / lang / "manual.html").write_text(page(lang, other, data, STRINGS[lang]), encoding="utf-8")
        (OUT / lang / "index.html").write_text(kb_hub(lang, kb, KB_STRINGS[lang]), encoding="utf-8")
        kb_dir = OUT / lang / "kb"
        kb_dir.mkdir(exist_ok=True)
        for old in kb_dir.glob("*.html"):
            old.unlink()
        for article in kb["articles"]:
            (kb_dir / f"{article['slug']}.html").write_text(
                kb_article(lang, article, kb, KB_STRINGS[lang]), encoding="utf-8"
            )
    (OUT / "index.html").write_text(LANDING, encoding="utf-8")
    (OUT / "style.css").write_text(CSS + KB_CSS, encoding="utf-8")
    (OUT / "app.js").write_text(JS + KB_JS, encoding="utf-8")
    print(f"Wrote {len(sl)} manual topics, {len(kb['articles'])} how-to articles × {len(LANGS)} languages to {OUT}")


if __name__ == "__main__":
    main()
