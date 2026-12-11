# Fortune Fountain V3 – installation and tests (PL)

## Status
Autorska minigra przygotowana dla Zircona: nowe okno, rzut na czas, konto Fortune Points, konfigurowalne nagrody i sklep, ranking tygodniowy. Kod wymaga kompilacji i testu na kopii bazy przed wdrożeniem produkcyjnym.

## Instalacja
1. Wykonaj kopię zapasową bazy systemowej i użytkowników.
2. Skompiluj całe rozwiązanie dla Windows (Server, Client i wspólne LibraryCore). Projekt docelowo korzysta z .NET 10 i zależności DevExpress. **Nie mieszaj starego klienta z nowym serwerem** – nowe typy pakietów zmieniają indeksy protokołu.
3. Uruchom Server.exe z zatrzymanym serwerem gry. W sekcji map wybierz **Fortune Fountain**.
4. Dodaj rekord Fountains. Zaznacz Enabled, wybierz istniejącą mapę, wprowadź X/Y (koordynaty pola na mapie) i Radius (domyślnie 3). Pole musi znajdować się w safe zone. Nie trzeba importować dodatkowych grafik.
5. Ustaw DailyFreeAttempts = 3, DailyExtraAttempts = 7, MinimumLevel = 1, SweepMilliseconds = 2400, TolerancePercent = 100. Dla punktów ustaw 1/3/5/10.
6. Opcjonalnie dodaj przedmiot do ItemInfo o nazwie **Fortune Coin** (stosowalny przedmiot o wybranym typie, np. materiał). Następnie wybierz go w CoinItem. W DropInfo dodaj go do wybranych bossów/monstrów według istniejącego mechanizmu dropu. Nazwa sama w sobie nie uruchamia systemu: należy powiązać rekord.
7. Opcjonalnie dodaj ItemInfo **Fortune Reward Chest** i wybierz go w PerfectBonusItem. Ustaw PerfectBonusCount = 1, PerfectBonusChance = 5 (procent). Jeśli nie chcesz bonusu, zostaw go pustego. Zawartość skrzyni należy skonfigurować osobno w istniejących mechanizmach przedmiotów.
8. W zakładce Fortune Shop dodaj aktywne rekordy: Fountain (opcjonalnie puste = wszystkie fontanny), Item, Count, PointsCost. Wymaga istniejącego przedmiotu i liczby nie większej niż StackSize.
9. Kliknij Validate & Save Database. Uruchom serwer i zaktualizowanego klienta.
10. Podejdź do wybranych koordynatów i wpisz w czacie **@fortune**. Opcjonalnie skonfiguruj istniejący NPC w polu FountainNPC. Wtedy kliknięcie NPC z maksymalnie 3 pól, w strefie fontanny, otworzy okno; jego zwykły dialog zostanie zastąpiony tylko dla aktywnej fontanny. Ustaw NPC na tej samej mapie i w bezpiecznej strefie. Grafika NPC nadal pochodzi z Twojej mapy; nie jest automatycznie tworzony.

## Nowości V3 – Fortune Journey oraz sezony

### Fortune Level (1–50)
- XP jest wspólne dla konta, a FP i wcześniejsze statystyki pozostają bez zmian. Nowa kolumna FountainXP jest inicjalizowana przy pierwszym użyciu: dla istniejących kont startowy XP wynosi 2 × liczba historycznych ukończonych rzutów + 10 × liczba historycznych Perfect, do limitu 12 250 XP. To przybliżony import, ponieważ V2 nie przechowywało wszystkich historycznych ocen.
- Domyślne XP: Miss 0, Normal 2, Good 5, Great 8, Perfect 12. Edytor Fountains pozwala ustawić NormalXP, GoodXP, GreatXP, PerfectXP indywidualnie (0–1000).
- Całkowity próg XP dla poziomu L to 5 × (L−1) × L: L2 = 10, L5 = 100, L10 = 450, L15 = 1050, L20 = 1900, L25 = 3000, L30 = 4350, L40 = 7800, L50 = 12250. XP jest ograniczone na poziomie 50.
- RequiredFortuneLevel w Fountains i Fortune Shop (1–50) odblokowuje wyzwania/oferty; niezależnie działa dotychczasowe MinimumLevel postaci. Zakup z pominięciem poziomu jest odrzucany przez serwer.
- W kliencie znajdziesz pasek doświadczenia, komunikat o awansie i zakładkę Journey: lista aktywnych fontann, wymagania i koordynaty. Zablokowany NPC informuje o wymaganym poziomie.
- Przycisk Create Default Titles tworzy również Fortune Apprentice (Lv10), Fortune Master (Lv25), Fortune Legend (Lv50) i Season Collector (5 odebranych nagród sezonowych). Tytuły poziomów są aktualizowane po ukończeniu rzutu daną postacią.
- Nie mieszaj wersji pakietów; wszystkie trzy projekty (LibraryCore, Client, Server) wymagają ponownej kompilacji.

