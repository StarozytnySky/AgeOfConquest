# CK-02 — Specyfikacja referencyjna mechanik

Źródła: instrukcja `Manual.pdf` (numery fizycznych stron PDF), dane z `data.pak` wskazane poniżej oraz próbki definicji z `assets.pak`. Wszystkie wartości archiwalne są obserwowanymi danymi referencyjnymi, nie potwierdzonym zachowaniem konkretnej uruchomionej wersji. Brakujące szczegóły nie są uzupełniane regułami Imperivm.

## Rozgrywka, mapa i gracze
- Manual s. 5–9: tutorial, przygoda, single player, multiplayer, zapisy i edytor. W strategicznej rozgrywce do 8 uczestników, konfigurowalny naród, bonus, trudność, drużyna i kolor; pojedynczy gracz może mieć do 7 przeciwników komputerowych. Multiplayer odroczony implementacyjnie, ale model danych musi obsłużyć do 8 graczy i sojusze.
- Rozmiary Small/Normal/Huge: 8×8, 16×16, 32×32 ekranów referencyjnych. Nie utożsamiamy ekranu z metrem ani sektorem Unity. Rodziny Coastal, Continent, Island, Large islands, Mediterranean, Mountainous, Small islands. `MAP_TEMPLATE_REFERENCE.json` podaje rzeczywiste limity szablonów (np. Continent small 4; Coastal small 0). Znaczenie zera i dostępność w menu potwierdzić.
- Opcje wyłączania jaskiń, namiotów Teutonów, Stonehenge, ruin, posterunków, dodatkowych wiosek, dodatkowych twierdz i zwierząt. Warunki zwycięstwa: eliminacja, limit punktów oraz dwa limity czasu (ocena militarna/punkty). Początkowa populacja twierdzy 50/100/150; domyślne złoto dla map losowych 2500; sezony wiosna/jesień/zima; opcje mgły i eksploracji osobno.
- Manual s. 10–11: mgła rozróżnia nieodkryte, odkryte, aktualnie widoczne. Mapa pod Space pokazuje odkryty teren, osady, widoczne jednostki i powiadomienia, nie jedynie geometryczny podgląd świata.

## Lokalna gospodarka i zaopatrzenie
- Manual s. 10–11, 14–19, 30: wyłącznie złoto i żywność, przechowywane i wydawane lokalnie w osadach; produkcja złota w twierdzach, żywności w wioskach. Muły/łodzie przewożą zasoby, przejęcie/zniszczenie transportu ma konsekwencje; oddziały głodują bez jedzenia, a karmienie regeneruje zdrowie. Nie ma globalnego magicznego magazynu.
- `VXCONST.INI`: produkcja co 2000 ms; bazy produkcji złota 24 i żywności 20 na 100 populacji według komentarza; wzrost populacji co 20000 ms, grupa chłopów 5, minimalna populacja 10. Żywność zużywana w odstępach 10000 ms, spadek zdrowia 5 co 5000 ms, parametr granicy zdrowia 10%. Wartości rozpatrywać wraz z modyfikatorami, skryptami i szybkością gry; nie traktować nazw stałych jako kompletnego wzoru.
- Twierdze zawierają ratusz, kuźnię, koszary, arenę, karczmę i budynek religijny zależny od nacji. Wioska ma centrum i domy. Populacja jest lokalna; rekrutacja polega na wyposażaniu mieszkańca, sprzęt i ulepszenia odblokowują rodzaje jednostek. Ratusz kontroluje obiekty twierdzy. Posterunki, porty, namioty Teutonów, jaskinie, studnie, ruiny, Stonehenge, item holders. Budynki są istniejącą infrastrukturą do zdobywania i napraw, nie klasycznym RTS-em z dowolnym stawianiem baz. Wyjątek: budowa katapulty na polu bitwy (1–10 załogantów, manual s. 25/31).
- Manual s. 11: przejmowanie przez rozkaz Capture, redukcję lojalności do zera, odbudowę lojalności po przerwaniu; neutralne wioski/posterunki w multiplayer mogą przejść od razu. `VXCONST.INI` zawiera interwały lojalności 2000 ms i limit zmiany 10 na interwał; pełny algorytm i wyjątki do potwierdzenia.
- Posterunki kamienne: 2000 złota, 8 złota na 2 s (manual s.18 i VXCONST). Drewniane sprzedają żywność; transport przez porty i statki. Fortyfikacje strzelają zależnie od załogi.

## Jednostki i walka
`UNIT_REFERENCE.csv` zawiera 25 rekordów klas (w tym dwa warianty Teuton Raider i klasy bazowe), pola odziedziczone przez hierarchię XML, koszty tylko z tabeli manuala s. 26 tam, gdzie można powiązać. Jednostki wartości prędkości, zasięgu i promienia pozostają jednostkami oryginału, nie m/s. Przykładowo miecznik galijski: HP 250, obrażenia 6–16, obrona 2/12, szybkość 80; Hastatus: 220, 8–20, 32/0, 60. Nie podstawiać do obecnych jednostek bez kalibracji skali i czasu.

