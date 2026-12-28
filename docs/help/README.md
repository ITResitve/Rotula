# Rotula – spletna navodila

Ta mapa je **generirana** iz vgrajene pomoči (`src/Rotula.App/Help/HelpCatalog.cs`) in vsebine
Knowledge Base (`tools/kb-content.json`). Ne urejaj je ročno: spremeni vir in zaženi:

```powershell
python tools/gen-help-site.py
```

## Kaj je tukaj

- `index.html` – izbira jezika (sl / en)
- `sl/index.html`, `en/index.html` – **Knowledge Base · How-To** naslovna stran s kategorijami, iskanjem in karticami člankov
- `sl/kb/*.html`, `en/kb/*.html` – samostojni članki z zgradbo Problem → Rešitev → Koraki → Preverite še → Sorodni članki
- `sl/manual.html`, `en/manual.html` – referenčni priročnik z vsemi 12 temami; ID-ji tem so enaki kot v aplikaciji
  (`#overview`, `#text`, `#barcodes`, `#images`, `#shapes`, `#arrange`, `#variables`, `#data`, `#zpl`,
  `#printing`, `#label-setup`, `#keyboard`)
- `style.css`, `app.js` – videz in iskanje (deluje brez strežnika; stran deluje tudi brez JavaScripta)
- `sl/#besedilo` ni potrebno – uporabljaj angleška imena ID-jev: `sl/#text`, `en/#images` …

Vsak How-To članek ima povezavo do ustreznega razdelka referenčnega priročnika. Stare povezave na
`sl/#text` in podobne na naslovni strani Knowledge Base samodejno preusmerimo na `sl/manual.html#text`.

Spletna stran je statična: ni piškotkov, sledenja ali zunanjih pisav. Deluje tudi iz map na disku.

## Predogled na lokalnem računalniku

```powershell
python -m http.server 8000 -d docs/help
# odpri http://localhost:8000/
```

ali preprosto odpri `docs/help/index.html` v brskalniku.

## Objava

### Možnost A: GitHub Pages (pripravljeno)

Repozitorij ima `.github/workflows/pages.yml`. Po pushu na `main`:

1. GitHub → repozitorij → **Settings → Pages → Build and deployment → Source** izberi **GitHub Actions**.
2. Workflow *Help site* naloži mapo `docs/help/` kot artefakt in jo objavi.
3. Naslov bo najverjetneje `https://itresitve.github.io/Rotula/` (natančen URL izpiše workflow oz. Settings → Pages).

Če Pages še ni vklopljen, workflow ne bo objavil ničesar; to je nastavitev repozitorija, ne kode.

### Možnost B: obstoječa stran resitve.si (priporočeno kot glavni vir)

Kopiraj vsebino mape `docs/help/` na spletni strežnik, npr. v `/rotula/navodila/`:

```
https://www.resitve.si/rotula/navodila/       → izbira jezika
https://www.resitve.si/rotula/navodila/sl/    → slovenski Knowledge Base
https://www.resitve.si/rotula/navodila/sl/kb/ean13-se-skenira.html → primer How-To članka
https://www.resitve.si/rotula/navodila/sl/manual.html#text → poglavje Besedilo v referenčnem priročniku
https://www.resitve.si/rotula/navodila/en/    → English Knowledge Base
```

Kazalo na strani `resitve.si/rotula/` najdoda povezavo »Navodila« na to mapo. Enako mapo lahko uporabiš kot vir
za morebitni gumb »Odpri na spletu« v oknu pomoči (sidro trenutne teme je isto kot njen ID).

## Preverjanje

Test `HelpSiteTests` preveri, da imata oba jezika vseh 12 tem v referenčnem priročniku, da so ID-ji enaki kot v
`HelpCatalog`, ter da imata oba jezika Knowledge Base z iskanjem in vsaj osmimi How-To članki.
Po spremembi pomoči zaženi generator in teste; generirane datoteke se committajo skupaj s spremembo.