### Przykładowe fontanny do skonfigurowania
| Nazwa | Fortune Level | CoinItem | SweepMilliseconds | TolerancePercent | XP Normal/Good/Great/Perfect |
|---|---:|---|---:|---:|---|
| Town Fountain | 1 | Fortune Coin | 2400 | 100 | 2/5/8/12 |
| Mystic Fountain | 5 | Mystic Fortune Coin | 2200 | 90 | 3/7/11/16 |
| Dragon Fountain | 15 | Dragon Fortune Coin | 2000 | 80 | 4/9/14/20 |
| Celestial Fountain | 30 | Celestial Fortune Coin | 1800 | 65 | 5/12/18/26 |
| Ancient Fountain | 40 | Ancient Fortune Coin | 1600 | 50 | 6/14/21/30 |

Nazwy to propozycje, nie automatycznie tworzone obiekty gry. Dodaj przedmioty o dokładnie wybranych nazwach w ItemInfo, wybierz każdy w CoinItem właściwej fontanny, skonfiguruj DropInfo i przypisz mapę/NPC/safe zone. Jeśli nie dodasz dodatkowych fontann, istniejąca działa na poziomie 1. Dla uczciwego rankingu ustaw porównywalną punktację podstawową i wspólne limity prób na wszystkich fontannach.

### Fortune Seasons
W Server.exe > Fortune Fountain są nowe zakładki Seasons (UTC) i Season Rewards.
1. Opcjonalnie kliknij **Create Example Season**. Powstaje wyłączony sezon 30-dniowy z 7-dniowym okresem na odbiór nagród i sześcioma progami (100/300/600/1000/1800/3000 score). Nie nadpisuje istniejących danych.
2. Ustaw Name, StartUtc, EndUtc i ClaimUntilUtc (daty i godziny UTC, zakończenie wyłączne), ScorePercent (100 = 1 punkt sezonu za 1 XP). Wszystkie włączone sezony muszą być rozłączne także podczas okresu odbioru. Możesz ustawić EndUtc = ClaimUntilUtc, jeśli nie chcesz okresu odbioru.
3. W Season Rewards ustaw rekordy: Season, Name, RequiredScore, RequiredFortuneLevel, FortunePoints i/lub Item oraz ItemCount. Nagrody są przypisane do konkretnych rekordów sezonu, a nie do kolejności na liście. Nie usuwaj i nie twórz ponownie istniejącego rekordu po rozpoczęciu wydarzenia; zmieniałoby to identyfikator nagrody. Nie zmieniaj dat/warunków aktywnego wydarzenia bez świadomej decyzji administracyjnej.
4. Dopiero po sprawdzeniu warunków zaznacz Enabled, wybierz Validate & Save Database i uruchom serwer.
5. Gracze na każdym poziomie zdobywają score z surowego XP oceny rzutu, także na maksymalnym poziomie. Premie combo, misje i zakupy nie zwiększają score. Po EndUtc nie nalicza się nowego score, ale można odebrać odblokowane nagrody aż do ClaimUntilUtc.
6. W oknie fontanny kliknij Season, aby zobaczyć progi i odebrać nagrody. Każdy próg można odebrać tylko raz na konto. Przedmioty są Bound; przy pełnym plecaku można ponowić próbę później. Odbiór nagród nie zwiększa wyniku rankingu tygodniowego.
7. Sezonowe rekordy postępu i odbioru zostają w bazie także po zakończeniu sezonu. Kolejny sezon ma własny wynik od zera; istniejące FP i poziom gracza pozostają.

