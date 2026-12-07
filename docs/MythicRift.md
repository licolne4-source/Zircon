# Mythic Rift / Dungeon Challenge — etap 1

Gałąź: feature/mythic-rift (od master). To fundament reguł i testy, nie gotowa funkcja w grze.

## Cel
Opcjonalne wyzwania PvE na istniejących instancjach Zircona, solo i w grupie. Zwykłe instancje pozostają bez zmian. Domyślne poziomy 1–30. Wyższe poziomy zwiększają trudność, nie dają pasywnych bonusów PvP.

## Zweryfikowane punkty integracji
- PlayerObject.JoinInstance / GetInstance: istniejąca weryfikacja poziomu, grupy, regionu wejścia i rejoin. Wyzwanie wymaga oddzielnej ścieżki startu, walidacji właściciela klucza i jednorazowego pobrania przedmiotu po udanej rezerwacji i teleportacji.
- SEnvir.LoadInstance / UnloadInstance: instancje są identyfikowane przez InstanceInfo + byte InstanceSequence. Sekwencja może zostać ponownie wykorzystana; każde wyzwanie musi mieć własny identyfikator runu i czyszczenie stanu przed ponownym użyciem slotu.
- MonsterObject.Die / YieldReward: zliczać tylko kwalifikowane potwory i bossów z właściwego runu, nigdy pety ani potwory spoza instancji. Token życia spawnu generowany na serwerze; nie używać identyfikatora obiektu ponownie po respawnie. Cel przypisany do unikalnej puli spawnu, nie farmienia respawnów. Zaliczać wyłącznie udział uprawnionego członka drużyny.
- PlayerObject.Die: naliczyć karę jeden raz za rzeczywistą śmierć uprawnionego uczestnika.
- InstanceInfo.TimeLimitInMinutes / ShowTimer: istniejący timer i zasady unload muszą pozostać spójne z nowym zegarem; zwykła instancja nie może zamknąć aktywnego runu przed jego limitem. Czas przebiegu z monotonicznego zegara serwera (Stopwatch), nie z pakietu klienta.
- MonsterObject: istnieje skalowanie MapHealthRate/MapDamageRate. Nowe skalowanie stosować do właściwych potworów instancji raz, nie do petów. Zweryfikować łączenie z aktualnymi statystykami i przepełnienie liczb.

## Zasady prototypu
- 1–30 poziomów, 6 przedziałów trudności. Domyślna tabela w MythicRiftTier; przeniesienie do ustawień Server.exe dopiero w następnym etapie.
- Oddzielne cele zwykłych potworów i bossów; boss nie wypełnia obu liczników.
- Limit i kara za śmierć są parametrami runu (propozycja: 20 minut i 15 sekund).
- Zaliczenie obu celów przed limitem: +3 poziomy klucza przy <=60% wykorzystanego czasu, +2 przy <=80%, inaczej +1. Maksymalny poziom 30. Po czasie brak awansu. Zasady zwrotu/obniżania klucza i nagród wymagają dopracowania przed wdrożeniem.
- Proponowane modyfikatory: Fortified, Enraged, Volcanic, Regenerating, Vampiric, Haste. Losowanie i ich efekty nie są jeszcze zaimplementowane.
- Proponowane przedmioty (nie dodawać jeszcze do bazy): Mythic Rift Key, Mythic Chest, Rift Token. Ostateczne powiązanie z ItemInfo po implementacji. Nie używać nazwy przedmiotu jako jedynej autoryzacji.
- Ranking i nagrody później: rozdzielić solo/group i wielkość grupy; snapshot uczestników na starcie; ograniczyć podwójne odbiory przy relogu i równoległych pakietach; po restarcie nie kontynuować runu bez jawnej obsługi trwałości. Zapis kluczy i nagród wymaga osobnego audytu MirDB.

## Kolejne etapy
1. Definicje i konfiguracja w DB oraz Server.exe (domyślnie wyłączone); unikalny run i rejestr uczestników.
2. Start instancji, walidacja wejścia i klucza, integracja monotonicznego zegara oraz sprzątanie przy unload.
3. Liczenie celów, kary za śmierć, skalowanie PvE, modyfikatory i testy izolacji.
4. Pakiety, HUD, panel Dungeon Finder, synchronizacja po relogu.
5. Nagrody, klucze, ranking, log audytowy i testy restartów/duplikacji.
6. Build klienta i serwera na Windows, integracja z pozostałymi gałęziami oraz testy gry na kopii DB.

## Testy etapu 1
```powershell
dotnet run --project Tests/MythicRiftChecks/MythicRiftChecks.csproj -c Release
```
Samodzielny projekt .NET 10 kompiluje wyłącznie plik reguł i testy. Nie wymaga DevExpress. Nie potwierdza jeszcze poprawnego działania w grze. Nie uruchamiać produkcyjnie przed zakończeniem integracji.
