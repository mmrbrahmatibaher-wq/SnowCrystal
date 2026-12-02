<p align="center">
  <img src="docs/banner.png" alt="Snow Crystal" width="100%">
</p>

# ❄️ Snow Crystal

<p align="center"><b>Weihnachtszauber für deinen Windows-Desktop</b></p>

<p align="center">
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows&logoColor=white">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white">
  <img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-green">
  <img alt="Version 2.0.1" src="https://img.shields.io/badge/version-2.0.1-c0392b">
  <img alt="Christmas" src="https://img.shields.io/badge/%F0%9F%8E%84-Merry%20Christmas-2e7d32">
</p>

<p align="center"><b>🌐 <a href="README.md">English</a> · <a href="README.fa.md">فارسی</a> · <a href="README.de.md">Deutsch</a> · <a href="README.ru.md">Русский</a></b></p>

<h3 align="center">▶️ <b><a href="docs/promo.mp4">20-Sekunden-Video ansehen (mit Ton: All I Want for Christmas Is You)</a></b></h3>

<p align="center">
  <a href="docs/promo.mp4"><img src="docs/promo.gif" alt="Snow Crystal demo (click for the video with sound)" width="720"></a>
</p>
<p align="center"><sub>Die Vorschau oben ist ein stummes GIF; ein Klick öffnet das Video mit Ton.</sub></p>

> 💡 *Player direkt auf GitHub:* GitHub spielt ein Video mit Ton nur dann direkt im README ab, wenn es über den Web-Editor hochgeladen wurde. README auf GitHub öffnen, ✏️ **Edit** anklicken und `docs/promo.mp4` in den Text ziehen. Bis dahin öffnet der Link oben die MP4-Datei.

## 📚 Inhalt

