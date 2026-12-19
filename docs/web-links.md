# Open a label from a web page (`rotula:` links)

A link on a web page can open Rotula with a label in the editor, the way NiceLabel links work. Put this in an HTML page:

```html
<a href="rotula://open?url=https%3A%2F%2Ferp.example.com%2Frotula%2Fsklad.zpl">Odpri etiketo v Rotuli</a>
```

The address of the label is URL-encoded (`rawurlencode` in PHP, `encodeURIComponent` in JavaScript). The label can be a
`.zpl` file or a `.rotula` design. There are two forms:

| Link | Opens |
|---|---|
| `rotula://open?url=<address>` | a label on a web server (`http://` or `https://`); Rotula downloads it and opens it |
| `rotula://open?file=<path>` | a label on this computer or a file share; the path must be absolute (`C:\Labels\box.rotula`, `\\server\share\box.zpl`) |

A plain `http://` or `https://` address of a label is accepted as the program's first argument too (for example a
desktop shortcut to a label).

In PHP (for example a Dolibarr page):

```php
$link = 'rotula://open?url=' . rawurlencode('https://erp.example.com/rotula/nalepke/sklad.zpl');
echo '<a href="' . htmlspecialchars($link, ENT_QUOTES) . '">Odpri etiketo v Rotuli</a>';
```

## What happens when the link is clicked

- **A label on a web server** — Rotula first asks in a small dialog whether to open the label from that address. After the
  answer yes it downloads the file (at most 32 MiB, 30 seconds), keeps it in `%AppData%\Rotula\links` (or, when that folder cannot be written in a locked-down profile, in
  `%Temp%\Rotula\links`) and opens it in the editor like any other label. The file name is the name from the server (or the last part of the address), with the
  format added: a download whose first non-blank character is `{` becomes `.rotula`, anything else `.zpl`. Saving writes
  that downloaded copy; use Save as for another place.
- **A label on this computer or a file share** — opens directly, without a question.
- A download error (server not found, HTTP error, too large a file) is shown with the address.

The link opens the designer; it does not print. The opened label goes through the same ZPL reader (and shows the same
notices) as File > Open.

## Making the scheme known to Windows

The scheme is a per-user registry entry under `HKCU\Software\Classes\rotula`. Browsers ask the first time whether a page
may open Rotula.

- **Installer** — Inno Setup adds a task "Open rotula:// label links from web pages in Rotula" (ticked by default) and
  writes the registry entries for it. The MSI writes the same entries in HKLM when its existing `ASSOCIATE=1` property is
  on (the default); an administrator can set `ASSOCIATE=0` to install without the file association and the link handler.
- **Portable copy** — run once from the folder that holds `Rotula.App.exe`:

  ```
  Rotula.App.exe --register-links
  ```

  This writes the scheme for the current Windows account for that copy of the program. `Rotula.App.exe --unregister-links`
  removes it.

## Security

A `rotula:` link is a way for a page to name a label file, not to run anything else. A remote link always asks first and
shows the full address; a local link opens a file the page names. Only `http(s)` addresses are accepted as remote
addresses. The scheme handler points to the installed (or registered portable) `Rotula.App.exe` and passes the link as
the first argument, as for a `.rotula` file.
