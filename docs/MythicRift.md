# Mythic Rift / Dungeon Challenge — etap 1

Gałąź: feature/mythic-rift (od master). Etapy 1–4: reguły, konfiguracja MirDB, panel, rezerwacja oraz eksperymentalne wejście przez Dungeon Finder. Nie jest to jeszcze gotowa funkcja produkcyjna.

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
2. Start instancji: podłączono eksperymentalne wejście/rollback przez istniejący JoinInstance, potwierdzenie obecności, pobranie klucza i sprzątanie przy unload.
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
- Zamykanie instancji oraz czyszczenie środowiska usuwa rezerwacje. Wywołania startowe są teraz dostępne przez Dungeon Finder wyłącznie po włączeniu obu flag testowych; natywne GetInstance, teleport, spawn i ruch przez portal sprawdzają autoryzację wejścia.
- W przyszłym kodzie startu rezerwacja, load, teleport i aktywacja muszą być wykonywane w jednej operacji na wątku gry; przy błędzie cofnąć udane teleporty, wyczyścić slot i rezerwację, bez pobierania klucza. Przed aktywacją nie wolno dopuścić do naliczania nagród. Sprawdzić również natywne UserRecord i cooldown, wejścia przez NPC, portale i rejoin oraz opuszczenie drużyny. Nie traktować tego jako transakcji odpornej na awarię procesu lub bazy.
- Na razie adapter dopuszcza wyłącznie Rift level 1. Poziom klucza 2–30 wymaga trwałego zapisu progresu lub oddzielnych definicji przedmiotów. Nie używamy UserItem.Level do kluczy, ponieważ natywne łączenie stosów nie rozróżnia niezależnego poziomu klucza. Klient nie może wybrać dowolnego poziomu.
- Testy reguł obejmują rezerwacje, powtórne aktywacje, częściowy teleport, izolację uczestników, zwolnienie slotu, błędne klucze i reset rejestru. CI kompiluje również ServerLibrary. Nadal potrzebne testy realnych teleportów i pobierania z MirDB.

## Eksperymentalne wejście i timer (etap 4)

Tylko na osobnym serwerze testowym i kopii baz:

```ini
[System]
TestServer=True

[MythicRift]
EnableMythicRiftTestEntry=True
```

Domyślnie obie flagi nie są włączone. Nie włączaj TestServer na produkcji: wpływa także na inne mechanizmy Zircona. Profil Enabled z poprawną instancją Player/Group, kluczem i regionem wejścia wybiera się w Mythic Rift Manager. W Instance Info ustaw ShowOnDungeonFinder, ShowTimer oraz prawidłowe regiony wyjściowe. Mapa musi posiadać plik .map i region wejścia z co najmniej jedną prawidłową komórką bez portalu. Użyj dedykowanej kopii instancji, bez RequiredItem i bez dodatkowych skryptów wejścia/zmiany mapy. Normalny Dungeon Finder zachowuje wcześniejszą ścieżkę, gdy bramka testowa jest wyłączona.

- Kliknięcie wejścia w istniejącym Dungeon Finderze uruchamia testowy Rift +1. Lider płaci jednym skonfigurowanym kluczem dopiero po wejściu wszystkich uczestników. Nie ma jeszcze specjalnego okna wyboru poziomu.
- Przy nieudanym starcie sprawdzamy faktyczną mapę każdego uczestnika, próbujemy przywrócić pozycje, usuwamy tymczasowe UserRecord bez cooldownu i sprzątamy slot. Jeśli nie uda się ewakuacja, slot pozostaje zarezerwowany do ponownej próby, zamiast usuwać mapę z graczem. Nie jest to transakcja odporna na awarię procesu lub bazy; uboczne zdarzenia teleportacji nie są wycofywane.
- Dostęp jest sprawdzany również przez GetInstance, Spawn, Teleport i ruch przez portal. Do aktywnego runu nie ma rejoin z zewnątrz; po relogu native StartGame przenosi postać na mapę powrotu. Członkowie nie mogą zmieniać rosteru runu.
- Zegar jest monotoniczny; śmierć uprawnionego uczestnika odejmuje skonfigurowaną karę i aktualizuje timer drużyny. Po wyczerpaniu czasu run jest zamykany przez pętlę środowiska; zwykłe instancje zachowują natywną obsługę czasu.
- Etap 5 podłącza skalowanie i zliczanie celów; affixes, nagrody i trwały poziom klucza nadal nie są podłączone. Nie używać na produkcji.