- [Funktionen](#-funktionen)
- [Screenshots](#-screenshots)
- [Download und Installation](#-download-und-installation)
- [Verwendung](#️-verwendung)
- [Einstellungen](#️-einstellungen)
- [Musik-Player](#-musik-player)
- [Aus dem Quellcode bauen](#️-aus-dem-quellcode-bauen)
- [Projektstruktur](#️-projektstruktur)
- [FAQ](#-faq)
- [Credits](#-credits)
- [Lizenz](#-lizenz)

## 🆕 Neu in 2.0.1

- 🎶 **Der Grammophon-Player hat Vorrang:** Läuft bereits ein Lied im Vinyl-Player, unterbricht Santas Ankunft (von selbst oder über *Santa rufen*) es nicht mehr — kein Stopp, keine Pause, kein Absenken und kein Ausblenden. Das Lied läuft in normaler Lautstärke weiter, bis Sie es stoppen oder es endet. Santa fliegt trotzdem; sein eigenes Lied und das Ho-Ho-Ho warten, bis der Player frei ist. Starten Sie den Player, während Santa singt, wird sein Lied wie bisher ausgeblendet.

## 🆕 Neu in 2.0

- 🎅 **Santa singt bei Besuchen:** Sein gewähltes Lied läuft bei der Ankunft (gerufen oder automatisch), wenn der Grammophon-Player nicht bereits spielt.
- 🔊 **Gleichbleibende Lautstärke:** Mit *Lied bis zum Ende spielen* bleibt die Lautstärke von Anfang bis Ende gleich. Santas Lied beginnt jetzt am Beat-Drop, wird beim Abflug also nicht erst leise und dann plötzlich laut.
- 🐧 **Drei Pinguine**, die flüssig watscheln und nur bergab rutschen.
- 🎄 **Drei Weihnachtsbäume** in verschiedenen Größen mit funkelnden, verschiebbaren Kugeln (über Widget oder Tray bis zu 5).
- 🪟 **Desktop-Widget:** Countdown bis Weihnachten, kleiner Schneemann, Play/Pause/Weiter und Schnelltasten (Santa rufen, Schneepflug, Baum hinzufügen). Frei verschiebbar, ein- und ausschaltbar über Tray oder Einstellungen.
- 🚨 Rundumleuchte auf dem Schneepflug, knackfreies Spulen und weiche Überblendungen zwischen Player und Santa.

<p align="center"><img src="docs/screenshot-trees.png" alt="Drei Bäume, Pinguine und der Schneepflug" width="720"></p>

## ✨ Funktionen

<table width="100%">
<tr>
<td width="50%" valign="top">
<h3>❄️ Natürlicher Schneefall</h3>
<p align="center"><img src="docs/images/screenshot-snow.png" alt="Schneefall" width="100%"></p>
Weiche Flocken mit Tiefenunschärfe und Wind. Schnee sammelt sich auf der Taskleiste und an Fensterkanten und fällt ab, wenn du ein Fenster verschiebst. Weitere Themen: Regen, Herbstlaub, Blüten, Glühwürmchen oder ein eigenes Bild.
</td>
<td width="50%" valign="top">
<h3>⛄ Schneemann bauen</h3>
<p align="center"><img src="docs/images/screenshot-snowman.png" alt="Schneemann" width="100%"></p>
Schneebälle mit der Maus auf dem Desktop-Schnee rollen und stapeln. Drei Kugeln ergeben einen Schneemann mit Mütze, Schal, Karottennase und Ästen. Einen Kreis um ihn ziehen lässt ihn zerfallen.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<h3>🎄 Weihnachtsbaum</h3>
<p align="center"><img src="docs/images/tree.png" alt="Weihnachtsbaum" width="100%"></p>
Bei genug Schnee wächst ein Baum auf dem Desktop und schmückt sich mit Kugeln und einem leuchtenden Stern. Die Kugeln kannst du verschieben.
</td>
<td width="50%" valign="top">
<h3>🎅 Weihnachtsmann & Rentiere</h3>
<p align="center"><img src="docs/images/santa.png" alt="Weihnachtsmann und Rentiere" width="100%"></p>
Der Weihnachtsmann und seine sechs Rentiere fliegen alle paar Minuten — oder auf Knopfdruck mit <em>Call Santa now</em> — über den Bildschirm. Optional mit Schlittenglocken und Musik.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<h3>🎶 Weihnachtsmusik</h3>
<p align="center"><img src="docs/images/player-red.png" alt="Musik-Player" width="100%"></p>
Ein Player im Grammophon-Stil. Fenster und Scheibe übernehmen die Farbe des Covers, die Platte dreht sich beim Abspielen, und du kannst in der Zeitleiste spulen.
</td>
<td width="50%" valign="top">
<h3>🐧 Pinguine</h3>
<p align="center"><img src="docs/images/penguins.png" alt="Pinguin-Posen" width="100%"></p>
Pinguine watscheln natürlich (die sechs Posen oben), rennen und rutschen auf dem Bauch über den Schnee.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<h3>🚜 Schneepflug</h3>
<p align="center"><img src="docs/images/snowplow.png" alt="Schneepflug" width="100%"></p>
Wenn der Schnee tief genug ist, kann ein Raupen-Schneepflug ihn räumen. Du kannst ihn auch selbst schicken.
</td>
<td width="50%" valign="top">
<h3>🧹 Schaufel, Lichter und Extras</h3>
<p align="center"><img src="docs/images/shovel.png" alt="Schaufel-Symbol" width="100%"></p>
<p align="center"><img src="docs/images/plow.png" alt="Pflug-Schaltfläche" height="72"> &nbsp; <img src="docs/images/shovel.png" alt="Schaufel-Schaltfläche" height="72"></p>Schnee per Hand oder mit dem Pflug räumen — beide Optionen haben Symbole in den Einstellungen. Außerdem: Lichterkette, ein visueller Saugroboter, ein Schatzsucher und ein faltbarer Perserteppich.
</td>
</tr>
</table>

> ℹ️ Die Benutzeroberfläche ist **nur auf Englisch**. Dieses README gibt es in vier Sprachen.

## 📷 Screenshots

<p>Diese Bilder stammen von einem echten Lauf von Snow Crystal (das Promo-Video ist eine Bildschirmaufnahme derselben Sitzung).</p>

<table width="100%">
<tr>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-snow.png" alt="Schneefall auf einem Windows-ähnlichen Desktop" width="100%">
  <br><em>Schneefall auf einem Windows-ähnlichen Desktop</em>
</td>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-snowman.png" alt="Ein fertiger Schneemann" width="100%">
  <br><em>Ein fertiger Schneemann</em>
</td>
</tr>
<tr>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-tree.png" alt="Der Weihnachtsbaum" width="100%">
  <br><em>Der Weihnachtsbaum</em>
</td>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-music.png" alt="Der Musik-Player" width="100%">
  <br><em>Der Musik-Player</em>
</td>
</tr>
<tr>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-santa.png" alt="Der Weihnachtsmann fliegt vorbei" width="100%">
  <br><em>Der Weihnachtsmann fliegt vorbei</em>
</td>
<td width="50%" align="center" valign="top">
  <img src="docs/images/icon.png" alt="Das Snow-Crystal-Symbol" width="100%">
  <br><em>Das Snow-Crystal-Symbol</em>
</td>
</tr>
</table>

## 📦 Download und Installation

**Die offizielle App** steht im [aktuellen Release](https://github.com/OWNER/SnowCrystal/releases/latest) bereit: `SnowCrystal.exe` herunterladen und starten. Keine Installation, keine .NET-Runtime nötig (eigenständig).

> Bei einer SmartScreen-Warnung: **Weitere Informationen → Trotzdem ausführen**.

Die offizielle Release-exe enthält die beiden Weihnachtslieder. Die Dateien selbst liegen aus urheberrechtlichen Gründen nicht in diesem Repository. Beim Bauen aus dem Quellcode eigene Kopien von `christmas-tree.mp3` und `all-i-want.mp3` nach `src/Barfi/Assets/Music/` legen (gleiche Dateinamen) und neu bauen.

## 🖱️ Verwendung

- Die App läuft im **Infobereich** (❄️ neben der Uhr). Linksklick öffnet die Einstellungen, Rechtsklick das Menü (Settings, Christmas music, Pause, Quit…).
- `SnowCrystal.exe --music` öffnet den Player. `SnowCrystal.exe --demo` spielt eine kurze Funktions-Tour (Einstellungen werden nicht gespeichert).
- Einstellungen: `%APPDATA%\SnowCrystal\settings.json`.

## ⚙️ Einstellungen

| Tab | Inhalt |
|---|---|
| **Snow** | Wetterthema, Stärke / Größe / Tempo / Wind, über allen Fenstern oder nur Desktop, Schneeanhäufung, Pinguine, Schneemann, Pflug oder Schaufel, Schnee entfernen, Lichterkette |
| **Santa & Music** | Weihnachtsmann, Schlittenglocken, Musik beim Vorbeiflug, Liedwahl, bis zum Ende spielen, *Call Santa now*, *Open Christmas music* |
| **Tools** | Schneebälle rollen, Schneemänner bauen / entfernen, Saugroboter (plus Desktop-Verknüpfung), Schatzsucher, Soundeffekte, Perserteppich |
| **Advanced** | Mit Windows starten, Pause bei Vollbild, Stromsparmodus (30 fps), Pause, Fenster ausblenden, Beenden |

## 🎶 Musik-Player

<p align="center"><img src="docs/images/player-red.png" alt="Musik-Player" width="560"></p>

Über das Tray-Menü (**Christmas music**) oder den Tab *Santa & Music*. Die Scheibe dreht sich beim Abspielen, die Fensterfarbe folgt dem Cover (rot für Mariah Carey, schwarz für Lady Gaga), und du kannst in der Zeitleiste spulen.

Wenn der Grammophon-Player nicht bereits spielt, kann beim Vorbeiflug ein Lied automatisch einblenden: **„Christmas Tree“ (Lady Gaga)** und **„All I Want for Christmas Is You“ (Mariah Carey)**. Läuft bereits ein Lied, bleibt es in normaler Lautstärke, bis Sie es stoppen oder es endet; Santa fliegt trotzdem, sein Lied und das Ho-Ho-Ho warten.

<details>
<summary><b>🛠️ Aus dem Quellcode bauen</b></summary>

```bash
# .NET 8 SDK (Windows, or Linux/macOS with EnableWindowsTargeting)
dotnet publish src/Barfi/Barfi.csproj -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableWindowsTargeting=true -o publish
dotnet test src/Barfi.Tests -p:EnableWindowsTargeting=true
```

Das Ergebnis ist eine eigenständige `SnowCrystal.exe`. Die Projektordner heißen noch <em>Barfi</em> (der ursprüngliche Name).

</details>

<details>
<summary><b>🗂️ Projektstruktur</b></summary>

```
SnowCrystal/
├── src/
│   ├── Barfi/            # Windows app (tray, settings, music player, overlays) → SnowCrystal.exe
│   │   └── Assets/       # icon, button icons, Music/ (songs + covers)
│   ├── Barfi.Core/       # simulation & renderer (Weather, Fun, Gfx, Rug, Settings, art.pak.z)
│   └── Barfi.Tests/      # xUnit tests
├── tools/                # art pipeline, icon/rug generators, promo tools
├── docs/                 # banner, promo video/GIF, screenshots, images/
├── Barfi.sln
└── LICENSE
```

</details>

<details>
<summary><b>❓ FAQ</b></summary>

**Bremst es den PC?** Pausiert bei Vollbild-Apps, optionaler 30-fps-Modus.

**Ein Button reagierte nicht mehr?** In 1.8.0 behoben: geschlossene Fenster werden neu erstellt, alle Befehle sind abgesichert. Protokoll: `%APPDATA%\SnowCrystal\log.txt`.

**Löscht der Saugroboter Icons?** Nein, er ist rein visuell; Dateien und Positionen bleiben unberührt.

**Deinstallieren?** Über das Tray beenden, exe und `%APPDATA%\SnowCrystal` löschen.

**Gibt es eine andere Sprache in der App?** Nein. Die Oberfläche ist nur auf Englisch; dieses README gibt es in vier Sprachen.

</details>

## 🙏 Credits

- Idee, Design und Figuren: **Mohammad mahdi Rahmati baher**.
- Gebaut mit C# / .NET 8, WPF und Win32-Layered-Windows.
- 🎵 Lieder: **„All I Want for Christmas Is You“ – Mariah Carey** und **„Christmas Tree“ – Lady Gaga** — lokale Dateien des Projektinhabers für den privaten Gebrauch; alle Rechte bei den Künstlern und Labels, nicht von der MIT-Lizenz abgedeckt. Vor einer Weitergabe `src/Barfi/Assets/Music/*.mp3` entfernen.
- Das Promo-Video ist eine Bildschirmaufnahme von SnowCrystal.exe 1.8.0 unter Wine (`--demo` spielt die Tour). Hintergründe und Taskleiste im Video sind nur Kulisse, nicht Teil der App.

## 📄 Lizenz

[MIT](LICENSE) © 2026 Mohammad mahdi Rahmati baher (ausgenommen die Lieder).

<p align="center">🎄 Frohe Weihnachten und ein gutes neues Jahr! ❄️</p>
