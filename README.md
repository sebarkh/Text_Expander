# Text Expander

Mały program dla Windows, który po naciśnięciu skrótu klawiszowego wpisuje zdefiniowany tekst
(adres e-mail, podpis, formułkę) w dowolnym oknie. Działa z zasobnika systemowego.

## Instalacja

Pobierz `Text_Expander.exe` z zakładki [Releases](https://github.com/sebarkh/Text_Expander/releases) i uruchom.
Program ma wbudowany instalator (jeden plik, ok. 90 KB) – pokaże okno, w którym wybierasz:

- folder instalacji (domyślnie `%LOCALAPPDATA%\Programs\Text Expander`),
- uruchamianie przy logowaniu jako administrator – dzięki temu skróty działają także w oknach administratora,
- skrót w menu Start i na pulpicie,

albo **Uruchom bez instalacji** (wersja przenośna – konfiguracja obok pliku .exe).

Aktualizacja: uruchom nowy `Text_Expander.exe` i kliknij *Aktualizuj* – konfiguracja zostaje.
Deinstalacja: *Ustawienia → Aplikacje* albo menu w zasobniku → *Odinstaluj...*
(plik `TextExpander.txt` z Twoimi skrótami nie jest usuwany).

Windows SmartScreen może ostrzec przy pierwszym uruchomieniu – plik jest podpisany własnym certyfikatem autora.

Wymagania: Windows 10/11 x64 (używa wbudowanego .NET Framework 4.8).

## Konfiguracja

Plik `TextExpander.txt` w folderze programu (menu w zasobniku → *Otwórz konfigurację*).
Zmiany są wczytywane automatycznie po zapisaniu pliku.

```
# Skrót<TAB lub spacja>Tekst
RAlt+P user@example.com
RAlt+D Dzień dobry
Ctrl+Shift+F1 Pozdrawiam serdecznie
!d Tekst pod lewym Alt+D (składnia ! ^ + # jak w AutoHotkey)
```

- Modyfikatory: `Alt`/`LAlt`, `RAlt`/`AltGr`, `Ctrl`/`LCtrl`, `RCtrl`, `Shift`/`LShift`, `RShift`, `Win`/`LWin`, `RWin`.
- Klawisz główny: nazwa z [System.Windows.Forms.Keys](https://learn.microsoft.com/dotnet/api/system.windows.forms.keys), np. `J`, `F5`, `D1`, `OemOpenBrackets`.
- Komentarze: linie zaczynające się od `# `, `//` lub `;`.
- Skróty z modyfikatorami są dopasowywane dokładnie (`RAlt+J` nie zadziała przy `RAlt+Shift+J`).

## Menu w zasobniku

- Otwórz / Przeładuj konfigurację
- Uruchamiaj z Windows jako administrator (włącza/wyłącza zadanie „SEB Text Expander” w Harmonogramie zadań)
- Uruchom ponownie jako administrator
- Odinstaluj... (gdy program jest zainstalowany)
- Zakończ

## Zmiany w 2.0

- Stan Alt/Ctrl/Shift/Win jest odczytywany z systemu w chwili naciśnięcia klawisza – koniec „zaciętego” prawego Alta,
  przez który skrót wywoływał się na samej literze.
- Autostart jako administrator (zadanie w Harmonogramie zamiast skrótu w folderze Autostart) – skróty działają w oknach administratora.
- Ponowne podłączenie hooka klawiatury po odblokowaniu ekranu, wybudzeniu i co 10 minut.
- Wbudowany instalator zamiast Inno Setup – jeden plik do pobrania.
- Program przepisany od nowa: jeden plik C#, .NET Framework 4.8, ok. 90 KB zamiast 116 MB.
- Wersja 1.0 (.NET 10) jest w gałęzi `archive/v1-net10` i tagu `v1.0`.

## Budowanie

`Build.cmd` – kompiluje `src\TextExpander.cs` wbudowanym w Windows kompilatorem `csc` (.NET Framework 4.8) do `bin\`.
Nie wymaga Visual Studio ani .NET SDK.

## Licencja

MIT – zobacz [LICENSE](LICENSE).
