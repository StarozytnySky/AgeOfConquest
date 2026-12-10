using System;
using System.Collections.Generic;

namespace Aoc.Prototype
{
    /// <summary>Source-keyed English/Polish catalog for the current frontend and prototype HUD.</summary>
    public static class LocalText
    {
        private static readonly Dictionary<string, string> Polish = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["SINGLE PLAYER  /  OFFLINE"] = "GRA JEDNOOSOBOWA  /  OFFLINE",
            ["Development edition  /  Windows x64"] = "Wersja deweloperska  /  Windows x64",
            ["Unable to continue"] = "Nie można kontynuować",
            ["Exit game"] = "Wyjdź z gry",
            ["Starting Age of Conquest..."] = "Uruchamianie Age of Conquest...",
            ["REAL-TIME STRATEGY  /  ROLE-PLAYING"] = "STRATEGIA CZASU RZECZYWISTEGO  /  RPG",
            ["Lead heroes. Command armies. Conquer settlements."] = "Prowadź bohaterów. Dowódź armiami. Zdobywaj osady.",
            ["Strategic game"] = "Gra strategiczna",
            ["Adventure mode — planned"] = "Tryb przygodowy — w planach",
            ["Load game — planned"] = "Wczytaj grę — w planach",
            ["Scenario editor — planned"] = "Edytor scenariuszy — w planach",
            ["Settings"] = "Ustawienia", ["Profiles"] = "Profile graczy", ["Controls"] = "Sterowanie", ["Credits"] = "Twórcy",
            ["THE BORDERLANDS"] = "POGRANICZE",
            ["Take control of neutral villages and the rival fortress in the current development scenario."] = "Przejmij neutralne wioski i twierdzę przeciwnika w obecnym scenariuszu testowym.",
            ["Original prototype artwork. Seeded terrain and strategic camera are available."] = "Oryginalna grafika prototypowa. Dostępny generator terenu z seedem i kamera strategiczna.",
            ["Select a battlefield"] = "Wybierz pole bitwy",
            ["Borderlands / Development scenario"] = "Pogranicze / Scenariusz testowy",
            ["Two factions · Configurable settlements · One local player against AI"] = "Dwie frakcje · Konfigurowalne osady · Jeden gracz przeciwko AI",
            ["Settlement density"] = "Gęstość osad", ["Classic five"] = "Klasyczne pięć", ["Sparse settlements"] = "Mała", ["Normal settlements"] = "Normalna", ["Dense settlements"] = "Duża",
            ["Settlement target (0 = automatic)"] = "Docelowa liczba osad (0 = automatycznie)",
            ["Enter 0 or a settlement target between 5 and 96."] = "Wpisz 0 lub docelową liczbę osad od 5 do 96.",
            ["Requested settlements: {0} (terrain capacity may reduce this)"] = "Docelowo osad: {0} (teren może ograniczyć liczbę)",
            ["Fog of war"] = "Mgła wojny", ["Explored"] = "Odkryte", ["Visible"] = "Widoczne", ["Last seen"] = "Ostatnio widziane",
            ["Settlements"] = "Osady", ["Road links"] = "Połączenia drogowe", ["City"] = "Miasto",
            ["Victory: capture the enemy fortress. Classic map families, civilizations and difficulty selection are planned."] = "Zwycięstwo: zdobądź twierdzę wroga. Klasyczne typy map, cywilizacje i poziomy trudności są w planach.",
            ["Map type"] = "Typ mapy", ["Continent"] = "Kontynent", ["Coastal"] = "Wybrzeże",
            ["Island"] = "Wyspa", ["Small Islands"] = "Małe wyspy", ["Large Islands"] = "Duże wyspy",
            ["Mountainous"] = "Górzysta", ["Mediterranean"] = "Śródziemnomorska",
            ["Victory: capture the enemy fortress. Water blocks land units; naval transport is planned."] = "Zwycięstwo: zdobądź twierdzę wroga. Woda blokuje jednostki lądowe; transport morski jest w planach.",
            ["Forest density"] = "Gęstość lasów", ["No vegetation"] = "Bez roślinności", ["Sparse"] = "Rzadka",
            ["Normal forest"] = "Normalna", ["Dense forest"] = "Gęsta",
            ["Map seed"] = "Seed mapy", ["World size"] = "Rozmiar świata",
            ["Small"] = "Mała", ["Medium"] = "Średnia", ["Large"] = "Duża", ["Huge"] = "Ogromna",
            ["Start battle"] = "Rozpocznij bitwę", ["Back"] = "Wróć",
            ["Current development battlefield"] = "Aktualne pole bitwy prototypu",
            ["LMB / drag — select units"] = "LPM / przeciąganie — zaznacz jednostki",
            ["Shift + LMB — add units"] = "Shift + LPM — dodaj jednostki",
            ["RMB — move or attack"] = "PPM — ruch lub atak",
            ["WASD / arrows — pan camera"] = "WASD / strzałki — przesuń kamerę",
            ["WASD — pan camera"] = "WASD — przesuń kamerę",
            ["Arrows — pan camera"] = "Strzałki — przesuń kamerę",
            ["Mouse wheel — smooth zoom at cursor"] = "Kółko myszy — płynne przybliżanie do kursora",
            ["Home — center on home fortress"] = "Home — wycentruj na własnej twierdzy",
            ["Space — toggle strategic view"] = "Spacja — przełącz widok strategiczny",
            ["F — focus selected units"] = "F — wycentruj na zaznaczonych jednostkach",
            ["Home: home fortress   F: focus selection   Space: strategic view"] = "Home: twierdza   F: zaznaczone jednostki   Spacja: widok strategiczny",
            ["Strategic view"] = "Widok strategiczny",
            ["T — toggle territory overlay"] = "T — przełącz nakładkę terytoriów",
            ["T: territories"] = "T: terytoria", ["Land control"] = "Kontrola lądu",
            ["Unclaimed"] = "Nieprzypisane", ["Contested"] = "Sporne",
            ["Units"] = "Jednostki",
            ["Tab — select all own units"] = "Tab — zaznacz wszystkie własne jednostki",
            ["1–4 — recruit infantry, spearmen, archers or cavalry"] = "1–4 — rekrutuj piechotę, włóczników, łuczników lub kawalerię",
            ["F5 — confirm restart"] = "F5 — potwierdź restart",
            ["F6 — toggle test obstacle"] = "F6 — przełącz przeszkodę testową",
            ["Esc — pause / resume"] = "Esc — pauza / wznowienie",
            ["Age of Conquest — independent development project"] = "Age of Conquest — niezależny projekt deweloperski",
            ["Inspired by classic settlement-focused strategy and role-playing games. All game code and prototype artwork in this project are original."] = "Inspiracją są klasyczne gry strategiczne i RPG skupione na osadach. Kod i grafika prototypu są oryginalne.",
            ["Player launcher: .NET / Avalonia UI"] = "Launcher gracza: .NET / Avalonia UI",
            ["Battle paused"] = "Bitwa wstrzymana", ["Simulation and gameplay commands are suspended."] = "Symulacja i polecenia rozgrywki są wstrzymane.",
            ["Resume battle"] = "Wznów bitwę", ["Restart battle"] = "Rozpocznij bitwę od nowa",
            ["Return to main menu"] = "Wróć do menu głównego", ["Cancel"] = "Anuluj", ["Confirm"] = "Potwierdź",
            ["Preparing the world"] = "Przygotowywanie świata", ["Preparing battlefield..."] = "Przygotowywanie pola bitwy...",
            ["Initializing battle..."] = "Inicjalizacja bitwy...", ["Preparing a new battlefield..."] = "Przygotowywanie nowego pola bitwy...",
            ["Exiting Age of Conquest..."] = "Zamykanie Age of Conquest...", ["Restarting battle..."] = "Ponowne uruchamianie bitwy...", ["Returning to main menu..."] = "Powrót do menu głównego...",
            ["Return to the main menu?"] = "Wrócić do menu głównego?", ["Restart this battle?"] = "Rozpocząć bitwę od nowa?", ["Exit Age of Conquest?"] = "Wyjść z Age of Conquest?",
            ["The current battle is not saved. All progress in it will be lost."] = "Bitwa nie została zapisana. Cały jej postęp zostanie utracony.", ["The application will close."] = "Aplikacja zostanie zamknięta.",
            ["The prototype scene is missing from the build. Prepare the game scenes and rebuild."] = "Brakuje sceny prototypu. Przygotuj sceny gry i przebuduj projekt.",
            ["A battlefield is already loaded. Close the direct prototype before starting from the menu."] = "Pole bitwy jest już załadowane. Zamknij prototyp przed startem z menu.",
            ["The battlefield did not initialize. Check the Unity Console or player log."] = "Nie udało się zainicjalizować bitwy. Sprawdź konsolę Unity lub log gry.",
            ["Unable to load the battlefield. "] = "Nie udało się załadować pola bitwy. ", ["Unable to unload the battlefield. "] = "Nie udało się zamknąć pola bitwy. ",
            ["Unable to unload an invalid battlefield. Exit and restart the game. "] = "Nie można zamknąć nieprawidłowej sceny. Uruchom grę ponownie. ",
            ["Graphics & display"] = "Grafika i ekran", ["Audio"] = "Dźwięk", ["Camera & input"] = "Kamera i sterowanie", ["Language"] = "Język",
            ["Changes are applied only after saving."] = "Zmiany zostaną zastosowane dopiero po zapisaniu.",
            ["Resolution"] = "Rozdzielczość", ["Display mode"] = "Tryb ekranu", ["Quality preset"] = "Profil jakości", ["Frame limit"] = "Limit FPS",
            ["Inherit / current"] = "Domyślne / bieżące", ["Windowed"] = "Okno", ["Borderless"] = "Bez ramek", ["Exclusive fullscreen"] = "Pełny ekran (wyłączny)",
            ["Unlimited"] = "Bez limitu", ["Vertical sync (overrides FPS cap on desktop)"] = "Synchronizacja pionowa (ma pierwszeństwo przed limitem FPS)",
            ["Master volume"] = "Głośność główna", ["Mute all audio"] = "Wycisz dźwięk", ["Music and effects channels will be added with game audio."] = "Osobne kanały muzyki i efektów pojawią się wraz z dźwiękiem gry.",
            ["Camera pan speed"] = "Prędkość przesuwania kamery", ["Mouse wheel speed"] = "Prędkość przybliżania", ["Camera keys"] = "Klawisze kamery",
            ["WASD + arrows"] = "WASD + strzałki", ["Arrows"] = "Strzałki", ["Edge scrolling"] = "Przewijanie przy krawędzi ekranu", ["Invert mouse wheel"] = "Odwróć kierunek kółka myszy",
            ["Interface language"] = "Język interfejsu", ["Save and apply"] = "Zapisz i zastosuj", ["Reset draft to defaults"] = "Przywróć domyślne (bez zapisu)",
            ["Display changes apply in the Windows player; explicit launcher overrides win at startup."] = "Zmiany ekranu działają w wersji Windows; ustawienia launchera mają pierwszeństwo podczas startu.",
            ["Only local preferences are stored. Match saves are not available yet."] = "Zapisywane są tylko preferencje lokalne. Zapisy rozgrywki nie są jeszcze dostępne.",
            ["Active profile"] = "Aktywny profil", ["Select profile"] = "Wybierz profil", ["Profile name"] = "Nazwa profilu", ["Create profile"] = "Utwórz profil", ["Rename active profile"] = "Zmień nazwę aktywnego profilu",
            ["Delete active profile"] = "Usuń aktywny profil", ["Confirm deletion of the active profile and its preferences"] = "Potwierdzam usunięcie aktywnego profilu i jego ustawień", ["Switch profile"] = "Przełącz profil",
            ["Unknown profile."] = "Nieznany profil.", ["Profile limit reached."] = "Osiągnięto limit profili.", ["The last profile cannot be deleted."] = "Nie można usunąć ostatniego profilu.", ["Enter a profile name of 1–32 characters."] = "Podaj nazwę profilu o długości 1–32 znaków.", ["A profile with that name already exists."] = "Profil o tej nazwie już istnieje.",
            ["Unsupported profile schema. Settings are read-only."] = "Nieobsługiwana wersja danych profili. Ustawienia są tylko do odczytu.", ["Profiles recovered from backup."] = "Odzyskano profile z kopii zapasowej.", ["Profile data could not be read. Settings are read-only."] = "Nie można odczytać danych profili. Ustawienia są tylko do odczytu.", ["Unable to save settings. "] = "Nie udało się zapisać ustawień. ",
            ["Season"] = "Pora roku", ["Spring"] = "Wiosna", ["Summer"] = "Lato", ["Autumn"] = "Jesień", ["Winter"] = "Zima",
            ["Weather"] = "Pogoda", ["Clear"] = "Bezchmurnie", ["Overcast"] = "Pochmurno", ["Rain"] = "Deszcz", ["Snow"] = "Śnieg",
            ["Seasonal weather"] = "Pogoda sezonowa", ["Day and night cycle"] = "Cykl dnia i nocy",
            ["Reduce environmental effects"] = "Ogranicz efekty środowiskowe", ["Bright environment lighting"] = "Jaśniejsze oświetlenie świata",
            ["Loading terrain"] = "Ładowanie terenu", ["Rendering diagnostics"] = "Diagnostyka renderowania",
            ["Gold"] = "Złoto", ["Food"] = "Żywność", ["Army"] = "Armia", ["Selected"] = "Wybrane", ["Time"] = "Czas",
            ["LMB / drag: select   Shift: add   RMB: move / attack   Tab: all   {0}: camera   Wheel: zoom"] = "LPM / przeciągnij: wybór   Shift: dodaj   PPM: ruch / atak   Tab: wszystkie   {0}: kamera   Kółko: zoom",
            ["1 Infantry (45/25)   2 Spear (50/25)   3 Archer (55/20)   4 Cavalry (95/45)   F5: restart"] = "1 Piechota (45/25)   2 Włócznik (50/25)   3 Łucznik (55/20)   4 Kawaleria (95/45)   F5: restart",
            ["1 Infantry (45/25)   2 Spear (50/25)   3 Archer (55/20)   4 Cavalry (95/45)   F5: restart   F6: obstacle"] = "1 Piechota (45/25)   2 Włócznik (50/25)   3 Łucznik (55/20)   4 Kawaleria (95/45)   F5: restart   F6: przeszkoda",
            ["   Esc: pause"] = "   Esc: pauza", ["Blue"] = "Niebiescy", ["Red"] = "Czerwoni", ["Neutral"] = "Neutralna", ["capture"] = "przejęcie", ["Fort"] = "Twierdza", ["Village"] = "Wioska", [" - F5 to restart"] = " - F5 aby zrestartować", ["PlayerVictory"] = "Zwycięstwo", ["PlayerDefeat"] = "Porażka", ["Draw"] = "Remis"
        };
        /// <summary>Translate exact strings, preserving technical details appended to known error prefixes.</summary>
        public static string Get(string text, bool polish)
        {
            if (!polish || string.IsNullOrEmpty(text)) return text;
            if (Polish.TryGetValue(text, out string translated)) return translated;
            // Prefix translation is limited to dynamic diagnostics, never the regular per-frame HUD.
            if (text.StartsWith("Unable to ", StringComparison.Ordinal))
                foreach (var item in Polish)
                    if (item.Key.EndsWith(". ", StringComparison.Ordinal) && text.StartsWith(item.Key, StringComparison.Ordinal))
                        return item.Value + text.Substring(item.Key.Length);
            return text;
        }
    }
}