Testy ręczne na kopii DB: wejście solo, pełna drużyna, brak klucza, zablokowany klucz, gracz łowiący ryby, brak prawidłowej komórki wejściowej, uczestnik nie spełniający limitu mapy, niezależne sloty, próba wejścia z portalu, kara śmierci, wyczerpanie czasu, relog i nieudana ewakuacja. Potwierdź, że odrzucony start nie odejmuje klucza i że zwykłe instancje działają tak jak wcześniej. CI nie zastępuje testu w grze.

## Skalowanie i cele (etap 5)

- Po załadowaniu dedykowanej instancji, przed teleportacją i pobraniem klucza, serwer tworzy jednorazową populację z pasujących RespawnInfo: zgodny RespawnIndex, bez EventSpawn i spawnów o stałej godzinie (Delay >= 1000000). Używa Count z definicji, bez losowych eventów sezonowych, globalnych ogłoszeń i natywnego mnożnika Dungeon.SpawnMultiplier. Limit populacji to 11000; zbyt duża lub niewystarczająca populacja odrzuca start. Wymagane są prawidłowe komórki regionów bez portali.
- Każdy potwór ma Guid runu i odrębny Guid spawnu. Po aktywacji nie rejestrujemy nowych spawnów; native DoSpawn jest zablokowany dla slotu. Boss innego typu nie liczy się do celu, gdy profil wymaga konkretnego bossa. Weryfikacja liczebności nie gwarantuje osiągalności potworów na mapie ani możliwości zabicia konkretnego typu.
- RefreshStats skaluje HP i Min/Max DC, MC, SC po natywnych bonusach; nie zmienia MonsterInfo. Ochrona przed przekroczeniem int.MaxValue. Brak bonusów do petów, graczy i zwykłych potworów na innych mapach. Znakowane potwory nie mogą teleportować się poza run.
- Zliczanie odbywa się na śmierci, tylko za zarejestrowany token, z uprawnionym żywym EXPOwner na tej samej mapie w zasięgu widoku. Kill przez peta może być zaliczony przez natywny EXPOwner, ale śmierć peta lub miniona nie jest celem. Ukończenie obu celów przed końcem czasu zamyka Rift przez pętlę środowiska; komunikat pokazuje wyliczony następny poziom klucza, bez trwałego zapisu i bez wypłaty przedmiotów. Osiągnięcie celu nie oznacza jeszcze wyczyszczenia wszystkich potworów.
- Dla znakowanych potworów wyłączono natywne YieldReward (EXP/drop), aby testy nie generowały nagród. Inne skrypty/milestones pozostają natywne; używaj dedykowanych, prostych map testowych bez eventów, summonów bossów i oswajania. Natywne ścieżki oswajania, szczególne klasy potworów i skrypty nadal wymagają osobnego audytu. Po ewakuacji obiekty slotu są usuwane przed zwolnieniem rezerwacji.
- Testuj mapę z np. 10 normalnymi i 1 bossem, ustaw 10/1, profil +1 (HP +25%, DC/MC/SC +10%). Sprawdź wartości po wielokrotnym RefreshStats, brak odradzania, brak XP/drop, niezaliczanie nieuprawnionych zabójstw, ukończenie i timeout. Ustaw następnie cel 11 zwykłych potworów: start powinien zostać odrzucony bez pobierania klucza. Sprawdź sprzątanie map i porównaj z normalnym dungeonem. Nie włączaj na produkcji.

## Trwała progresja i affixy (etap 6)

