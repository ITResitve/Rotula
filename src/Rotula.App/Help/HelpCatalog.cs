namespace Rotula.App.Help;

/// <summary>One topic of the built-in help: a stable id, a title and a small markdown-like text (see <see cref="HelpWindow"/>).</summary>
internal sealed record HelpTopic(string Id, string Title, string Body);

/// <summary>The built-in, context-sensitive help. Slovenian and English texts are embedded in the program, so F1 works without a network.</summary>
internal static class HelpCatalog
{
    private static readonly Dictionary<string, (string Title, string Body)> Sl = new(StringComparer.Ordinal)
    {
        ["overview"] = ("Pregled in prvi koraki", """
# Pregled oblikovalnika
F1 odpre pomoč za del, ki ga trenutno uporabljate: izbrano besedilo, črtno kodo, sliko, več objektov, okno za podatke, tiskanje …
## Prvi koraki
- Orodja so v stolpcu na levi. Klikni orodje (Besedilo, Črtna koda, Slika, pravokotnik …) in nato klikni na etiketo, da predmet dodaš.
- Predmet izbereš s klikom. Shift+klik doda še en predmet v izbor. Klik in vlečenje po praznem prostoru naredi pravokotni izbor.
- Izbor premakneš z miško ali s puščicami: ena puščica = ena pika, Shift+puščica = osem pik. Delete izbriše izbrane predmete (razen zaklenjenih).
- Lastnosti izbranega predmeta so na desni. Vsaka sprememba se takoj pokaže na platnu in jo lahko vrneš z Razveljavi (Ctrl+Z).
- Meni Pogled ima mrežo, pripenjanje, ravnila in povečavo. Meni Uredi ima kopiranje, lepljenje, podvajanje, poravnavo in vrstni red.
- Plasti in Seznam objektov kažeta vse predmete na etiketi. Z gumbi gor/dol spremeniš vrstni red risanja.
## Kaj še lahko
- V lastnostih etikete (ko ni izbran noben predmet) nastaviš širino, višino, DPI, robove, pisavo in kodiranje.
- Slika ima lahko svojo pot s spremenljivkami – poglej temo Slike.
- Besedilo in črtne kode lahko vsebujejo {{spremenljivka}}; poglej temo Spremenljivke in izrazi.
- .rotula je izvirni format. ZPL uvoziš in izvoziš prek menija; Prikaži kodo ZPL pokaže, kaj bo šlo na tiskalnik.
- F1 v oknu za podatke, tiskanje, graditelju GS1/QR ali pri privzetih vrednostih odpre pomoč za tisto okno.
"""),
        ["text"] = ("Besedilo, pisave in oblikovanje", """
# Besedilo in pisave
## Dodajanje in urejanje
1. Klikni orodje za besedilo in nato klikni na etiketo.
2. V panelu lastnosti v polju Besedilo vpiši besedilo. Lahko vsebuje {{spremenljivka}}; če spremenljivka ni napolnjena, se uporabi vzorec spremenljivke.
3. Za navadno besedilo na etiketi ne potrebuješ spremenljivke. Surove besede, kot so <b>mleko</b>, pri pisavi Windows pomenijo odebeljeno besedilo.
4. Besedilo lahko preimenuješ (polje Ime), ga zakleneš (Zakleni položaj) in mu nastaviš opravilo tiskanja Pogoji tiskanja.
## Pisave
- Pisava tiskalnika (npr. 0, A, B) je izrisana v tiskalniku: hitra je in majhna, a nima mehkih oblik in mešanih slogov.
- Pisava Windows (npr. Arial, Calibri) se izriše v sliko (Windows GDI/Skia) in pošlje kot ^GF. Zato jo lahko uporabiš za mehke robove, odebeljeno, poševno, podčrtano in bogato besedilo.
- Višina in širina v pikah (dpi etikete), velikost v točkah pri pisavah Windows, poravnava in slog so v panelu lastnosti.
- Odebeljeno/poševno/podčrtano pri tiskalniški pisavi ZPL ne pozna; Rotula te možnosti ponudi le pri pisavah Windows.
## Prelom in fitanje
- Vklopi Prelom besedila (prilagodi besedilo okvirju). Nato nastavi širino okvirja v pikah, največje število vrstic, dodaten razmik med vrsticami in zamik vislice.
- Text fit (koš orodje) lahko besedilo skrči ali poveča višino. Če izklopiš, ostane kot je; izrečeno besedilo se pri tisku odreže.
- Če se besedilo ne ujema, se prikaže oranžen znak/opozorilo; poglej seznam problemov.
## Maska vsebine
- Maska spremeni samo izpis, ne shranjenih podatkov. V polju Maska vsebine vsak znak * vzame naslednjo črko vrednosti, ostali znaki ostanejo dobesedno.
- Primer: vrednost AD951 in maska **C - ** /*/ dajeta ADC - 95 /1/.
- Besedilo za zadnjim * se doda na konec. Če zvezdice ni, se dobesedni del izpiše, vrednost pa za njim.
- Maska je dolga največ 200 znakov. Brez maske ostane vse kot prej.
## Bogato besedilo
- V besedilu s pisavo Windows lahko uporabiš <b>…</b> (odebeljeno), <i>…</i> (poševno) in <u>…</u> (podčrtano). Oznake se lahko mešajo in segajo preko več vrstic.
- Oznake delujejo tudi v vrednosti, ki jo vrne spremenljivka (npr. allergensbold). Neznane oznake ostanejo navadno besedilo.
- Pri tiskalniški pisavi oznake ostanejo vidne, saj ZPL v enem polju ne more mešati pisav.
"""),
        ["barcodes"] = ("Črtne kode in QR / GS1", """
# Črtne kode
## Dodajanje
1. Klikni orodje za črtno kodo (ali QR) in klikni na etiketo.
2. V lastnostih izberi Simbologija. Seznam je razvrščen po družinah in kaže ZPL kodo.
3. V polju Podatki vpiši vrednost, npr. 123456789 ali {{koda}}. Za QR kodo lahko odpreš graditelj vsebine QR (gumb v vrstici Podatki).
4. Za GS1-128 ali GS1 DataMatrix je na voljo graditelj GS1 (gumb v vrstici Podatki). V graditelju izbiraš aplikacijske identifikatorje in njihove vrednosti.
## Lastnosti
- Višina, modul (širina palice), razmerje široko/ozko; pri 2D kodah velikost modula, vrsta, nivo napake, stolpci/vrstice.
- Človeku berljiva vrstica: pri linearnih kodah vklopi “Natisni besedilo …”, izberi nad/pod. To je HRI, ki ga natisne tiskalnik.
- Maska vsebine: pri linearni kodi spremeni samo človeku berljivo vrstico (ne podatka!). Vsak * vzame naslednji znak, npr. AD951 z **C - ** /*/ da ADC - 95 /1/. Deluje pri pokončni kodi (Normal) s poreklom zgoraj levo; pri zasukani kodi in 2D kodah ostane običajen HRI.
- Kontrolni znak: odvisen od simbologije. Pri EAN/UPC ga tiskalnik doda sam. Za izračun uporabi tudi izrazne funkcije eancheck in code39check.
## Preverjanje
- Po vnosu se preveri velikost in oblika podatkov. Opozorila in napake so v seznamu problemov; rdeča napaka prepreči tisk, dokler je ne odpraviš.
- Prevelika ali premajhna koda je opozorilo glede kakovosti branja; lahko jo vseeno natisneš.
- Uporabljaj orodje Problems / Preglej; pritisni F1 za to temo tudi ko je izbrana črtna koda.
"""),
        ["images"] = ("Slike, spremenljive slike in nadomestna slika", """
# Slike
## Statična slika
1. Klikni orodje Slika in izberi datoteko (PNG, JPEG, BMP, GIF, WebP …).
2. V lastnostih nastavi širino in višino v pikah. Če pustiš 0, ostane velikost izvirnika oziroma razmerje.
3. Dither (npr. Floyd–Steinberg), Threshold in Invert določijo pretvorbo sivin v črno-belo. Točke se preračunajo za tiskalnik (DPI).
## Spremenljiva slika
- V polje Datoteka slike ({{spremenljivka}}) vpiši pot s placeholderji, npr. C:\slike\{{sku}}.png.
- Spremenljivka se izpolni za vsak zapis. Datoteka iz poti se naloži in izriše; na platnu in pri tiskanju se prikaže ista slika.
- Podprte so slike, ki jih bere Skia: PNG, JPEG, BMP, GIF, WebP. Datoteka se prebere šele, ko je treba narisati etiketo.
- Če pot ni polna, datoteka ne obstaja ali je ne moreš prebrati, se uporabi statična slika, ki si jo izbral pri gumbu Izberi drugo sliko ... — to je nadomestna slika.
- V ZPL gre slika kot ^GFA (vgrajena grafika) za vsak zapis. ^XG bi znal le priklicati shranjeno grafiko s stalnim imenom, zato ga ne uporabljamo za spremenljive poti.
## Nasveti
- Če imaš sliko brez prosojnih delov, uporabi Threshold za jasne robove. Foto slike bolje izgledajo z ditheringom.
- Za slike z veliko pikami je pretvorba počasnejša. Ciljna širina in višina naj bosta čim realnejši glede na tiskalnik.
"""),
        ["shapes"] = ("Oblike, črte in druga grafika", """
# Oblike in črte
- Orodja za pravokotnik, črto, krog, elipso in diagonalo so med orodji na levi. Klikni orodje in nato klikni ali povleci po etiketi.
- V lastnostih nastaviš širino in višino, debelino, barvo (črna/bela) in druge možnosti oblike.
- Obrnjen tisk (Reverse print) izriše lik v nasprotnih barvah in je uporaben za okvirje in poudarke.
- Simboli, uvoženi kot surovi ZPL, in predmeti, shranjeni na tiskalniku, se prikažejo kot nadomestni okviri, ker njihove vsebine Rotula ne pozna.
- Z ukazi Poravnaj, Enakomerno razporedi in vrstnim redom (naprej/nazaj) urediš razporeditev več predmetov.
- Vsa geometrija je v pikanah pri DPI etikete. Ne pozabi, da je točka pri 203 dpi približno 0,125 mm.
"""),
        ["arrange"] = ("Izbiranje, premikanje, poravnava in zaklep", """
# Izbiranje in razporejanje
## Izbor
- Klikni predmet. Shift+klik doda ali odvzame predmet iz izbora. Klik na prazno mesto izbor poveča; vlečenje po praznem prostoru izbere pravokotne predmete.
- Meni Uredi → Izberi vse (Ctrl+A) izbere vse predmete. Delete izbriše izbrane, če niso zaklenjeni.
- Zavihek Seznam objektov in Plasti prikazuje vse predmete; klik na vrstico izbere predmet.
## Premikanje in spreminjanje
- Vleci izbrane predmete z miško ali uporabi puščice (ena pika) in Shift+puščice (osem pik). S sidri (ankrajem) je predmet vezan na drug predmet ali na etiketo; v lastnostih spremeniš sidro in referenco.
- V meniju Pogled vklopi/izklopi mrežo in pripenjanje. Meni Uredi → Poravnaj (levo, desno, zgoraj, spodaj, sredina) in Enakomerno razporedi (vodoravno/navpično) deluje na več izbranih predmetov.
- Vrstni red risanja: Naprej, Nazaj, Na vrh, Na dno (meni Uredi).
- Obračanje za 90° najdeš v meniju Uredi/Lastnosti; pri vrtljivih oblikah in črtnih kodah upoštevaj, da ZPL nekatere rotacije ne podpira.
## Zaklep
- Zakleni položaj v lastnostih prepreči premikanje, spreminjanje velikosti in brisanje z miško ali tipkovnico. Predmet lahko še zmeraj izbereš in mu spremeniš druge lastnosti; odkleni ga z isto kljukico. Zaklep ne vpliva na tisk.
## Opombe
- Zgodovina Razveljavi/Ponovi (Ctrl+Z/Ctrl+Y) je po korakih. Spremembe spremenljivk in besedila v enem vnosu so en korak.
- Plasti niso prave skupine. ZPL ne pozna group/ungroup; več objektov urediš z večizborom, poravnavami in vrstnim redom.
"""),
        ["variables"] = ("Spremenljivke, vprašanja in izračuni", """
# Spremenljivke
## Kaj je spremenljivka
- Spremenljivka ima ime in vzorec (privzeto vrednost). V besedilo, črtno kodo ali pot slike jo vstaviš z {{ime}}.
- Vzorčna vrednost se pokaže na platnu in se uporabi, če ni podatka iz tabele. Pri tiskanju lahko vprašanja nadomestijo vzorec.
## Nastavitev
- Ko ni izbran noben objekt, so v panelu lastnosti pod Spremenljivke vrstice v obliki ime=vzorec, ena na vrstico. Isti gumb Privzete vrednosti ... odpre urejanje privzetih vrednosti.
- Vrednost posamezne spremenljivke lahko spremeniš tudi v vrstici privzete vrednosti. Vrsta spremenljivke (besedilo, datum, števec, vprašanje, izračun) je navedena pod imenom.
- Pri vprašanjih (Question) se pri tiskanju odpre dialog Pred tiskanjem: vpiši odgovor, izberi možnost ali potrdi privzeto. Obvezna polja in vzorec določiš v nastavitvah spremenljivke.
- Datumske spremenljivke lahko uporabljajo računalniško uro ali uro tiskalnika, premike (± dnevi), poslovne dneve in format datuma. Števci imajo začetek, korak in lahko si zapomnijo zadnjo vrednost.
- Globalne spremenljivke ZPL ne podpira; namesto njih uporabi spremenljivke etikete in podatke iz tabele.
## Uporaba v besedilu
- Primer: Cena: {{cena}} EUR. Privzeta vrednost cene je lahko 0,00; pri tiskanju jo vprašanje nadomesti.
- Če spremenljivka v podatkovni tabeli ne obstaja, ostane prazna in prikaže se opozorilo; ustvari spremenljivko z istim imenom kot stolpec.
- Za prazno vrednost prikaže oblikovalnik šrafiran okvir z imenom predloge, da objekt ostane klikljiv. To je samo prikaz na platnu, ne natisne se.
## Izrazi
- Izračunana spremenljivka ima formulo iz besedila, števil, imen spremenljivk, operatorja & za lepljenje in oklepajev.
- Funkcije: upper, lower, trim, length, left, right, substring, padleft, padright, replace, ifempty, coalesce, concat, join, repeat, title, number, date, fixed, money, percent, mask, lookup, allergens, allergensbold, eancheck, code39check.
- Primeri: number(cena, 'N2', 'sl-SI') da 1.234,50; fixed(cena, 2) da 1234.50; mask(koda, '**-**') da 12-34; lookup('b','a=Alpha;b=Beta') da Beta.
- Formule ne morejo brati datotek, klicati system ukazov ali se vrteti v zanki. Napake kažejo mesto znaka v formuli in razlago.
"""),
        ["data"] = ("Združevanje podatkov (CSV, XLSX, baza)", """
# Združevanje podatkov
## Podatkovna datoteka
1. Meni Tiskalnik → Združevanje podatkov... (ali Odpri podatkovno datoteko...).
2. Izberi CSV, Excel (.xlsx) ali povezavo do baze. Pri CSV določiš ločilo in ali ima prva vrstica imena stolpcev.
3. Rotula prebere vrstice; vsaka vrstica bo ena etiketa. Prikazan je predogled izbrane vrstice in število zapisov.
## Povezava s spremenljivkami
- Stolpce poveži s spremenljivkami v zavihku Spremenljivke / Mapping. Če se ime stolpca ujema z imenom spremenljivke, se poveže samodejno.
- Če vrednost manjka, ostane vzorčna vrednost; opozorilo pojasni, kateri stolpec manjka.
- Pri števcih, datumih in izračunanih spremenljivkah se vrednosti izračunajo za vsak zapis posebej. Za tiskanje z zaporednimi številkami uporabi števec.
## Izbor, kopije in deljenje
- V zavihku Zapiski lahko obkljukaš, katere vrstice se natisnejo. Uporabi filter za iskanje po vrednosti.
- V zavihku Kopije in opravila nastavi kopije na zapis ali skupno količino; pri velikih zbirkah se delo razdeli na več opravil.
- Zavihka Check in print / Zapiski prikazujeta težave po vrsticah. Napake v posamezni vrstici lahko preskočiš ali ustaviš celoten tisk (Invalid record policy).
## Drugo
- Podatki se ne shranijo v .rotula; shrani se le pot do datoteke in povezave. Zato datoteka na drugem računalniku mora biti dostopna na enaki poti.
- Če je etiketa vezana na podatkovno bazo, povezavo in poizvedbo nastaviš v pregledu podatkov. Rotula podpira tudi izvajanje poizvedb samo za branje; nevarne funkcije so zavrnjene.
- Za enkratno tiskanje brez tabele uporabi vprašanja (Prompt) pri spremenljivkah.
"""),
        ["zpl"] = ("ZPL: uvoz, izvoz, šablone in popravki", """
# ZPL
- Meni Datoteka → Uvozi ZPL... naloži obstoječo .zpl datoteko. Kar Rotula razume, spremeni v predmete; nerazumljene ukaze ohrani kot surovi ZPL in jih zapiše naprej.
- Prikaži kodo ZPL pokaže ukaze, ki jih Rotula ustvari iz etikete. Urejanje je mogoče za napredne uporabnike; spremembe v urejevalniku veljajo za etiketo do naslednje spremembe oblikovanja.
- Izvoz ZPL (Datoteka → Izvoz → ZPL) zapiše datoteko. Če je etiketa nastala iz .zpl in je nisi spremenil, se shrani izvirnik do potankosti enak (tudi komentarji in presledki).
- Če pri urejanju obstoječe etikete spremeniš en element, Rotula zamenja le njegov blok; ostali ZPL ostane nespremenjen. Če dodaš nov element, zapiše celotno etiketo.
- Možnost View → Ohrani {{spremenljivke}} v ZPL datotekah: ko je vklopljena, {{ime}} ostane v izvozu kot placeholder za drug program. Privzete vrednosti zapiše kot {{ime=vrednost}} ali jih vneseš pri lastnostih spremenljivk.
- Format .rotula shrani ZPL izvirnik (Base64) in preveri prstni odtis; ob nalaganju ga uporabi le, če se ujema z trenutnim oblikovanjem.
- Shranjevanje v obliki shranjenega formata na tiskalniku (^DF/^XF) je napredna možnost; za običajni tisk uporabi Natisni.
- ZPL nima skupin (group/ungroup) in ukrivljenega besedila kot ukazov. Rotula zato teh ne izdeluje. Uporablja lahko le tisto, kar ZPL dejansko zna.
"""),
        ["printing"] = ("Tiskanje, predogled in izvoz", """
# Tiskanje in predogled
- Meni Tiskalnik → Natisni... (Ctrl+P) odpre okno za tisk. Izberi tiskalnik, količino in druge tiskalniške možnosti; potrdi z Natisni.
- Če je etiketa iz podatkovne tabele, lahko natisneš le izbrane zapise, kopije na zapis in po želji izvedeš predogled.
- Predogled pokaže, kako bo etiketa natisnjena. Če se slika na platnu razlikuje od predogleda, preveri pisave Windows (izris kot slika), dithering slike in opcijo prikaza napak.
- Izvoz: Datoteka → Izvoz → Slika PNG, Slika JPEG ali Dokument PDF. PDF je vektorski, kjer je mogoče; Windows pisave in slike so vgrajene kot slike.
- Listi z etiketami (PDF) razporedijo več etiket na stran lista. V Sheet Layout nastaviš stolpce, vrstice, robove in vodila.
- V Tiskalnik → Odpri tiskalno postajo... lahko pripraviš postajo za večkratno tiskanje brez urejanja etikete. PIN in ostale nastavitve so v istem meniju.
- Če se prikazuje opozorilo o decimalni vejici ali merjenju, preveri jezik in merske enote. Težave so v seznamu problemov, F1 ob izbrani etiketi pokaže navodila za izbran objekt.
"""),
        ["label-setup"] = ("Lastnosti etikete in merila", """
# Lastnosti etikete
- Klikni na prazno mesto etikete, da panel lastnosti pokaže lastnosti etikete (ali meni Etiketa → Lastnosti etikete).
- Širina in višina: vpiši vrednost in izberi enoto (mm, palce, pike). DPI je ločljivost tiskalnika (203, 300, 600 …) in vpliva na število pik.
- Robovi (levo, zgoraj, desno, spodaj) premaknejo vsebino znotraj etikete. Velikost etikete je vedno v pikanah pri izbranem DPI.
- Privzeta pisava: nadrejena pisava za besedila, ki nimajo svoje. Privzeti zasuk velja za predmete, ki nimajo svojega kota.
- Kodiranje: UTF-8 (^CI28), CP850 ali CP1252. Ujema se z znaki, ki jih želiš natisniti. ^CI28 omogoča šumnike.
- Medij in sledenje: vrsta medija (kontinuirano, z etiketami) in način sledenja (premikanje medijev). Te nastavitve gredo v ZPL glavo.
- Print: Quantity (količina), PauseEvery (pavza po N etiketah) in Replicates. Te nastavitve se uporabijo pri tiskanju; posamezno lahko spremeniš v dialogu Natisni.
- Zaklep je na posameznem predmetu, ne na etiketi. Lastnosti etikete se shranijo v .rotula in se ne pošiljajo kot ZPL podatki, razen kar je del glave.
"""),
        ["keyboard"] = ("Bljižnjice na tipkovnici", """
# Bljižnjice
- F1 — pomoč za trenutni del programa (ta okna)
- Ctrl+Z / Ctrl+Y — Razveljavi / Ponovi
- Ctrl+C / Ctrl+X / Ctrl+V — Kopiraj / Izreži / Prilepi
- Ctrl+D — Podvoji izbrane predmete
- Ctrl+A — Izberi vse predmete
- Delete — Izbriši izbrane predmete (razen zaklenjenih)
- Puščice — premik izbranega za eno piko; Shift+puščice — za osem pik
- Ctrl+P — Natisni...
- Ctrl+M — Združevanje podatkov...
- Ctrl+S — Shrani; Ctrl+Shift+S — Shrani kot
- Ctrl+N — Nova etiketa; Ctrl+O — Odpri
- Ctrl+plus / Ctrl+minus — povečava; Ctrl+0 ali gumb Prilagodi etiketo oknu — celotna etiketa
## Miška
- Shift+klik — dodaj/odvzemi iz izbora
- Vlečenje po praznem prostoru — pravokotni izbor
- Vlečenje ročaja — spremeni velikost, vlečenje predmeta — premik
- Dvoklik na predmet — odpre njegovo glavno lastnost (kjer je na voljo)
- Če je zaklep vklopljen, premikanje/skupinsko spreminjanje ne deluje. Odkleni ga v lastnostih.
"""),
    };

