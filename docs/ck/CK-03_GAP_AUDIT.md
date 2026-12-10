# CK-03 — Audyt zgodności AgeOfConquest 0.2.18

Audyt źródeł z dostarczonego pełnego ZIP-a 0.2.18 (nie z nieukończonego katalogu roboczego 0.2.19), porównany z CK-01 i CK-02. Stan nie jest pomiarem wykonawczym. Nie zmieniano logiki gry w tej wersji dokumentacyjnej.

| Obszar | Obecny kod | Różnica względem źródła | Decyzja |
|---|---|---|---|
| Kamera | ClassicCameraRig: pitch 60°, yaw 45°, zoom 10–44, start 28 | Kąt i skala nie zmierzone w CK; obecna kamera pokazuje zbyt duży obszar na zrzucie użytkownika | CK-04: kalibracja ze zrzutów, nie kopiowanie domysłów |
| Świat | WorldLayout: cztery prostokątne rozmiary 96×64 do 768×512 | CK ma trzy klasy 8/16/32 ekranów | Zachować sektory, wprowadzić klasyczny profil mapy po kalibracji |
| Jednostki | Model.cs: 5 archetypów, jedna wartość Damage, brak poziomów i dwóch obron | Dwie nacje, parametry dziedziczone, osobne umiejętności | CK-10/13: rozszerzyć dane, zachować stable ID/SoA/ECS |
| Gracze | Match.cs: stock[2], wiele warunków faction<2, AI frakcji 1 | Do 8 graczy, drużyny i dyplomacja | CK-13: PlayerId/TeamId, neutralność osobno, nie sam UI |
| Gospodarka | GetStock(faction), początkowo 300/220, dochód osad dopisywany do globalnej tablicy | Lokalne magazyny, ludność, muły, głód | Zastąpić model zasobów, bez globalnego domyślnego wspólnego stocku |
| Osady | SettlementState, CaptureTicks, automatyczna kontrola obszaru; 3 typy | Funkcjonalne budynki, lojalność, wejścia, załoga, naprawy, rozkaz Capture | CK-09/13: osada jako kolekcja budynków, oddzielić lojalność |
| Walka | Match: Damage, cooldown, jednoczesne obrażenia, automatyczne cele | Move i Attack to różne rozkazy, poziomy, umiejętności, timing, trening | Zachować deterministyczność, zastąpić reguły i katalog |
| Bohaterowie | UnitKind.Hero bez struktury oddziału, podstawowe FormationSlots | Przyłączenie do 50, role, bonusy, ekwipunek | CK-10/13: trwałe ID oddziałów, przyłączanie/odłączanie |
| Wizualizacja | EntityArmyRenderer, UnitArtLibrary, WorldArtCatalog: modele 3D | Warstwy 2.5D, 8 kierunków, osadzenie i cienie | CK-05/06: instancjonowane quady, atlasy/arrays, sortowanie, prezentacyjny zegar |
| Teren | TerrainSurfaceArt/ChunkTerrainRenderer: proceduralny PBR i cztery tekstury | Wielowarstwowy teren z ręcznie komponowanymi materiałami i przejściami | CK-07: własne tekstury o stylu CK, zachować streaming i heightfield |
| Roślinność | VegetationArt, ChunkVegetationRenderer: proceduralne korony 3D | Prerenderowane bogate sylwetki i cienie, większa skala optyczna | CK-08: sprite'y, zachować mapę przeszkód po kalibracji |
| Widok strategiczny | StrategicGroups/StrategicArmyRenderer: zagregowane diamenty, pełna kamera | Mapa przypominająca ujęcie z góry z terenem i powiadomieniami | CK-12: osobna prezentacja mapy, zachować indeks przestrzenny |
| Mgła | WorldFog: trzy stany, ostatnia znana osada | Zbliżony model; ustawienia No fog/No exploration osobno | Zachować i zweryfikować politykę pamięci |
| Nawigacja | NavigationGrid, HierarchicalRoutes, LocalAvoidance; drogi z premią | Nie ustalono dokładnych prędkości na terenach, ruch poza drogami wymagany | Zachować algorytmy, porównać koszty i przeszkody |
| Hydrologia | WorldHydrology: maski i potencjalne przeprawy | Porty, łodzie, statki i transport w oryginale | Zachować geometrię, dodać mechanikę CK-13 |
| Pory roku/pogoda | WorldEnvironment: 4 sezony, pogoda i opcjonalny cykl | 3 sezony referencyjne, brak dowodu na obecny cykl | W profilu klasycznym odłożyć dodatki |
| Terytoria | WorldTerritories: regiony i nakładka | Brak dowodu na mechaniczną kontrolę regionów w źródle | Wyłączyć domyślnie po przejściu na profil CK; nie usuwać bez audytu zależności |
| HUD | PrototypeView.OnGUI; u użytkownika zniekształcone glify, etykiety | Górny InfoBar, dolny CmdBar, różne widoki, klasyczne klawisze | Pilny CK-11.0: UI Toolkit bez IMGUI, testy PL/EN i skalowania; nie naprawiono w tym wydaniu |
| Launcher | Avalonia, manifest SHA-256, testy | Niezależny od oryginalnej grafiki | Zachować |
| Testy | Managed/Unity/launcher, stress 20k/50k | Brak testów porównawczych CK | Zachować, rozszerzyć o scenariusze referencyjne |

