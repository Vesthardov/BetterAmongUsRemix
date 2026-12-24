# ♻ BetterAmongUs Remix ♻

A custom fork (remix) of **BetterAmongUs** with **Russian language support**, **Ping Stabilization**, **Automatic FPS Unlock**, improved anti-cheat checks, and compatibility with the latest **Among Us (`2026.12.1`)** version!

<p align="center">
  <img width="700" height="400" alt="BetterAmongUs-Logo" src="/assets/BetterAmongUs-Logo.png" />
</p>

<div align="center">
  <a href="https://discord.gg/vjYrXpzNAn" target="_blank">
    <img src="https://shields.io" width="220" height="50"/>
  </a>
</div>

---

## ✨ What's New in This Remix

* **Russian Language Support** — Toggle between English and Russian directly in *Better Options*.
* **Ping Stabilization** — Optimizes network thread priority and UDP packet resend parameters for smoother gameplay.
* **Automatic FPS Unlock** — Automatically disables VSync and unlocks FPS right on game startup.
* **Latest Game Support** — Updated compatibility for **Among Us `2026.12.1`**.
* **Bug Fixes & Anti-Cheat** — Fixed settings tab stability, uncensored in-game chat visibility, and enhanced RPC anti-cheat checks.

---

## 📥 Installation

> **Important:** The Releases page of this repository provides **only the `BetterAmongUs.dll` file** (without `BepInEx` and `dotnet` folders).

1. **Install the Base Mod First:**
   - Download the full archive (`BAU-Steam-Epic-MsStore-Ver.zip` or `BAU-Itchio-Ver.zip`) from the original repository: **[D1GQ/BetterAmongUs Releases](https://github.com/D1GQ/BetterAmongUs/releases)**
   - Extract all files and folders into your root `Among Us` installation directory.
2. **Install the Remix DLL:**
   - Download **`BetterAmongUs.dll`** from the **[Releases](../../releases)** section of this repository.
   - Navigate to `Among Us\BepInEx\plugins\` and replace the existing `BetterAmongUs.dll` with the downloaded one.
3. **Launch the Game:**
   - Start Among Us via Steam / Epic Games and open *Settings → Better Options* to configure new features.

---

## 🎮 Supported Game Versions

- ✅ AU **v2026.12.1**: (**BetterAmongUs Remix v1.3.4**)
- ✅ AU **v19.0.0** / **v2026.9.29**: (Original BAU v1.3.4)
- ✅ AU **v18.0.0** / **v2026.8.18**: (BAU v1.3.3 Hotfix 1)
- ✅ AU **v17.2.0** / **v2026.3.17**: (BAU v1.3.3)

---

## 💬 Commands

* `/help` - Show command help.
* `/commands` - List all available commands.
* `/dump` - Save the log to the desktop.
* `/player {id}` - Show information about a player.
* `/players` - Show information about all players.
* `/setprefix {prefix}` - Change the command prefix.
* `/kick {id}` - Kick a player. **Host Only**
* `/ban {id}` - Ban a player. **Host Only**
* `/forceskip {count votes}` - Force ends a meeting. **Host Only**
* `/endgame` - Force end the game. **Host Only**
* `/removeplayer {identifier}` - Remove a player from local Anti-Cheat data by Friend Code or HashPuid.
* `/removeall` - Remove all players from local Anti-Cheat data.

---

## 🇷🇺 Описание и установка (На русском)

**BetterAmongUs Remix** — улучшенный форк клиентского мода **BetterAmongUs** с поддержкой новой версии **Among Us (`2026.12.1`)**, русским языком, стабилизацией пинга и авто-анлоком FPS.

### Что добавлено в ремиксе:
* **Русский язык** — переключение интерфейса мода между английским и русским в настройках (*Better Options*).
* **Стабилизация пинга** — оптимизация сетевого соединения, приоритета процесса и переотправки UDP-пакетов.
* **Автоматическая разблокировка FPS** — отключение вертикальной синхронизации и снятие лимита кадров сразу при входе в игру.
* **Поддержка Among Us `2026.12.1`** — убраны предупреждения о несовместимости версий.
* **Исправления** — улучшена стабильность меню настроек, убрана цензура чата в геймплее и доработан античит RPC.

### Как установить:
1. **Сначала установите базовый мод от оригинального автора:**
   - Скачайте полный архив (`BAU-Steam-Epic-MsStore-Ver.zip`) со страницы **[D1GQ/BetterAmongUs Releases](https://github.com/D1GQ/BetterAmongUs/releases)**.
   - Распакуйте все папки и файлы из архива в корневую папку с `Among Us.exe`.
2. **Установите файл ремикса:**
   - Скачайте **`BetterAmongUs.dll`** из раздела **[Releases](../../releases)** этого репозитория.
   - Перейдите в папку `Among Us\BepInEx\plugins\` и замените стандартный `BetterAmongUs.dll` на скачанный.
3. **Запустите игру** через Steam или Epic Games.

---

## Credits

- **Original Head Developer**: [D1GQ](https://github.com/D1GQ)
- **Original Contributors**: [Nyx](https://github.com/DeveloperNyx), [At0mBomba](https://github.com/At0mBomba)
- **Remix Maintainer**: [Vesthardov](https://github.com/Vesthardov)

## Disclaimer

**BetterAmongUs Remix** is an unofficial, fan-made mod for **Among Us**. It is not affiliated with, endorsed by, or associated with **InnerSloth LLC** or the official **Among Us** game. All trademarks and copyrights related to **Among Us** are the property of **InnerSloth LLC**. This mod is created purely for entertainment purposes and to enhance the gaming experience!