- `UserMythicRiftProgress` przechowuje per postać i profil: odblokowany poziom, najwyższy ukończony poziom i identyfikator ostatniego zaliczonego runu. Nowa postać zaczyna +1, lider wyznacza poziom grupy, ograniczony aktualnym maksimum profilu. Klucz nadal jest zwykłym przedmiotem zużywalnym; jego stos nie ma własnego poziomu. Po ukończeniu +1/+2/+3 wynik zostaje zapisany w rekordzie każdego pierwotnego uczestnika wciąż obecnego w instancji (także martwego). Nie obniżamy wcześniejszych odblokowań. Zwykły zapis MirDB utrwala rekord; nie jest to transakcja odporna na awarię procesu. Nie ma jeszcze wyboru niższego poziomu ani możliwości handlu kluczem konkretnego poziomu.
- Affixy są deterministyczne, kumulatywne i jednakowe dla całego runu. Liczba wynika z TierTable (0–6), a kolejność jest stała: Fortified (+20% HP po skalowaniu), Enraged (+25% rzutu DC/MC/SC przy HP <=30%), Haste (−20% opóźnienia ataku i ruchu, bez skracania poniżej 200 ms lub włączania wyłączonego ruchu), Regenerating (5% maks. HP w natywnym ticku regeneracji zamiast 2%, respektuje Hemorrhage), Vampiric (dodatkowe 10% lifesteal w bazowej ścieżce ataku na gracza), Volcanic (co 12 s na run, jeden uczestnik w pobliżu znakowanego potwora, ostrzeżenie w czacie, po 2 s atak ognia na wskazanego gracza, jeśli nadal jest na tym samym polu; bazowa moc 12% jego maks. HP, normalna redukcja obrażeń, źródło musi być żywe i w zasięgu). Bez rotacji tygodniowej i bez graficznej telemetrii na razie.
- Weryfikuj specjalne klasy potworów nadpisujące RefreshStats, ProcessRegen i Attack; nie wszystkie specjalne umiejętności korzystają z bazowych rzutów DC/MC/SC. Testowy tryb wejścia nadal wymagany. Nagrody, ranking, migracja/test realnej bazy i pełne testy klienta w grze pozostają do wykonania.
- Test: ukończ +1, zrestartuj po zapisie bazy, sprawdź automatyczny start +4 przy odblokowaniu +4. Zmień maksimum profilu, sprawdź cap bez utraty rekordu, zalicz grupę z uczestnikiem o wyższym poziomie i potwierdź brak downgrade. Testuj każdą mechanikę affix osobno (tymczasowo przez TierTable i profil testowy), szczególnie HP <=30%, regenerację przy Hemorrhage, unik Volcanic przez zmianę pola oraz sprzątanie przy timeout.

## Nagrody za ukończenie (etap 7)

W Item Info utwórz zwykłe, odrębne przedmioty (nazwy przykładowe, referencje wybierane w managerze): `Mythic Rift Key`, `Mythic Chest` (StackSize 1 lub więcej), `Rift Token` (np. StackSize 1000). Nie używaj natywnych walut ani Experience jako nagród w tym etapie. Skrzynia jest skonfigurowanym przedmiotem, nie nową implementacją otwierania: jej zawartość należy skonfigurować oddzielnie za pomocą istniejącego mechanizmu przedmiotów/lootbox. Token nie ma jeszcze sklepu ani wymiany.

W Mythic Rift Manager: Reward item = Mythic Chest; Base reward quantity = 1; Extra reward per 5-level band = 1; Rift token item = Rift Token; Tokens per Rift level = 2. Przykład: +1 daje 1 skrzynię i 2 tokeny, +6 daje 2 skrzynie i 12 tokenów, +30 daje 6 skrzyń i 60 tokenów. Domyślne nowe bonusy/tokeny = 0, więc dotychczasowe profile nie dostają dodatkowych nagród bez konfiguracji. Klucz, skrzynia i token muszą być różnymi definicjami; maksymalna nagroda musi mieścić się w 50 załącznikach.

Dodatkowo, wyłącznie na kopii testowej, ustaw w sekcji [MythicRift] `EnableMythicRiftTestRewards=True`. Nadal wymagane TestServer=True oraz EnableMythicRiftTestEntry=True. Nagrody są przypisane do konta (poczta Zircona jest wspólna dla konta); tylko pierwotni uczestnicy obecni w instancji przy ukończeniu, jeden komplet per konto per run. Timeout nie daje nagrody. Rekord UserMythicRiftReward przechowuje identyfikator runu, ilości, definicje itemów, Delivered i NeedsReview. Pełna poczta oznacza oczekiwanie; próby ponawiane co minutę, po zwolnieniu miejsca. Poczta dzieli nagrodę na stosy i maksymalnie 5 załączników na wiadomość. Rekord Delivered zapobiega ponownemu przyznaniu także po odebraniu/usunięciu poczty. Nieoczekiwany wyjątek oznacza NeedsReview i próbę cofnięcia utworzonych przedmiotów/wiadomości, bez automatycznego replay. Administracyjna obsługa NeedsReview pozostaje do zrobienia.

MirDB zapisuje rekordy przez normalny cykl zapisu bazy. Nie jest to transakcja odporna na wszystkie awarie procesu/dysku; testy restartu, migracji i ręcznej weryfikacji rekordów są obowiązkowe przed wdrożeniem produkcyjnym. Nie testowano jeszcze realnego odbioru poczty w kliencie. Testy: pełny ekwipunek, pełna poczta, odbiór po zwolnieniu miejsca, ponowne ukończenie i osobny run, śmierć/wyjście, timeout, relog i restart po zapisie, różne rozmiary stosów. Ranking tygodniowy, skrzynie z lootem i sklep tokenów pozostają do wykonania.

## Ranking tygodniowy i nagrody (etap 8)

