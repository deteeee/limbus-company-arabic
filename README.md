<img src="images/logo.png" width="120" alt="">

# Limbus Company Arabic Translation

[![Downloads](https://img.shields.io/github/downloads/deteeee/limbus-company-arabic/total?label=downloads&color=961820&style=for-the-badge&labelColor=1b1617)](../../releases)
[![Version](https://img.shields.io/github/v/release/deteeee/limbus-company-arabic?label=version&color=961820&style=for-the-badge&labelColor=1b1617)](../../releases/latest)
[![Stars](https://img.shields.io/github/stars/deteeee/limbus-company-arabic?color=c49a54&style=for-the-badge&labelColor=1b1617)](../../stargazers)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-support%20me-c49a54?logo=kofi&logoColor=white&style=for-the-badge&labelColor=1b1617)](https://ko-fi.com/ddete)

[Install](#install) · [Update notices](#update-notices-optional) · [Questions](#questions) · [Report a mistake](../../issues/new/choose) · [Support](#support)

![A story scene in Arabic](images/story.jpg)

An unofficial fan translation of **Limbus Company** into Modern Standard Arabic. It uses the game's own "Select Custom Language" feature.

## Install

1. Download `LimbusArabic.exe` from [Releases](../../releases/latest) and run it.
2. Press the big red button. The app finds the game and turns Arabic on.
3. Open the game from Steam as usual. It is now in Arabic.

<img src="images/app.png" width="420" alt="The app's window, ready to install">

**Windows warning:** Windows may say "Windows protected your PC", because this free app has no paid signature. Press **More info**, then **Run anyway**. The full source code is in [app](app).

## Update notices (optional)

The app can tell you about a new version before the game starts, and one click installs it. The notice appears once per release. To get it, do one of these:

- **Use the desktop shortcut.** Start the game with **Limbus Company Arabic**, which the app puts on your desktop.
- **Keep using Steam.** Open the app and click the link at the bottom that mentions Steam. It copies a line for you. In Steam, right-click Limbus Company, choose **Properties**, and paste the line into **Launch Options**. You only do this once.

Without either of these, the game still works in Arabic. Open `LimbusArabic.exe` whenever you want to check for a new version.

## Install without the app

1. Download `Limbus-Arabic.zip` from [Releases](../../releases/latest).
2. In Steam, right-click Limbus Company, then choose **Manage** and **Browse local files**.
3. Put the whole `ar` folder inside `LimbusCompany_Data\Lang`. Create `Lang` if it isn't there.
4. Start the game, press **Select Custom Language** on the title screen and choose `ar`.

You won't get update notices this way.

## What is translated

- Main story, events and Identity stories
- Battle dialogue and voice lines
- Skills, passives, status effects and E.G.O Gifts
- Menus and the game's interface

## Known issues

- The text was translated with the help of AI and checked in several passes, but not every line has been read. Expect some mistakes in meaning or grammatical gender.
- Text added by game updates stays in English until the translation is updated.
- The sin resistance row on the Identity info screen may show small squares, because that label uses a game font without Arabic letters.

## Questions

**How do I go back to English?** Open `LimbusArabic.exe` and click the last link at the bottom left. It removes the translation after asking you to confirm.

**What does the app change?** It writes the translation folder and the language setting inside the game's `Lang` folder. It puts a shortcut on your desktop, keeps a copy of itself in your user folder, and keeps the previous translation in the game folder when it updates. It only talks to this project's GitHub page, and it never runs anything it downloads.

**Is this official?** No. It is made by a fan. The game itself offers "Select Custom Language", and this project uses that feature.

## Found a mistake?

[Report it here](../../issues/new/choose) with a screenshot and, if you can, the correction you suggest. You can write in Arabic or English. See [CONTRIBUTING.md](CONTRIBUTING.md) for how the translation is written.

## Support

The translation is free and always will be. If you enjoy it, starring the project helps other players find it. If you would like to leave a tip, there is a [Ko-fi page](https://ko-fi.com/ddete). Tips are optional and don't unlock anything.

## Credits

- Limbus Company © Project Moon. This is a free fan project. It is not affiliated with or endorsed by Project Moon.
- The font is a modified IBM Plex Sans Arabic, renamed "Limbus Arabic" as its licence requires. © IBM Corp., SIL Open Font License 1.1, see [OFL.txt](ar/Font/OFL.txt).
