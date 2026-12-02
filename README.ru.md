<p align="center">
  <img src="docs/banner.png" alt="Snow Crystal" width="100%">
</p>

# ❄️ Snow Crystal

<p align="center"><b>Рождественское волшебство для рабочего стола Windows</b></p>

<p align="center">
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows&logoColor=white">
  <img alt=".NET 8" src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white">
  <img alt="License: MIT" src="https://img.shields.io/badge/license-MIT-green">
  <img alt="Version 2.0.1" src="https://img.shields.io/badge/version-2.0.1-c0392b">
  <img alt="Christmas" src="https://img.shields.io/badge/%F0%9F%8E%84-Merry%20Christmas-2e7d32">
</p>

<p align="center"><b>🌐 <a href="README.md">English</a> · <a href="README.fa.md">فارسی</a> · <a href="README.de.md">Deutsch</a> · <a href="README.ru.md">Русский</a></b></p>

<h3 align="center">▶️ <b><a href="docs/promo.mp4">Смотреть видео на 20 секунд (со звуком: All I Want for Christmas Is You)</a></b></h3>

<p align="center">
  <a href="docs/promo.mp4"><img src="docs/promo.gif" alt="Snow Crystal demo (click for the video with sound)" width="720"></a>
</p>
<p align="center"><sub>Превью выше — беззвучный GIF; нажмите на него, чтобы открыть видео со звуком.</sub></p>

> 💡 *Плеер прямо на GitHub:* GitHub проигрывает видео со звуком внутри README, только если оно загружено через веб-редактор. Откройте README на GitHub, нажмите ✏️ **Edit** и перетащите `docs/promo.mp4` в текст. До этого ссылка выше открывает MP4-файл.

## 📚 Содержание