Nowe tabele: FortuneSeasonInfo, FortuneSeasonRewardInfo, UserFortuneSeasonProgress, UserFortuneSeasonClaim.

## Nowości V2
- **ComboEvery = 3**, **ComboBonusPoints = 5**: co trzy trafienia Good lub lepsze przyznawany jest bonus. Normal, Miss, porzucenie próby, timeout lub reset dzienny przerywają serię. Ustaw ComboEvery = 0, aby wyłączyć.
- **DailyMissionTarget = 3**, **DailyMissionBonus = 10**: trzy trafienia Good+ w danym dniu dają jednorazowy bonus. Postęp jest wspólny dla konta i dla wszystkich fontann. Warto ustawić identyczny cel i nagrodę w każdej fontannie. DailyMissionTarget = 0 wyłącza misję. Reset o 00:00 UTC.
- Premie combo i misji zasilają Fortune Points, ale ranking tygodniowy nadal opiera się wyłącznie na podstawowych punktach za rzuty.
- Dodatkowe dane widoczne w oknie: dzienna misja, postęp combo, osobisty rekord i miejsce w rankingu. Zielony obszar paska odpowiada faktycznej tolerancji Perfect dla ustawionego kąta. Czerwony oznacza, że kąt trzeba poprawić.
- **Create Default Titles** w edytorze Fortune Fountain tworzy brakujące tytuły w klasycznym Milestone Info; nie nadpisuje istniejących wpisów. Zapisz bazę, następnie możesz ustawić przedmioty za każdy tytuł w Milestone Info. Tytuły zdobywa i aktywuje konkretna postać w istniejącym systemie Milestone, nie konto. Postęp tytułów liczony od V2 (nie ma migracji historycznych rzutów z V1).
  - Coin Thrower: 10 rzutów.
  - Fountain Adept: 25 trafień Good+.
  - Perfect Aim: 10 Perfect.
  - Fortune Streak: seria 5.
  - Fortune Devotee: 7 dziennych misji.
  - Blessed by Fortune: 1 000 zdobytych FP.
- Serwer przypisuje identyfikator otwartemu oknu. Opóźnione pakiety z poprzedniego okna nie anulują nowej próby i nie dokonują zakupu. Wyjście ze strefy zamyka okno nawet bez aktywnego rzutu.

## Rozgrywka
- Free attempt: wykorzystuje darmowy limit konta; Coin attempt: pobiera jedną monetę z głównego ekwipunku i limit dodatkowy.
- Próba zużywana jest przy jej przygotowaniu, także jeśli gracz potem przerwie. Dobierz kąt sugerowany przez wiatr, uruchom START SWEEP, zatrzymaj suwak przez THROW COIN.
- Odległość 1.5–4.8 m, sugerowany kąt od 35 do 55 stopni; wybrany kąt 20–70 stopni co 5. Bez trafienia brak punktów, Normal/Good/Great/Perfect według punktacji konkretnej fontanny.
- Punkty i postęp są wspólne dla konta. Limity są wspólne dla konta i resetują się o północy UTC; różne ustawienia limitów fontann umożliwiają wykorzystanie wyższego limitu, a nie osobną pulę.
- Ranking pokazuje pięć najlepszych kont w bieżącym tygodniu (poniedziałek 00:00 UTC). Nie ma wypłat nagród za ranking w tej wersji.
- Zakupy i bonusowe przedmioty są Bound. Przy pełnym ekwipunku zakup nie pobiera punktów; losowy bonus Perfect może zostać pominięty, ale naliczone punkty pozostają.
- Wynik ustalany przez serwer z czasu próby, kąta i kontrolowanej przez serwer odległości. Nie jest to pełny antybot: klient/automat może nadal próbować obliczać moment naciśnięcia.
- Wymagany test z różnym pingiem, gdyż korekta czasu korzysta z istniejącego pomiaru jednorazowego pingu i jest ograniczona do 250 ms w jedną stronę.