- Typy obrażeń slashing/piercing, dwa rodzaje obrony, minimum/maksimum obrażeń zależne od różnicy poziomów i obrony (manual s. 12). Bazowa interpolacja i zaokrąglenie wymagają testów. Nie mylić tego z prostą redukcją procentową pancerza.
- Poziom zwiększa zdrowie o 5 (bohater 20). Doświadczenie z zabijania i treningu, trening nie zabija, lecz może ranić. `VXCONST.INI`: ExpA=100, ExpB=180, ExpT=10, LevelExpDivider=8; komentarze opisują przyrost progu z poziomem i doświadczenie zależne od poziomu celu. Potrzebne sprawdzenie indeksowania poziomów i dodatków.
- Umiejętności: obrona pierwszego uderzenia, obrażenia zależne od zdrowia celu, narastające obrażenia przeciw temu samemu celowi, cios śmierci, szarża, trample, spike, splash, wampiryzm i wolność od przyłączenia do bohatera. Druidzi i kapłani mają różne rytuały i zdolności. Brakujące formuły, zasięgi i czasy pozyskiwać z dalszych badań, nie zgadywać.
- Bohater dowodzi maksymalnie 50 jednostkami (manual s. 13, klasa Hero max_army=50); doświadczenie oddziału i bonus od bohatera, formacje, osobny ekwipunek. Model nie może ograniczać całej frakcji do jednego bohatera. `Hero` ma heroarmyexpgain=25, `VXCONST` ExpFromArmyDivider=10 — odrębne właściwości, nie przypisywać tej samej formule.
- Formacje Line/Block/Horse Wings w manualu; `FORMATIONS.XML` definiuje dodatkowo Ranged Wings i domyślne Horse Wings. Rozmieszczenie zależne od klasy (jazda/skirmisher/wojownik/wsparcie), bonusy podczas Stand ground. Dostępność czwartej formacji i interpretacja pól Bonus* do potwierdzenia.
- Statyczne animacje ośmiokierunkowe mają moment akcji niezależny od renderowania, np. miecznik 639 ms w sekwencji 1065 ms. Współczesny silnik ma deterministyczny zegar i osobny zegar prezentacji; nie uzależniać trafień od wyświetlenia klatki.

## Interakcja i przygoda
Manual s. 27–31: ruch bez atakowania, Attack (w tym attack-move), Capture, Explore, Train, Patrol, Stand ground, budowa katapulty, załadunek złota/żywności i wyładunek desantu; rozkazy bohatera i zaklęcia; Shift kolejkuje rozkazy. LPM wybiera, PPM wykonuje rozkaz domyślny, Ctrl+PPM alternatywny. Ctrl+1–9 zapisuje wybór, 1–9 przywołuje, Home centruje, Space mapa. F5 dyplomacja, F7 wybór drużyny przygodowej, F6/F9 szybki zapis/odczyt, F10 menu. Obecne skróty debug/rekrutacji nie mogą kolidować w trybie klasycznym.
Manual s. 29: przedmioty pasywne i aktywne, niektóre ograniczone użyciem. Definicje XML zawierają bonusy i warunki, górny pasek bohatera 4 sloty (CK-01). Stonehenge (s.20) rytuały wymagają określonej liczby kapłanów/druidów, wpływają na świat. Przygoda: drużyna przemieszczająca się między mapami, zadania/notatki, rozmowy, przedmioty i cele; edytor s.32–37 pozwala tworzyć scenariusze i przygody z jednostkami, obiektami, terenem, obszarami, graczami, skryptami i konwersacjami. Kampanie własne, nie kopiujemy historii ani dialogów.

## Rejestr sprzeczności wymagających testów
| ID | Manual | Dane z pakietu | Następny krok |
|---|---|---|---|
| D01 | Cios śmierci poniżej 50% HP (s.13,22) | DeathBlowPerc=40 | Próg przy 39/40/41/49/50% |
| D02 | Spike: całe obrażenia s.13, połowa s.23 | SpikePerc=100 | Kontrolowany cios przeciw praetorianinowi |
| D03 | Gladiator defensive stand s.23 | RGladiator speciality puste | Porównać pierwsze uderzenia |
| D04 | Liberatus splash + freedom s.24 | RLibera­tus freedom,trample damage | Sprawdzić typ ataku i sąsiednie jednostki |
| D05 | Mule 400 HP s.26 | Wagon (baza) 200 HP; historyczna notatka speed 80, baza speed 50 | Sprawdzić konkretne klasy mułów i nadpisania |
| D06 | Wind of wisdom poniżej 40 s.20 | Notatki zmian zawierają późniejszy limit 20 | Test jednostek 19/20/21/39/40 |
| D07 | 3 formacje s.13 | 4 klasy w FORMATIONS.XML | Sprawdzić menu/rozkazy |
| D08 | Teuton tent niezależny 50, odnowa 2/32 s s.19 | TTentInitialArmy=40, SpawnRate=16000, CapturedArmy=20 | Obserwacja namiotu przed i po zdobyciu |
| D09 | Prędkość slow −40% s.8 | Speed1=700 względem Speed2=1000 | Pomiar czasu gry i dostępnych ustawień |

Nie rozstrzygamy konfliktów automatycznie. Osobne profile referencyjne i testy zgodności przed implementacją, zgodnie z CK-03.

Status: **główna specyfikacja udokumentowana, parametry szczegółowe i zgodność wykonawcza otwarte**.
