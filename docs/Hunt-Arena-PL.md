# Hunt Arena – dwuminutowe polowanie PvE

Codziennie minutę przed startem serwer ogłasza zapisy. Wpisz w miejskiej strefie bezpieczeństwa `@Arena`, żeby wejść na wspólną mapę i zobaczyć odliczanie. Przy domyślnej godzinie 20:00 czasu polskiego wejście trwa od 19:59 do 20:00. Wszyscy zaczynają jednocześnie, koniec następuje o 20:02.

Biegaj i uderzaj potwory zwykłym atakiem na sąsiedniej kratce przed postacią. Jeden trafiony cel znika i daje jeden punkt. Każda klasa potrzebuje jednego ciosu i ma tę samą przerwę między zamachami (900 ms). Można trzymać broń. Obrażenia z wyposażenia i skilli nie zmieniają wyniku. Pety nie zdobywają punktów. Gracze rywalizują liczbą trafień i nie mogą atakować się nawzajem.

Raz na sekundę serwer uzupełnia cele w losowych miejscach. Przy jednym graczu utrzymuje do siedmiu celów, przy dwóch do dziesięciu, maksymalnie czterdzieści. Po dwóch minutach każdy obecny uczestnik otrzymuje złoto za własny wynik i wraca do miejsca zapisu. Domyślna nagroda wynosi 1 000 złota za punkt, więc 17 potworów daje 17 000 złota. Wyjście, śmierć lub rozłączenie przed końcem oznacza utratę wyniku. Cele eventowe nie dają dodatkowego dropu ani EXP.

## Konfiguracja w Zirconie

1. Zbuduj serwer z gałęzi tej zmiany (.NET 10).
2. W **Map Info** utwórz osobny wpis, np. `Hunt Arena`. Możesz wykorzystać istniejący plik małej sali, który już masz po stronie serwera i klienta. Wybierz niewielką, połączoną przestrzeń. Zapisz jej **Index**, ustaw **Fight = Safe** i **Can Horse = False**. Pozostaw salę bez zwykłych respawnów, stref bezpieczeństwa, bind pointów i przejść. Serwer rozmieszcza uczestników oraz cele na wolnych polach całej mapy.
3. W **Monster Info** wybierz wygląd zwykłego, chodzącego potwora i zapisz jego **Index**. Arena używa specjalnych celów eventowych z tym wyglądem. Nie dodajesz przedmiotu ani NPC do bazy.
4. Przy wyłączonym serwerze ustaw w **Server.ini** poniższą sekcję. Zastąp zera własnymi indeksami. Zero w ArenaMapIndex wyłącza wydarzenie. Zegar uwzględnia polski czas letni i zimowy. Wybierz godzinę poza nocną zmianą czasu.

```ini
[PvEArena]
ArenaMapIndex=0
ArenaMonsterIndex=0
ArenaStartWarsaw=20:00:00
ArenaGoldPerKill=1000
```

5. Udostępnij klientom zaktualizowaną bazę systemową, jeśli dodałeś mapę lub potwora, i uruchom serwer. Do szybkiego testu ustaw godzinę kilka minut do przodu.

## Test z klientem

- Zapisz dwie postacie z miasta. Przed startem oraz po upływie 120 sekund żaden cios nie powinien dać punktu.
- Uderz ten sam cel dwiema postaciami. Punkt otrzymuje gracz, którego trafienie serwer obsłużył jako pierwsze.
- Sprawdź zwykły cios każdą klasą, włączony wcześniej skill Warriora, czar Wizarda, atak peta Taoisty i próbę ataku innego gracza.
- Pozostań do końca, porównaj wynik ze zmianą salda złota i sprawdź powrót do miasta. Drugą postacią opuść rundę przed czasem i sprawdź brak wypłaty.