- Tydzień zaczyna się w poniedziałek o 00:00 UTC, a wynik należy do tygodnia, w którym ukończono run. Czas wyniku to zużyty czas limitu, czyli rzeczywisty czas plus kary za śmierć. Sortowanie: poziom malejąco, czas rosnąco, liczba śmierci rosnąco, wcześniejsze ukończenie, indeks rekordu. Każde konto ma maksymalnie jeden najlepszy wynik na profil, tydzień i tryb. Solo/Party zależy od liczby uczestników przy starcie; w Party klasyfikujemy konta uczestników, nie stałe drużyny, więc członkowie tej samej drużyny mogą zająć kilka miejsc. Konta nieobecne przy ukończeniu nie otrzymują wyniku.
- Komenda czatu: `@riftrank <profile index> solo|party current|previous`, np. `@riftrank 1 solo current`. Index to indeks MythicRiftInfo, nie InstanceInfo. Wyświetla TOP 10 i własne miejsce, jeśli poza TOP 10. Limit wywołań 5 sekund. Nie jest to jeszcze okno klienta.
- Manager: Weekly #1 tokens, Weekly #2 tokens, Weekly #3 tokens (domyślnie 0). Przykładowo 100/50/25. Nagrody są per profil i tryb. Wymagany TokenItem; limity rozmiaru stosów jak przy nagrodach za ukończenie. Aby testować wypłaty, ustaw `EnableMythicRiftWeeklyRewards=True` w sekcji MythicRift, oprócz dwóch dotychczasowych flag testowych i TestServer=True. Rankingi zbierają się w trybie testowego wejścia, nawet przy wyłączonych wypłatach.
- Po zmianie tygodnia, w minutowym ticku, serwer zamraża pozycje i ilości tokenów w zamkniętym tygodniu. Konfiguracja nagród obowiązująca przy pierwszym rozliczeniu jest zapamiętana. Jeśli wypłaty wyłączone w chwili pierwszego rozliczenia, tydzień zostaje zamknięty bez nagród; późniejsze włączenie nie przyznaje ich wstecz. Identyfikator wypłaty weekly:YYYYMMDD:profile:mode jest unikalny w obrębie konta. Poczta i kolejka pozostają takie jak w etapie 7. Awaria pomiędzy zapisami różnych rekordów MirDB nadal nie jest transakcją atomową; mieszany stan zamrożenia wymaga ręcznego audytu. Nie zmieniaj definicji profilu w trakcie konkursu.
- Testuj w kopii baz: poniedziałek UTC, przejście przez koniec roku, lepszy i gorszy wynik tego samego konta, różne profile i tryby, dwóch uczestników party, równe czasy, zamrożenie i ponowne rozliczenie po zapisie/restartcie, pełna poczta, wyłączone wypłaty. Testy automatyczne obejmują reguły, nie realny zegar i bazę serwera. Nie testowano jeszcze rozliczenia tygodnia w działającej grze.

## Interfejs klienta (etap 9)

- W kliencie otwórz istniejący Dungeon Finder i kliknij nowy przycisk Mythic Rift. Natywne okno DXWindow pokazuje profile włączone i poprawnie skonfigurowane (ShowOnDungeonFinder), wybór poziomu od +1 do aktualnego odblokowania, bazowe bonusy HP/DC/MC/SC, affixy, cele i limit, klucz, przewidywane nagrody, tryb Solo/Party oraz ranking. Przycisk Refresh aktualizuje stan. Przyciski Solo/Party i Current/Previous week pobierają aktualny ranking z serwera (maks. TOP 10 + własna pozycja). Po starcie okno otwiera się automatycznie uczestnikom i pokazuje aktywny timer, liczniki, paski postępu, śmierci, affixy oraz wynik ukończenia; widoczne okno odpytuje serwer co 2 s. Serwer przesyła stan przy wejściu, zabójstwie i śmierci. Nadal można używać dotychczasowego Dungeon Finder i komendy @riftrank.
- Nowe pakiety: C.MythicRiftRequest, S.MythicRiftView, S.MythicRiftState. Serwer weryfikuje profil, poziom, odblokowanie, klucz, uczestników, cele i rzeczywisty stan instancji. Native JoinInstance z poziomem 0 zachowuje dotychczasowy wybór najwyższego odblokowanego poziomu. Własne okno wymaga jawnego poziomu >=1; żądanie powyżej odblokowania nie startuje runu. Podgląd nie gwarantuje wolnego slotu ani spełnienia wszystkich warunków drużyny. Pakiety nie są przekazywane obserwatorom. Limity żądań: 500 ms podgląd/status/ranking, 3 s start. 
- WAŻNE: Packet.cs ustala identyfikatory według nazw i namespace pakietów, więc dodanie pakietów zmienia kolejność identyfikatorów. Zbuduj i wdrażaj równocześnie klienta, LibraryCore i serwer z TEJ SAMEJ wersji gałęzi. Nie mieszaj starego klienta z nowym serwerem. TestServer=True i EnableMythicRiftTestEntry=True nadal wymagane. Wypłaty mają oddzielne flagi. Nie używaj na produkcji bez testów na kopii bazy.
- Okno jest napisane w istniejących kontrolkach DX, bez nowych zasobów graficznych. GitHub Actions obejmuje teraz także kompilację Client/Client.csproj na windows-latest. Sam build nie potwierdza renderowania i ergonomii; sprawdź różne rozdzielczości, przewijanie/tekst długich nazw, otwarcie/zamknięcie, ponowne wejście, grupę, brak klucza, niemożliwy poziom, timeout i wynik zakończenia. Nie wykonano jeszcze ręcznego testu w uruchomionej grze.

