# Monster Codex — pierwsze uruchomienie (wersja testowa)

Gałąź: `feature/monster-bestiary`. Nie wdrażaj bezpośrednio na działającym serwerze.

## Przygotowanie

1. Zatrzymaj serwer i zrób kopię całego katalogu gry, bazy `System.db`, `Users.db` i konfiguracji `Server.ini`. Zachowaj też klucz szyfrowania bazy, jeżeli jest używany.
2. Pobierz gałąź Monster Codex. Zbuduj klienta oraz Server.exe z tego samego commita (.NET 10, Windows, zależności projektu, w tym DevExpress). Nie mieszaj bibliotek ze starszej wersji.
3. Uruchom serwer testowy na osobnej kopii bazy, z oddzielną konfiguracją sieci. Nie nadpisuj danych produkcyjnych.
4. W Server.exe, Monsters > Monster Info, włącz Codex Enabled dla kilku potworów i bossów. Nadaj im Codex Region, np. TEST. Dla szybkiego testu ustaw Codex Milestones na `1:50,2:50,3:50`. Puste pole używa normalnych progów.
5. W Monsters > Monster Codex ustaw nagrody i bonusy; zapisz przy zatrzymanym serwerze. Zsynchronizuj bazę systemową z klientem zgodnie z dotychczasową procedurą projektu.

## Reset scroll — opcjonalny

- Item Name: `Codex Reset Scroll`
- Item Type: `Consumable`
- Shape: `23`
- Stack Size: `100` (propozycja)
- Required Class / Gender: wszystkie klasy i obie płcie
- Required Type: Level; Required Amount: 0
- Item Effect: None / brak dodatkowego efektu

Serwer rozpoznaje typ i Shape, nie nazwę. Sprawdź, czy żaden inny przedmiot Consumable nie używa Shape 23. Ustaw grafikę, handel i źródło dropu samodzielnie.

## Testy w grze

| Próba | Oczekiwany wynik |
|---|---|
| Shift+B (lub przypisany skrót Monster Codex Window) | Otwiera okno; zwykłe B nadal otwiera mapę |
| Zabicie 1, 2 i 3 potworów testowych | Kolejne progi przyznają CP tylko raz |
| Czwarty kill | Brak ponownej nagrody za ukończone progi |
| Zabicie bossa | Zmiana licznika w Bosses |
| Ukończenie wszystkich potworów regionu TEST | Jednorazowe nagrody regionu |
| Kupno umiejętności | Poprawny koszt i nowy rank |
| Kupno bez CP / bez wymaganego ranku | Odmowa bez utraty CP |
| Free Reset | Zwrot CP, cooldown 72 h |
| Powtórny Free Reset przed terminem | Odmowa |
| Scroll przy aktywnym cooldownie | Reset po zużyciu 1 sztuki; termin darmowego resetu bez zmian |
| Scroll bez wydanych CP | Nie zużywa przedmiotu |
| PvE / PvP / pet przeciwnika | Bonus wyłącznie w przewidzianych ścieżkach PvE |
| Odbiór nagrody przedmiotowej | Jedna przesyłka, brak duplikacji |
| Pełna poczta | Odmowa odebrania nagrody bez utraty prawa do niej |
| Relog i restart po zapisaniu bazy | CP, ranki, tytuły, cooldown oraz nagrody zachowane |
| Ranking po odświeżeniu | Gracze online i offline, punkty lifetime |
| Przejście następna / poprzednia strona | Bez pominiętych pozycji przy granicach stron |

## Warunki przed wdrożeniem

- Zielone zadania GitHub Actions: checks, client i administration. Jeżeli prywatne zależności uniemożliwiają kompilację w CI, zbuduj lokalnie z licencjonowanymi zależnościami.
- Testy graficzne i mechaniki wykonane na kopii bazy.
- Nie zmieniaj identyfikatorów odebranych nagród ani nazw regionów po uruchomieniu systemu bez planu migracji. Zmiana nazwy regionu może utworzyć nowy klucz nagrody.
- Tytuły są obecnie kolekcjonerskie i widoczne w Codex; nie są jeszcze wyświetlane nad postacią.
- Po użyciu scrolla odśwież zakładkę Skill Tree.
- Zachowaj kopię starej bazy i binariów. Przy powrocie do starego kodu korzystaj ze zgodnej kopii bazy; nowe dane Codex mogą nie zostać zachowane przez starszy schemat.
- Zapis nagród i progresji korzysta z cyklu zapisu MirDB. Nie gwarantuje zachowania zmian wykonanych po ostatnim zapisie przy nagłej awarii.

## Testy automatyczne

```powershell
dotnet run --project Tests/MonsterCodexChecks/MonsterCodexChecks.csproj -c Release
dotnet run --project Tests/ItemPacketChecks/ItemPacketChecks.csproj -c Release
dotnet build Client/Client.csproj -c Release -p:Platform=AnyCPU
dotnet build Server/Server.csproj -c Release -p:Platform=AnyCPU
```