## Zasady kolejnych implementacji
1. Właściwości gameplay i art nie mogą być sprzężone. Używać własnych modeli/tekstur/renderów (lub osobno licencjonowanych). Nie dołączać oryginalnych pakietów lub kopii kodu, muzyki, dialogów i map.
2. CK-04: przynajmniej trzy pomiary z rzeczywistego CK przy rozdzielczości referencyjnej (rzut osi podłoża, piksele wysokości i odległości, obszar UI). Wyznaczyć parametry kamery i model skali. Bez tych danych zostawić pole konfigurowalne, nie nazwać kąta potwierdzonym.
3. CK-05/06: próbka jednego własnego sprite'a z ośmioma kierunkami, cieniami, pivotem stóp i timeline. Sprawdzić zasłanianie jednostek przez roślinność/budynki, sortowanie przecięć, kolor gracza, mgłę, zaznaczenie i brak zależności symulacji od FPS. Porównać z rendererem 3D; nie usuwać go przed testem równoważności.
4. CK-07–10: reprezentatywny wycinek terenu, Galowie i Rzymianie, jedna wioska, jedna twierdza, las, posterunek; porównywać przy tym samym rzucie i skali. Własne zasoby, nie reprodukcje pikselowe.
5. CK-11: UI Toolkit, paski informacji/rozkazów, widok mapy, lokalny stan zapasów, czytelne fonty i skalowanie 1024×768/1080p/1440p/4K; testy z Unity. Pilna naprawa zniekształceń może być wykonana niezależnie od pełnego art/UI.
6. CK-13: 8 graczy, lokalna gospodarka, populacja i logistyka, lojalność, bohaterowie, walka, AI, edytor/przygoda w osobnych podetapach. Każdy warunek z CK-02 musi mieć test scenariuszowy.
7. CK-14: 20k aktywnych jednostek (nie tylko renderowanych), 30k/50k stress; P95 tick <=25 ms przy 20 Hz i docelowo 60 FPS na udokumentowanym sprzęcie. Atlas/texture-array memory, overdraw, sortowanie i aktualizacje transformów mierzyć, nie zakładać przewagi 2D w każdej sytuacji.

## Bramki
- CK-01/02/03 dostarczają podstawę analizy; pełna wierność i rozstrzygnięcie konfliktów niezatwierdzone.
- Użytkownik wcześniej zgłosił zniekształcenie HUD oraz ostrzeżenie o nierównym dostępie do wody. Nie wprowadzono poprawki UI ani automatycznego Forward+ w tym pakiecie. Ostrzeżenie balansu jest niezależne od problemu tekstu.
- Weryfikacja .NET/Unity pozostaje otwarta. Nie zmieniać statusów testów na zaliczone bez lokalnego wykonania.