## Testy
Automatyczne sprawdzenia czystej matematyki:
`dotnet run --project Tests/FortuneFountainChecks/FortuneFountainChecks.csproj`

Testy integracyjne do wykonania po kompilacji:
- [ ] @fortune poza strefą lub przy nieaktywnej fontannie nie otwiera okna.
- [ ] @fortune w bezpiecznej strefie otwiera okno; trzy darmowe próby i limit dodatkowy.
- [ ] Zużycie monety z głównego plecaka, brak monety, brak miejsca w ekwipunku.
- [ ] Kąt i moc zmieniają wynik; prawidłowe punkty i animacja wyniku.
- [ ] Powtórzenie Throw z tym samym RoundId nie przyznaje drugi raz nagrody.
- [ ] Błędne RoundId, kąt spoza zakresu, próba bez fazy BeginPower nie przyznają nagrody.
- [ ] Wyjście ze strefy, zmiana mapy, śmierć, anulowanie, rozłączenie i timeout nie pozwalają odzyskać zużytej próby.
- [ ] Po ponownym zalogowaniu liczba prób i Fortune Points są zachowane.
- [ ] Reset dzienny oraz reset tygodnia, również przy kilku postaciach na jednym koncie.
- [ ] Fortune Shop: zakup poprawny, za mało punktów, pełny plecak, nieaktywna oferta oraz stronicowanie.
- [ ] Ranking sortuje według tygodniowego wyniku i nie pokazuje adresów e-mail.
- [ ] Edytor zapisuje dane, po restarcie są dostępne oraz nie wpływa na Fishing / Horse Taming.
- [ ] Rzut przy małych i dużych opóźnieniach sieci oraz różnej skali UI.
- [ ] Stary system Fortune Checker pozostaje niezależny.
- [ ] NPC przypisany w edytorze otwiera tylko właściwą fontannę; zwykły NPC działa bez zmian; zbyt duża odległość uniemożliwia otwarcie.
- [ ] Combo wypłacane dokładnie na 3., 6., 9. trafieniu; Normal/Miss i anulowanie resetują serię.
- [ ] Misja dzienna wypłacana tylko raz na konto, także po zmianie postaci, fontanny i restarcie; reset UTC.
- [ ] Zielony/czerwony obszar rzutu reaguje na tolerancję i kąt.
- [ ] Opóźniony pakiet Cancel/Buy z poprzedniego okna nie wpływa na nowo otwarte okno.
- [ ] Przycisk Title Presets tworzy brakujące tytuły tylko raz i umożliwia zdobycie/aktywację w Milestone.
- [ ] Osobisty wynik rankingu działa również poza TOP 5; premie combo/misji nie zwiększają rankingu.
- [ ] V3: pierwszy login istniejącego konta importuje XP tylko raz, zachowuje FP, tytuły i liczniki; nowe konto zaczyna od Lv1.
- [ ] V3: XP po Normal/Good/Great/Perfect, próg awansu, limit 50 i pasek XP, restart i zmiana postaci; Miss nie daje XP.
- [ ] V3: Journey pokazuje wymagania; NPC i zakup w sklepie weryfikują Fortune Level również przy spreparowanym pakiecie.
- [ ] V3: przykład sezonu pozostaje disabled, nowe progi są trwałe po zapisie; walidacja blokuje nakładające się okna claim.
- [ ] V3: przed StartUtc/po EndUtc brak przyrostu score; od EndUtc do ClaimUntilUtc odbiór nadal możliwy, po ClaimUntilUtc odrzucony.
- [ ] V3: gracz Lv50 nadal zdobywa score, nie przekracza limitu XP.
- [ ] V3: nagroda sezonowa odrzucana przy braku score, niższym levelu, pełnym plecaku, nieaktywnym rekordzie lub złym SeasonIndex; poprawny claim jest jednokrotny po relogu i na innej postaci.
- [ ] V3: kolejny sezon startuje z zerowym score i nie traci historii poprzedniego; FP/XP pozostają.
- [ ] V3: dodatkowe tytuły poziomów i za claim działają przez native Milestone, stare tytuły bez zmian.