- [Возможности](#-возможности)
- [Скриншоты](#-скриншоты)
- [Загрузка и установка](#-загрузка-и-установка)
- [Использование](#️-использование)
- [Настройки](#️-настройки)
- [Музыкальный плеер](#-музыкальный-плеер)
- [Сборка из исходников](#️-сборка-из-исходников)
- [Структура проекта](#️-структура-проекта)
- [FAQ](#-faq)
- [Благодарности](#-благодарности)
- [Лицензия](#-лицензия)

## 🆕 Что нового в 2.0.1

- 🎶 **Проигрыватель не прерывается:** если песня уже играет на граммофоне, появление Санты (само по себе или по кнопке) больше не останавливает, не ставит на паузу и не приглушает её. Песня продолжается с обычной громкостью, пока вы сами её не остановите или пока она не закончится. Санта всё равно пролетает; его песня и «хо-хо-хо» ждут, пока проигрыватель освободится. Если включить плеер, пока поёт Санта, его песня по-прежнему плавно затихает.

## 🆕 Что нового в 2.0

- 🎅 **Санта поёт при появлении:** выбранная песня звучит, когда он прилетает (по кнопке или автоматически), если граммофон в этот момент не играет.
- 🔊 **Ровная громкость:** при включённой опции *Играть песню до конца* громкость остаётся одинаковой от начала до конца. Песня Санты теперь начинается с энергичной части, поэтому, когда он улетает, звук больше не стихает и не становится вдруг громким.
- 🐧 **Три пингвина**, которые плавно ходят вперевалку и скатываются только вниз по склону.
- 🎄 **Три ёлки** разного размера с мерцающими игрушками, которые можно перетаскивать (через виджет или трей до 5 ёлок).
- 🪟 **Виджет на рабочем столе:** обратный отсчёт до Рождества, маленький снеговик, воспроизведение/пауза/следующая и быстрые кнопки (позвать Санту, снегоуборщик, добавить ёлку). Его можно перетаскивать и включать или выключать в трее или настройках.
- 🚨 Мигалка на снегоуборщике, перемотка без щелчков и плавные переходы между плеером и Сантой.

<p align="center"><img src="docs/screenshot-trees.png" alt="Три ёлки, пингвины и снегоуборщик" width="720"></p>

## ✨ Возможности

<table width="100%">
<tr>
<td width="50%" valign="top">
<h3>❄️ Естественный снегопад</h3>
<p align="center"><img src="docs/images/screenshot-snow.png" alt="Снегопад" width="100%"></p>
Мягкие снежинки с глубиной резкости и ветром. Снег копится на панели задач и краях окон и осыпается, если окно сдвинуть. Другие темы: дождь, осенние листья, лепестки, светлячки или своё изображение.
</td>
<td width="50%" valign="top">
<h3>⛄ Слепить снеговика</h3>
<p align="center"><img src="docs/images/screenshot-snowman.png" alt="Снеговик" width="100%"></p>
Катайте снежки мышью по снегу на рабочем столе и ставьте их друг на друга. Три шара — снеговик с шапкой, шарфом, морковкой и руками-веточками. Обведите его кругом, чтобы он рассыпался.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<h3>🎄 Ёлка</h3>
<p align="center"><img src="docs/images/tree.png" alt="Ёлка" width="100%"></p>
Когда выпадет достаточно снега, на рабочем столе вырастает ёлка и украшается шарами и сияющей звездой. Шары можно перетаскивать.
</td>
<td width="50%" valign="top">
<h3>🎅 Санта и олени</h3>
<p align="center"><img src="docs/images/santa.png" alt="Санта и олени" width="100%"></p>
Санта с шестью оленями пролетает по верху экрана каждые несколько минут или по кнопке <em>Call Santa now</em>. По желанию — бубенцы и музыка.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<h3>🎶 Рождественская музыка</h3>
<p align="center"><img src="docs/images/player-red.png" alt="Музыкальный плеер" width="100%"></p>
Плеер в стиле граммофона. Цвет окна и пластинки берётся с обложки, диск вращается во время воспроизведения, по шкале можно перематывать.
</td>
<td width="50%" valign="top">
<h3>🐧 Пингвины</h3>
<p align="center"><img src="docs/images/penguins.png" alt="Позы пингвинов" width="100%"></p>
Пингвины естественно ковыляют (шесть поз выше), разбегаются и скользят на животе по снегу.
</td>
</tr>
<tr>
<td width="50%" valign="top">
<h3>🚜 Снегоуборщик</h3>
<p align="center"><img src="docs/images/snowplow.png" alt="Снегоуборщик" width="100%"></p>
Когда снега становится много, гусеничный снегоуборщик может его расчистить. Его также можно вызвать вручную.
</td>
<td width="50%" valign="top">
<h3>🧹 Лопата, гирлянда и дополнения</h3>
<p align="center"><img src="docs/images/shovel.png" alt="Значок лопаты" width="100%"></p>
<p align="center"><img src="docs/images/plow.png" alt="Кнопка снегоуборщика" height="72"> &nbsp; <img src="docs/images/shovel.png" alt="Кнопка лопаты" height="72"></p>Убирайте снег руками или снегоуборщиком — у обоих вариантов в настройках есть значки. Также: гирлянда, визуальный робот-пылесос, искатель сокровищ и складной персидский ковёр.
</td>
</tr>
</table>

> ℹ️ Интерфейс программы **только на английском**. Этот README доступен на четырёх языках.

## 📷 Скриншоты

<p>Эти кадры сняты с реального запуска Snow Crystal (промо-видео — запись экрана той же сессии).</p>

<table width="100%">
<tr>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-snow.png" alt="Снегопад на рабочем столе в стиле Windows" width="100%">
  <br><em>Снегопад на рабочем столе в стиле Windows</em>
</td>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-snowman.png" alt="Готовый снеговик" width="100%">
  <br><em>Готовый снеговик</em>
</td>
</tr>
<tr>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-tree.png" alt="Ёлка" width="100%">
  <br><em>Ёлка</em>
</td>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-music.png" alt="Музыкальный плеер" width="100%">
  <br><em>Музыкальный плеер</em>
</td>
</tr>
<tr>
<td width="50%" align="center" valign="top">
  <img src="docs/images/screenshot-santa.png" alt="Пролёт Санты" width="100%">
  <br><em>Пролёт Санты</em>
</td>
<td width="50%" align="center" valign="top">
  <img src="docs/images/icon.png" alt="Значок Snow Crystal" width="100%">
  <br><em>Значок Snow Crystal</em>
</td>
</tr>
</table>

## 📦 Загрузка и установка

**Официальную программу** скачайте со страницы [последнего релиза](https://github.com/OWNER/SnowCrystal/releases/latest): возьмите `SnowCrystal.exe` и запустите. Установка и .NET не нужны (всё уже внутри файла).

> Если SmartScreen покажет предупреждение: **More info → Run anyway**.

Официальный exe уже содержит две рождественские песни. Сами файлы в этот репозиторий не входят (авторские права). Если собираете из исходников, положите свои копии `christmas-tree.mp3` и `all-i-want.mp3` в папку `src/Barfi/Assets/Music/` (с теми же именами) и пересоберите.

## 🖱️ Использование

- Программа работает в **области уведомлений** (❄️ рядом с часами). Левый щелчок — настройки, правый — меню (Settings, Christmas music, Pause, Quit…).
- `SnowCrystal.exe --music` открывает плеер. `SnowCrystal.exe --demo` запускает короткий показ возможностей (настройки не сохраняются).
- Настройки: `%APPDATA%\SnowCrystal\settings.json`.

## ⚙️ Настройки

| Вкладка | Содержимое |
|---|---|
| **Snow** | Тема погоды, интенсивность / размер / скорость / ветер, поверх всех окон или только рабочий стол, накопление снега, пингвины, снеговик, снегоуборщик или лопата, очистка снега, гирлянда |
| **Santa & Music** | Санта, бубенцы, музыка при пролёте Санты, выбор песни, играть до конца, *Call Santa now*, *Open Christmas music* |
| **Tools** | Катание снежков мышью, снеговики, робот-пылесос (плюс ярлык на рабочем столе), искатель сокровищ, звуковые эффекты, персидский ковёр |
| **Advanced** | Запуск с Windows, пауза в полноэкранном режиме, экономный режим (30 fps), пауза, скрыть окно, выход |

## 🎶 Музыкальный плеер

<p align="center"><img src="docs/images/player-red.png" alt="Музыкальный плеер" width="560"></p>

Открывается из меню в трее (**Christmas music**) или со вкладки *Santa & Music*. Диск вращается во время воспроизведения, цвет окна берётся с обложки (красный для Mariah Carey, чёрный для Lady Gaga), шкалу можно перетаскивать.

Если граммофон в этот момент не играет, при пролёте Санты песня может включаться автоматически: **«Christmas Tree» (Lady Gaga)** и **«All I Want for Christmas Is You» (Mariah Carey)**. Если песня уже играет, она продолжается с обычной громкостью, пока вы её не остановите или пока она не закончится; Санта всё равно пролетает, а его песня и «хо-хо-хо» ждут.

<details>
<summary><b>🛠️ Сборка из исходников</b></summary>

```bash
# .NET 8 SDK (Windows, or Linux/macOS with EnableWindowsTargeting)
dotnet publish src/Barfi/Barfi.csproj -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableWindowsTargeting=true -o publish
dotnet test src/Barfi.Tests -p:EnableWindowsTargeting=true
```

На выходе — один автономный файл `SnowCrystal.exe`. Папки проекта по-прежнему называются <em>Barfi</em> (прежнее имя программы).

</details>

<details>
<summary><b>🗂️ Структура проекта</b></summary>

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

**Тормозит ли компьютер?** Пауза в полноэкранных приложениях, есть режим 30 fps.

**Кнопка перестала реагировать?** Исправлено в 1.8.0: закрытые окна создаются заново, все команды защищены. Журнал: `%APPDATA%\SnowCrystal\log.txt`.

**Пылесос удаляет значки?** Нет, это только визуальный эффект; файлы и позиции не меняются.

**Как удалить?** Выйти через трей, удалить exe и папку `%APPDATA%\SnowCrystal`.

**Есть ли в программе другой язык?** Нет. Интерфейс только на английском; этот README — на четырёх языках.

</details>

## 🙏 Благодарности

- Идея, дизайн и персонажи: **Mohammad mahdi Rahmati baher**.
- Сделано на C# / .NET 8, WPF и многослойных окнах Win32.
- 🎵 Песни: **«All I Want for Christmas Is You» — Mariah Carey** и **«Christmas Tree» — Lady Gaga** — локальные файлы владельца проекта для личного использования; все права принадлежат исполнителям и лейблам, лицензия MIT на них не распространяется. Перед публикацией удалите `src/Barfi/Assets/Music/*.mp3`.
- Промо-видео — запись экрана SnowCrystal.exe 1.8.0 под Wine (`--demo` запускает демонстрацию). Обои и панель задач на видео — только фон записи, не часть программы.

## 📄 Лицензия

[MIT](LICENSE) © 2026 Mohammad mahdi Rahmati baher (кроме песен).

<p align="center">🎄 С Рождеством и Новым годом! ❄️</p>
