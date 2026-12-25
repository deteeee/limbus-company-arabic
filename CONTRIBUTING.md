# Helping with the translation

You don't need to know any programming. You can write in Arabic or English.

## Report a mistake

Open an [issue](../../issues/new/choose) and pick **Translation mistake**. A screenshot, the place in the game and your suggested correction are all it takes.

## Please don't edit the files in `ar` by hand

The game doesn't join Arabic letters or write from right to left by itself, so the text in those files is stored already joined and reversed. Text typed in normally shows up broken in the game. Put the correction in an issue in normal Arabic, and it will be converted for the next release.

## Style

- Modern Standard Arabic, not a dialect.
- The Arabic follows the meaning of the game's English text.
- Verbs and adjectives match the gender of the person speaking or spoken to.
- Vowel marks only where they help the reader.

## The app

The source is in [app](app). `build.bat` builds it with the C# compiler that comes with Windows.