    private static readonly Dictionary<string, (string Title, string Body)> En = new(StringComparer.Ordinal)
    {
        ["overview"] = ("Overview and first steps", """
# The designer at a glance
F1 opens help for the part you are currently using: the selected text, barcode, image, several objects, the data window, printing ...
## First steps
- Pick a tool on the left (Text, Barcode, Image, rectangle ...) and then click on the label to add it.
- Click an object to select it. Shift+click adds another object. Dragging on empty space draws a selection rectangle.
- Move the selection with the mouse or the arrow keys (one dot; Shift+arrow = eight dots). Delete removes the selected, unlocked objects.
- The right panel shows the properties of the selection. Every change is one undo step (Ctrl+Z). Layers shows all objects and their drawing order.
- The View menu has the grid, snapping, rulers and zoom; Edit has copy, paste, duplicate, align and z-order.
- Label properties (click empty space) set width, height, DPI, margins, default font and encoding.
"""),
        ["text"] = ("Text, fonts and formatting", """
# Text and fonts
## Adding and editing
1. Pick the text tool and click on the label.
2. In the property panel type the text in Text. It may contain {{variable}} placeholders; an empty value uses the variable's sample.
3. With a Windows font the tags <b>…</b>, <i>…</i> and <u>…</u> switch bold, italic and underline inside the same text (also inside a variable value). Other tags stay literal.
## Fonts
- Printer fonts (0, A, B ...) are drawn by the printer: small and fast, with one style per field.
- Windows fonts are drawn to a bitmap (^GF) and can be bold, italic, underlined or mixed rich text. Use them for smooth edges.
- Font height/width in dots, Windows size in points, alignment and style are in the properties.
## Wrapping and fit
- Turn on Word wrap (fit text in a box), then set the box width in dots, maximum lines, extra line spacing and hanging indent.
- Text fit can shrink the text or grow the height; with it off too-long text is clipped when printed.
## Contents mask
- A mask changes only the printed value. Every * takes the next character; all other characters are written as-is. Example: AD951 with **C - ** /*/ gives ADC - 95 /1/.
- Characters after the last placeholder are appended; a mask with no * prints its literal characters followed by the value. Maximum 200 characters.
- On a linear barcode the mask changes only the human-readable line, never the encoded data. It applies to upright barcodes (Normal, top-left origin); rotated and 2D barcodes keep the printer's HRI.
## Rich text
- In a Windows-font text <b>bold</b>, <i>italic</i> and <u>underlined</u> tags may be mixed and span lines. Unknown tags stay as text.
- Printer fonts cannot mix styles in ZPL, so tags remain literal there. Use allergens() CAPS for those.
"""),
        ["barcodes"] = ("Barcodes, QR and GS1", """
# Barcodes
1. Pick the Barcode (or QR) tool and click on the label.
2. Choose Symbology in the properties. The list is grouped by family and shows the ZPL command.
3. Type the Data, for example 123456789 or {{code}}. For QR codes the QR content builder is available; for GS1-128/DataMatrix use the GS1 builder.
4. Set height, module width, wide/narrow ratio, module size, error correction, columns/rows as your symbology offers.
- Human readable: turn the HRI line on/off and choose above/below (linear codes).
- Contents mask changes only the human-readable line of an upright linear barcode (e.g. AD951 with **C - ** /*/ gives ADC - 95 /1/); the bars still encode the unchanged data. Rotated barcodes and 2D codes keep the printer's HRI.
- Check digit options depend on symbology; EAN/UPC adds its check digit itself. eancheck and code39check exist for expressions.
- Problems and warnings appear in the problems list; an error prevents printing until fixed. A too small module is a readability warning.
"""),
        ["images"] = ("Images, variable images and the fallback", """
# Images
1. Pick the Image tool and choose a file (PNG, JPEG, BMP, GIF, WebP ...).
2. Set width and height in dots (0 keeps the source size or aspect ratio), Dither, Threshold and Invert.
## Variable image
- In Image file ({{variable}}) enter a path template such as C:\pics\{{sku}}.png. The placeholder is filled for every record; the file is loaded and drawn both on canvas and when printing.
- The image is embedded in ZPL as ^GFA for every record. ^XG could only recall a stored graphic with a fixed name, not a data-dependent path.
- When the path is empty or the file is missing/unreadable, the static image chosen with Choose other image ... is used — that is the fallback image.
- Supported: PNG, JPEG, BMP, GIF, WebP; the file is read only when the label is rendered and a read failure never stops printing.
"""),
        ["shapes"] = ("Shapes, lines and other graphics", """
# Shapes and lines
- The rectangle, line, circle, ellipse and diagonal tools are among the tools on the left. Pick one and click or drag on the label.
- Set width and height, thickness and colour (black/white) in the properties.
- Reverse print draws the shape in inverted colours and is useful for frames and highlights.
- Symbols imported as raw ZPL and objects stored on the printer appear as placeholder boxes because Rotula does not know their content.
- Use Align, Distribute and z-order (bring forward/back) to arrange several objects.
- All geometry is in dots at the label's DPI; at 203 dpi one dot is about 0.125 mm.
"""),
        ["arrange"] = ("Selecting, moving, arranging and locking", """
# Selecting and arranging
- Click selects an object; Shift+click adds/removes it from the selection. Drag on empty space draws a marquee. Ctrl+A selects all, Delete removes unlocked objects.
- Move with the mouse or the arrow keys (one dot; Shift = eight dots). An anchor ties an object to another object or the label.
- View has the grid and snapping. Edit → Align (left/right/top/bottom/centre) and Distribute (horizontally/vertically) work on several selected objects. Z-order: Bring forward, Bring to front, Send backward, Send to back.
- Lock position stops mouse/keyboard moving, resizing and deleting; the object can still be selected and edited. Unlock with the same check box. Locking does not affect printing.
- Layers and Objects show every object; use their rows and up/down buttons to change drawing order.
- ZPL has no group/ungroup command; use multi-selection, alignment and z-order instead.
"""),
        ["variables"] = ("Variables, questions and expressions", """
# Variables
- A variable has a name and a sample/default value. Use it as {{name}} in text, barcode data or an image path template.
- With nothing selected, Variables lists one name=sample per line. Default values ... edits the defaults. Plain variables read their value from the record or the sample.
- Question variables prompt before printing (text, number, date, choice); date variables can use the computer or printer clock, offsets and formats; counters have a start and step and may remember the last value; computed variables have a formula.
- Empty values draw a hatched placeholder on the canvas only, so the object remains clickable; nothing extra is printed.
## Expressions
- Literals, names, the & join operator and parentheses. Functions: upper, lower, trim, length, left, right, substring, padleft, padright, replace, ifempty, coalesce, concat, join, repeat, title, number, date, fixed, money, percent, mask, lookup, allergens, allergensbold, eancheck, code39check.
- Examples: number(cena, 'N2', 'sl-SI'), fixed(cena, 2), mask(koda, '**-**'), lookup('b','a=Alpha;b=Beta') = Beta.
- Expressions cannot read files, run code or loop. Errors give a position and an explanation. 27 built-in functions.
"""),
        ["data"] = ("Data merge (CSV, XLSX, database)", """
# Data merge
1. Printer → Data merge... (or Open data file...).
2. Choose a CSV, Excel (.xlsx) or a database connection. For CSV choose the delimiter and whether the first row has column names.
3. Each row becomes a label. The preview shows the chosen record and the total.
## Mapping and records
- Map columns to variables (Mapping tab). A column with the same name as a variable binds automatically. Missing values fall back to the sample and produce a warning.
- Tick records in the records tab; use the filter to find values. Copies and jobs sets copies per record or a fixed count.
- Problems are listed per record; choose whether a bad record is skipped or stops the batch.
- The data itself is not saved in .rotula, only the file path and mapping. Keep the file at the same path on other computers.
- For a one-off value use a Question (prompt) variable instead of a data file.
"""),
        ["zpl"] = ("ZPL: import, export, templates and patches", """
# ZPL
- File → Import ZPL... loads a .zpl file. Everything Rotula understands becomes objects; unknown commands are kept as raw ZPL and written back.
- Show ZPL shows the commands generated from the design. Editing them is for advanced users.
- File → Export → ZPL writes the file. A label opened from .zpl and not edited is saved back byte for byte (comments and spacing included).
- When editing an existing label, changing an element replaces only that element's ZPL block; other ZPL is untouched. Adding a new element writes the whole label.
- View → Keep {{variables}} in ZPL files keeps {{name}} in the export as a placeholder. Defaults may be written as {{name=value}}.
- Imports with templates keep the original ZPL source in the .rotula file and use it only when its fingerprint still matches the current design.
- ZPL has no group/ungroup and no curved-text command; Rotula does not produce them.
"""),
        ["printing"] = ("Printing, print preview and export", """
# Printing and preview
- Printer → Print... (Ctrl+P). Pick the printer, quantity and print options; confirm to print.
- A data-merge label offers selected records, copies per record and a preview before printing.
- Print preview simulates the printed label. If it differs from the canvas check Windows fonts, image dithering and problem warnings.
- File → Export → PNG image, JPEG image or PDF document. PDF uses vector shapes where possible; Windows text and images are embedded as bitmaps.
- Label sheets (PDF) place many labels on a page; Sheet Layout sets columns, rows, margins and guides.
- Printer → Open print station... prepares repeated printing without editing. PIN and other settings are in the same menu.
- Warnings in the problems list explain what to fix. Press F1 again for the topic of the selected object.
"""),
        ["label-setup"] = ("Label properties and units", """
# Label properties
- Click empty space on the canvas; the property panel then shows the label properties. Or Label → Label properties.
- Width and height are a number plus a unit (mm, inches, dots). DPI is the printer resolution (203, 300, 600 ...) and decides how many dots that is.
- Margins move content inside the label. All geometry is in dots at the chosen DPI.
- Default font is inherited by texts without their own. The default rotation applies to objects with no own rotation.
- Encoding: UTF-8 (^CI28), CP850 or CP1252. UTF-8 allows accented characters. Media type and tracking go into the ZPL header.
- Print: Quantity, PauseEvery and Replicates. They are used when printing and can be changed in the Print dialog for one job.
- Locking is per object, not per label. Label settings are saved in .rotula and only what belongs to the header is sent as ZPL.
"""),
        ["keyboard"] = ("Keyboard shortcuts", """
# Keyboard
- F1 — help for the current part of the program
- Ctrl+Z / Ctrl+Y — Undo / Redo
- Ctrl+C / Ctrl+X / Ctrl+V — Copy / Cut / Paste
- Ctrl+D — Duplicate
- Ctrl+A — Select all
- Delete — Delete selected (not locked) objects
- Arrow keys — move one dot; Shift+arrows — move eight dots
- Ctrl+P — Print...
- Ctrl+M — Data merge...
- Ctrl+S — Save; Ctrl+Shift+S — Save as
- Ctrl+N — New label; Ctrl+O — Open
- Ctrl+plus / Ctrl+minus — zoom; Fit label in window — whole label
## Mouse
- Shift+click — add/remove from selection
- Drag on empty space — rectangular selection
- Drag handles — resize; drag an object — move
- A locked object cannot be moved or deleted; unlock it in the properties.
"""),
    };

    /// <summary>The topics for the current interface language. Slovenian has its own text; other languages use English.</summary>
    public static IReadOnlyList<HelpTopic> For(string languageCode)
    {
        var source = string.Equals(languageCode, "sl", StringComparison.OrdinalIgnoreCase) ? Sl : En;
        return source.Select(kv => new HelpTopic(kv.Key, kv.Value.Title, kv.Value.Body)).ToList();
    }

    /// <summary>The topic with the given id, or the overview when the id is unknown.</summary>
    public static HelpTopic Find(string languageCode, string? id)
    {
        var all = For(languageCode);
        return all.FirstOrDefault(t => string.Equals(t.Id, id, StringComparison.Ordinal)) ?? all[0];
    }
}
