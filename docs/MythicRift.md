# Mythic Rift / Dungeon Challenge — etap 1

Gałąź: feature/mythic-rift (od master). Etapy 1–2: fundament reguł, konfiguracja MirDB i panel administracyjny. Nie jest to jeszcze gotowa funkcja w grze.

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
- 1–30 poziomów, 6 przedziałów trudności. Domyślna tabela w MythicRiftTier; edytowalna tabela jest już zapisywana w profilu. Run nie odczytuje jej jeszcze.
- Oddzielne cele zwykłych potworów i bossów; boss nie wypełnia obu liczników.
- Limit i kara za śmierć są parametrami runu (propozycja: 20 minut i 15 sekund).
- Zaliczenie obu celów przed limitem: +3 poziomy klucza przy <=60% wykorzystanego czasu, +2 przy <=80%, inaczej +1. Maksymalny poziom 30. Po czasie brak awansu. Zasady zwrotu/obniżania klucza i nagród wymagają dopracowania przed wdrożeniem.
- Proponowane modyfikatory: Fortified, Enraged, Volcanic, Regenerating, Vampiric, Haste. Losowanie i ich efekty nie są jeszcze zaimplementowane.
- Proponowane przedmioty (nie dodawać jeszcze do bazy): Mythic Rift Key, Mythic Chest, Rift Token. Ostateczne powiązanie z ItemInfo po implementacji. Nie używać nazwy przedmiotu jako jedynej autoryzacji.
- Ranking i nagrody później: rozdzielić solo/group i wielkość grupy; snapshot uczestników na starcie; ograniczyć podwójne odbiory przy relogu i równoległych pakietach; po restarcie nie kontynuować runu bez jawnej obsługi trwałości. Zapis kluczy i nagród wymaga osobnego audytu MirDB.

## Kolejne etapy
1. Definicje i konfiguracja w DB oraz Server.exe: zapisane. Unikalny run, rejestr uczestników, walidacja klucza: zapisane.
2. Start instancji: przygotowano rezerwację, potwierdzenie obecności i pobranie klucza oraz sprzątanie przy unload. Natywne wejście/rollback i pakiet startu jeszcze niepodłączone.
3. Liczenie celów, kary za śmierć, skalowanie PvE, modyfikatory i testy izolacji.
4. Pakiety, HUD, panel Dungeon Finder, synchronizacja po relogu.
5. Nagrody, klucze, ranking, log audytowy i testy restartów/duplikacji.
6. Build klienta i serwera na Windows, integracja z pozostałymi gałęziami oraz testy gry na kopii DB.

## Testy etapu 1
```powershell
dotnet run --project Tests/MythicRiftChecks/MythicRiftChecks.csproj -c Release
```
Samodzielny projekt .NET 10 kompiluje wyłącznie plik reguł i testy. Nie wymaga DevExpress. Nie potwierdza jeszcze poprawnego działania w grze. Nie uruchamiać produkcyjnie przed zakończeniem integracji.

## Panel administracyjny (etap 2)

1. Zbuduj Server.exe z tej gałęzi na Windows, na kopii DB. Otwórz Map > Mythic Rift Manager przy zatrzymanym serwerze.
2. New profile: nadaj unikalną nazwę i wybierz istniejącą instancję Player lub Group. Mapy i region wejściowy konfigurujesz nadal w Instance Info.
3. Wybierz przyszły klucz i opcjonalną nagrodę z Item Info; ilość nagrody 0 wyłącza ją. Nie ustawiaj natywnego RequiredItem instancji, aby przyszły mechanizm nie pobierał opłaty dwukrotnie.
4. Ustaw minimalny poziom, maksymalny poziom Rift, liczbę zwykłych potworów i bossów, opcjonalny konkretny typ bossa, czas i karę za śmierć. Ustaw cele zgodnie z rzeczywistymi spawnami; edytor nie sprawdza jeszcze osiągalności celów.
5. Tabela trudności: sześć wierszy w zapisie HP%,damage%,affixes oddzielonych średnikiem. Podgląd pokazuje wszystkie przedziały; Restore default tiers przywraca domyślne wartości.
6. Apply and Save zapisuje profil w System.db. Nie zaznaczaj Enabled na produkcji: mechanika gry, klucze i wypłata nagród nie są jeszcze podpięte. Nie zmieniaj profili w trakcie pracy serwera. Reload odrzuca niezapisane zmiany.

Test ręczny: utwórz wyłączony profil, zapisz, zamknij i ponownie uruchom Server.exe; sprawdź zachowanie ustawień. Włącz profil testowy z poprawnymi referencjami i sprawdź odrzucanie duplikatów, błędnej tabeli, zerowych celów i instancji z krótszym natywnym czasem. Sprawdź blokadę zapisu podczas pracy serwera. Uwaga: odczyt bazy i działanie okna wymagają osobnego testu Windows; testy reguł nie kompilują panelu.

## Rezerwacja instancji i klucz (etap 3)

- LibraryCore/MythicRiftRegistry.cs: rezerwacje przypisane do pary InstanceInfo.Index + InstanceSequence oraz unikalnego Guid. Lista uczestników to niezmienny snapshot ID postaci, nie nazwy ani aktualna lista party. Jeden gracz może należeć tylko do jednego runu. Ponowne użycie slotu nie pozwala staremu callbackowi usunąć nowego runu.
- ServerLibrary/Envir/MythicRiftService.cs: serwer sprawdza istniejący profil, pusty slot, członków native party, lidera, poziomy, cooldown, mapę, safe zone (jeśli wymagane) oraz stan handlu. Po rezerwacji i udanym załadowaniu map wymagane jest potwierdzenie, że dokładnie wszyscy zapisani uczestnicy znajdują się w instancji. Dopiero wtedy pobierany jest jeden przedmiot z Inventory lidera i rusza Stopwatch. Klucz dobierany według referencji ItemInfo, nie po nazwie. Klucze z companion/storage, zablokowane, wygasłe, questowe i małżeńskie nie są pobierane. Nie używamy natywnego TakeItem, ponieważ pobiera również z companion inventory i nie sprawdza blokad.
- Zamykanie instancji oraz czyszczenie środowiska usuwa rezerwacje. Na tym etapie wywołania startowe nie są dostępne z klienta. Nie wolno podłączać samego TryActivate bez obsługi rollbacku i wykluczenia natywnych alternatywnych wejść do tej samej instancji.
- W przyszłym kodzie startu rezerwacja, load, teleport i aktywacja muszą być wykonywane w jednej operacji na wątku gry; przy błędzie cofnąć udane teleporty, wyczyścić slot i rezerwację, bez pobierania klucza. Przed aktywacją nie wolno dopuścić do naliczania nagród. Sprawdzić również natywne UserRecord i cooldown, wejścia przez NPC, portale i rejoin oraz opuszczenie drużyny. Nie traktować tego jako transakcji odpornej na awarię procesu lub bazy.
- Na razie adapter dopuszcza wyłącznie Rift level 1. Poziom klucza 2–30 wymaga trwałego zapisu progresu lub oddzielnych definicji przedmiotów. Nie używamy UserItem.Level do kluczy, ponieważ natywne łączenie stosów nie rozróżnia niezależnego poziomu klucza. Klient nie może wybrać dowolnego poziomu.
- Testy reguł obejmują rezerwacje, powtórne aktywacje, częściowy teleport, izolację uczestników, zwolnienie slotu, błędne klucze i reset rejestru. CI kompiluje również ServerLibrary. Nadal potrzebne testy realnych teleportów i pobierania z MirDB.
