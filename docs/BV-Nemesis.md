# Tropienie Nemezis na BV

W konfiguracji serwera sekcja `[Nemesis]` wiąże polowanie z Twoją bazą. Ustaw `NemesisMapIndex` na indeks zwykłej mapy BV oraz `NemesisBossIndex` na indeks aktywnego potwora bojowego z zaznaczonym `IsBoss`. Do pierwszej próby wybierz zwykłego bossa bez dodatkowych faz i przywołań. Nazwa wyświetlana w grze pochodzi z MonsterInfo.

Wpisz trzy różne, dostępne pieszo pola poza safe zone. Obóz używa `NemesisCampX` i `NemesisCampY`, a legowiska `NemesisLair1X`, `NemesisLair1Y`, `NemesisLair2X`, `NemesisLair2Y`. Brak konfiguracji domyślnie wyłącza wydarzenie. Zrestartuj serwer po zapisaniu ustawień. Ślad, przynęta i fragment są zapisywane w bestiariuszu postaci. Nie wymagają wpisów ItemInfo.

## Próba w grze

1. Uruchom klienta i serwer z tej samej gałęzi. Na BV zabijaj naturalnie odradzające się potwory dające EXP. Każde kwalifikujące się zaliczenie daje 10% szansy na pierwszy ślad.
2. Otwórz Monster Codex → Nemesis. Przy obozie wybierz Inspect camp. Wyloguj się i wróć. Wskazane legowisko powinno pozostać to samo.
3. Zbierz party przy wskazanym legowisku. Use bait działa w odległości do dwóch pól. Kliknięcie przy drugim legowisku ani próba podczas trwającej walki nie powinny zużyć przynęty.
4. Pokonaj bossa w ciągu 15 minut. Sprawdź osobno zabicie petem Taoisty, leczenie przez członka party i gracza poza zasięgiem. Żywi uczestnicy obecni przy przywołaniu i w zasięgu w chwili śmierci bossa dostają fragment. Sama obecność w takiej drużynie wystarcza do nagrody.
5. Trzeci fragment odblokowuje tytuł BV Nemesis Hunter w Overview. Czwarta wygrana powinna pozostawić licznik 3/3. Przywołanie zużywa przynętę. Upływ czasu lub restart kończy rozpoczętą walkę.