## Rift Token Shop (etap 10)

- W Server.exe otwórz Mythic Rift Manager, wybierz zapisany profil z przypisanym TokenItem (np. Rift Token), zatrzymaj środowisko gry i kliknij Rift Token Shop. Dodaj ofertę: przedmiot, Bundle quantity, Price (tokens), Minimum Rift unlock, Enabled. Zapisz. Maksymalnie 100 ofert na profil, cena 1–1 000 000, ilość 1–10 000 (dodatkowo maksymalnie 50 załączników), odblokowanie +1 do maksimum profilu. Przykładowo Mythic Rift Key x1 za 20 tokenów od +1, Mythic Chest x1 za 50 od +5, wybrany materiał x5 za 100 od +10. Przykłady nie są tworzone automatycznie w bazie. Nie używaj natywnych walut, Experience ani przedmiotu będącego samym tokenem jako towaru. Ofertę można wyłączyć bez kasowania historii.
- Na kopii testowej w sekcji MythicRift dodaj EnableMythicRiftTestShop=True. Wymaga również TestServer=True, EnableMythicRiftTestEntry=True i EnableMythicRiftTestRewards=True. W kliencie Dungeon Finder > Mythic Rift > Token Shop; wyświetla saldo kwalifikujących się tokenów w głównym ekwipunku, wymagany unlock, cenę i ilość. Kupuje się jedną skonfigurowaną paczkę na potwierdzenie. Zakup możliwy tylko żywą postacią w safe zone poza instancją, handlem i łowieniem. Tokeny z poczty, banku i companion inventory nie są pobierane; tokeny zablokowane, questowe, małżeńskie, wygasłe i niebędące własnością postaci są pomijane. Tokeny mogą być pobrane z kilku stosów. Handel tokenami zależy od konfiguracji itemu w bazie.
- Przed pobraniem serwer sprawdza aktualny indeks oferty/profilu, cenę, ilość, indeks przedmiotu i tokena, odblokowanie, saldo oraz wolne miejsce w poczcie. Pełna poczta lub brak tokenów blokuje zakup bez pobrania. Po pomyślnym pobraniu przedmioty trafiają do natywnej kolejki nagród i poczty konta, a nie bezpośrednio na ziemię ani do ekwipunku. Pełny ekwipunek nie blokuje zakupu. Odbiór poczty według natywnych reguł. Żądanie ma unikalny GUID; ponowienie tego samego identyfikatora odczytuje paragon, nie pobiera ponownie. UI blokuje zakupy podczas oczekiwania i pozwala ponowić to samo żądanie po 5 s. Zapis paragonu zachowuje indeks oferty, cenę, token, przedmiot i ilość. Wyjątki podczas mutacji oznaczają NeedsReview: administrator musi sprawdzić log i stan konta; nie ma automatycznego zwrotu przy częściowej awarii. MirDB nie zapewnia transakcji odpornej na wszystkie awarie procesu między różnymi rekordami. Nie należy traktować paragonu jako gwarancji crash-atomicity. Płatne oczekujące dostawy korzystają z flagi testowych nagród również po wyłączeniu samego sklepu.
- Testuj zakup dokładną ilością, wieloma stosami, zablokowanymi tokenami, niewystarczającym saldem, pełną pocztą, nieaktualną ceną, sfałszowanym pakietem i powtórzonym GUID, poza safe zone, z aktywnym handlem, przy wymaganym wyższym poziomie oraz po zapisie i restarcie. Pakiety zmieniły się ponownie: wymagany zgodny klient i serwer. Sklep nie ma na tym etapie limitów zakupów na tydzień ani losowych ofert. Ręczne testy gry i pełnego Server.exe pozostają obowiązkowe.