## Dalsze rozszerzenia
Grafika posągów i wyraźniej animowane monety, dodatkowe nagrody dla liderów rankingu oraz buffy (np. przez skonfigurowane przedmioty) i zaawansowane zabezpieczenia przed automatyzacją. Artifact Breakthrough to osobny moduł.


## V4 — Fortune Talent Tree

Account-wide specialization, shared across every fountain. Earn one TP at each even Fortune Level (maximum 25 at level 50). Existing accounts automatically receive their level-derived budget. Nine default talents with five ranks each cost 1 TP per rank, so no account can learn everything. Bonuses only affect this minigame and never character combat stats.

| Branch | Talent | Required level | Bonus per rank | Prerequisite |
|---|---|---:|---|---|
| Precision | Steady Hand | 2 | +3 tolerance | None |
| Precision | Patient Aim | 10 | +120ms sweep period | Steady Hand rank 3 |
| Precision | Wind Reader | 20 | -4% angle penalty | Patient Aim rank 3 |
| Rewards | Lucky Pocket | 2 | +10% base FP | None |
| Rewards | Treasure Sense | 10 | +2 percentage points Perfect item chance | Lucky Pocket rank 3 |
| Rewards | Combo Master | 20 | +2 FP per paid combo | Treasure Sense rank 3 |
| Growth | Fast Learner | 2 | +10% Fortune XP | None |
| Growth | Daily Devotion | 10 | +2 FP per completed daily mission | Fast Learner rank 3 |
| Growth | Season Scholar | 20 | +8% seasonal score | Daily Devotion rank 3 |

### Administrator setup

1. Stop the game server and back up the databases.
2. Build matching Server and Client binaries from this branch.
3. Open Fortune Fountain Configuration in the server editor. Click **Create Default Talent Tree** (does not overwrite existing records). Edit the Talents tab if desired; validate and save.
4. To allow extra resets, create an item named exactly **Fortune Talent Reset Scroll** (recommended name; lookup uses the selected database item, not hardcoded text). Select it in the fountain's TalentResetItem field. No additional item-use script needed. Players click Scroll reset in the Talents tab.
5. Start server and distribute matching client. Reopen the editor or switch tabs to refresh prerequisites after manually creating rows.

Free reset: first reset immediately available, then every 72 hours (UTC). Scroll reset requires one configured item in inventory and leaves the free-reset cooldown unchanged. Both refund all historical TP spent, even if an administrator changed costs or disabled talents. A reset requires confirmation in the client.

Effects are limited by the server (tolerance +30, sweep +1200ms, angle penalty reduction +50%, base FP/XP/season score +100%, Perfect item chance +20 percentage points, combo/daily +50 FP). Existing sweep/tolerance limits also apply. Percentage bonuses round down to whole numbers. Weekly ranking counts unboosted base FP; improved accuracy may indirectly increase score. Season score uses original grade XP, with only Season Scholar directly increasing seasonal score.

### V4 verification checklist

- At Fortune levels 1, 2, 10 and 50 check TP budgets 0, 1, 5 and 25.
- Buy ranks, check prerequisite locks and insufficient TP; replay requests and try invalid talent IDs/branches. No overspending or rank >5.
- Confirm the client shows the same Perfect target band as the server uses.
- Verify FP / XP / seasonal bonuses separately, paid combo and daily mission only once, item bonus chance clamped to 100%.
- Cannot allocate/reset during an active throw; move outside fountain range and try an old view request.
- Reset once for free, then verify cooldown; consume a scroll and verify free cooldown unchanged; verify no item loss on rejected reset.
- Relog, switch character on the same account, restart the server; verify identical TP/ranks/cooldown and no changes to V3 progression.
- Disable a prerequisite or change cost; verify invalid chains do not provide bonuses and refunds reflect historical spending.
- Confirm there is no PvP/PvE stat change.
