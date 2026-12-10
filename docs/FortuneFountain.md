# Fortune Fountain V2 – installation and tests (PL)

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

## Dalsze rozszerzenia
Grafika posągów i wyraźniej animowane monety, nagrody sezonowe oraz buffy (np. przez skonfigurowane przedmioty) i zaawansowane zabezpieczenia przed automatyzacją. Artifact Breakthrough to osobny moduł.
