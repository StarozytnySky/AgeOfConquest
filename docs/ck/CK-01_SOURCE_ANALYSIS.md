# CK-01 — Analiza źródeł Celtic Kings: Rage of War

Baza odniesienia: wyłącznie dostarczone `CK_RageOfWar.rar`. Żaden plik Imperivm nie był użyty. Nie uruchamiano oryginalnych EXE. Nie dołączamy oryginalnych grafik, skryptów, muzyki, map ani tekstu instrukcji do dystrybucji AgeOfConquest.

## Wynik inwentaryzacji
- SHA-256 archiwum: `b779317f8a1a21f0cb9b6836f06a7453c0addc11110a87c3a1f940dd758e8e9e`.
- 72 wpisy, 65 plików, 439 096 881 bajtów po rozpakowaniu według nagłówków RAR.
- 15 wybranych plików odczytano w całości i sprawdzono ich CRC RAR, w tym instrukcję (38 stron), data.pak, local.pak, PATCH1.PAK, update.pak i przykładowe BFHP.
- Pakiety z sygnaturą HMMSYS PackFile: zweryfikowano granice indeksów, unikalność nazw i zakresy wpisów. Łącznie 5330 rekordów indeksów (nie unikalnych zasobów między pakietami).

| Pakiet | Rekordy indeksu | Wynik |
|---|---:|---|
| assets.pak | 3410 | Indeks i dwie wybrane definicje XML odczytane |
| data.pak | 876 | Cały pakiet odczytany, 286 definicji klas XML poprawnie sparsowanych |
| local.pak | 924 | Indeks odczytany |
| outlines.pak | 108 | Indeks odczytany |
| PATCH1.PAK | 8 | Indeks odczytany; definicja terenu identyczna z assets.pak |
| update.pak | 4 | Indeks odczytany |

Szczegóły maszynowe: `SOURCE_INVENTORY.json`. Indeks HMMSYS ma nagłówek 40 B, liczbę rekordów i długość katalogu (little endian, offset 32/36), a rekordy wykorzystują wspólny prefiks poprzedniej nazwy oraz parę offset/rozmiar. To empirycznie sprawdzony format tych sześciu plików, nie ogólna specyfikacja wszystkich wydań.

## Co rzeczywiście potwierdza materiał

**Jednostki i renderowanie:** `assets.pak: ENTITIES/UNITS/GSWORDSMAN/GSWORDSMAN.ENT.XML` definiuje osiem wariantów/kierunków, osobne warstwy jednostki i cienia, przesunięcie sprite'a od punktu kotwiczenia, animacje i czas akcji. Przykład miecznika: 7 klatek idle, 15 walk, 15 fight, 20 death (liczba wierszy tekstury); 8 kolumn. Sekwencja walk trwa 825 ms; attack 1065 ms, moment akcji 639 ms. Sekwencje mają też zeroczasowe wpisy brzegowe. Nie należy utożsamiać wszystkich wierszy, wpisów timeline i klatek odtwarzania. Nie zakładamy identycznych wymiarów i czasów dla pozostałych jednostek.

**Teren:** `TERRAIN/TERRAINS.XML` (assets oraz PATCH1) zawiera 16 uporządkowanych warstw: ziemia, trzy trawy, skały, drogi, piasek, fale, skały przybrzeżne, płytka/głęboka woda, rzymskie drogi, warstwa invalid. Tekstury sezonowe spring/autumn/winter. Osobne animowane warstwy wody mają po 10 klatek. Mountain rocks oznaczono jako niedostępne dla ruchu; deep water ma osobny znacznik ruchu wodnego. Brak dowodu na dokładne odwzorowanie projekcji kamery na podstawie tych definicji.

**Generator:** `data.pak: RANDOMMAP/*.RM.XML` zawiera siedem klasycznych rodzin i dodatkowy szablon Empty; szablony bitmapowe mają rotacje, odbicia, odkształcenia i kolory semantyczne. Limity graczy zależą od rozmiaru; szczegóły w `MAP_TEMPLATE_REFERENCE.json`. Nie dekodowano bitmap z randommap.pak. Nie twierdzimy, że obecny generator odtwarza oryginalne seedy.

**Interfejs:** `data.pak: INTERFACE/INFOBAR/` i `INTERFACE/CMDBAR/` potwierdzają górny pasek informacji zależny od wyboru oraz dolny pasek rozkazów. Referencyjny pasek rozkazów 1024×53, tła mają inne prostokąty. Górna warstwa dla Galów przewiduje obszar 1600×80 i portret, zdrowie, zdrowie armii, wartości, kolejkę, ekwipunek. Definicja bohatera przewiduje cztery sloty. Nie kopiujemy zasobów UI ani układu piksel w piksel; odtwarzamy organizację i funkcje, z elastycznym skalowaniem.

**Dane:** `CLASSES/*.SC.XML` (286 klas), `VXCONST.INI`, `FORMATIONS.XML`, `COMMANDS.XML`, `ITEMS.XML`, `BONUS.XML`, `BALLANCE CHANGES.TXT` (pisownia z archiwum), `AI/AI.INI`, skrypty SubAI. W CK-02 opisano tylko właściwości i dokumentację, nie przepisano kodu skryptów.

## Otwarte zadania analizy

- `randommap.pak` i `config.ini` rozpoczynają się od LZIS, `minimap.pak` od LZSS. Nie dekodowano tych strumieni. Sygnatura HPFS w wybranych BFHP nie oznacza, że wszystkie pliki BFHP są identycznym kontenerem (data003 ma nagłówek RIFF/AVI).
- VQ, RLE/MMP, globalny `rle.mmp`, indeksy CHM i wewnętrzne dane map wymagają kolejnej analizy. Nie odczytano sprite'ów do gotowych tekstur Unity.
- `update.xml` wspomina dostępność patcha 1.16; nie jest to potwierdzenie wersji działającego EXE ani kolejności nadpisywania zasobów.
- Przed CK-04 potrzebne zrzuty/obserwacje rzeczywistej gry w znanej rozdzielczości (preferowana 1024×768), pomiar stosunku osi terenu, skali jednostek i obszaru gry. Nie wymyślamy kąta kamery.
- Reguły z instrukcji mogą różnić się od danych; finalną interpretację ustalić na podstawie kontrolowanych obserwacji oryginalnej gry.

Status: **inwentaryzacja i podstawowe formaty odczytane; pełne dekodowanie zasobów i pomiar runtime otwarte**.
