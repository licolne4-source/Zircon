# Equipment Forge — nowy system ulepszania wyposażenia (etap 4B)

Niezależna progresja konkretnego egzemplarza itemu: Forge +0…+10, nie zastępuje dziś refine, master refine, socketów, craftingu ani ich danych. Na życzenie właściciela nie zmieniamy ręcznie bazowych statystyk przedmiotów ani petów. To osobny system i pierwsza implementacja NPC, bez nowego dedykowanego okna klienta.

## Zasady i proponowana ekonomia

| Cel | Bazowa szansa | Gold za próbę | Materiał (gdy skonfigurowany) | Łączny bonus do wybranych bazowych statystyk |
| --- | ---: | ---: | ---: | ---: |
| +1 | 100% | 50 000 | 1 | +2% |
| +2 | 100% | 200 000 | 1 | +4% |
| +3 | 90% | 450 000 | 2 | +6% |
| +4 | 80% | 800 000 | 2 | +8% |
| +5 | 70% | 1 250 000 | 3 | +10% |
| +6 | 60% | 1 800 000 | 3 | +12% |
| +7 | 45% | 2 450 000 | 4 | +14% |
| +8 | 35% | 3 200 000 | 4 | +16% |
| +9 | 25% | 4 050 000 | 5 | +18% |
| +10 | 15% | 5 000 000 | 5 | +20% |

Porażka zużywa koszt, ale nie obniża ranku i nie niszczy itemu. Pity +10 punktów procentowych po każdej porażce na danym stopniu; maksymalnie 100%, po sukcesie licznik zeruje się. Dla +10: 15%, 25%, …, 95%, następnie 100% (najpóźniej dziesiąta próba). Właściciel itemu nie ma możliwości kupienia gwarantowanego wyniku ani zwiększenia szansy przez client packet. Rank i pity należą do itemu, nie gracza.

Gold = ForgeGoldBase × (docelowy rank)^2. Materiał = ForgeMaterialBaseCount × ceil(docelowy rank/2). Przy domyślnej stawce minimum od +0 do +10 to 19,25 mln gold; matematyczna wartość oczekiwana ok. 45,31 mln, skrajny gwarantowany limit przy najgorszych RNG 146,75 mln. Są to obliczenia dla jednego przedmiotu, bez ewentualnego materiału, nie pomiar gospodarki serwera. Skorygować ForgeGoldBase po pomiarze gold/h dla Mid/High Rate, nie automatycznie podnosić drop.

## Premie

Każdy rank daje 2% **wyłącznie dodatniej wartości bazowej ItemInfo.Stats**, zaokrąglone w dół na każdą statystykę.
- Broń: istniejące Min/Max DC, MC i SC.
- Pancerz, hełm, buty, tarcza: istniejące Min/Max AC/MR, HP i MP.
- Naszyjnik, bransolety, pierścienie: powyższe ofensywne i defensywne statystyki.
- Nie tworzy statystyki z zera, nie zwiększa attack speed, procentowych statów, critical, life leech, odporności procentowej, petów, EXP ani dropu. Nie mnoży refine/socket/added stats. Przykład bazowe MaxDC 100 + refine 20 + Forge +10 = 100+20+20, a nie 144. Niskie bazowe staty mogą nie zyskać nic na pojedynczym ranku; NPC pokazuje rzeczywisty przyrost albo brak przyrostu na tym ranku. Item bez żadnego możliwego dodatniego przyrostu na +10 nie jest kwalifikowany.
- +0 nie zmienia statystyk. Statystyki wyliczają się ponownie w UserItem.StatsChanged; nie zapisujemy dodatkowego UserItemStat, więc legacy reset/refine nie dubluje ani nie usuwa bonusu Forge. Własność i rank przechodzą z itemem; CreateFreshItem(UserItem) zachowuje oba pola. Kwalifikowane itemy są nie-stackowalne (StackSize=1, Count=1).
- Wyłączone specjalne ItemEffect, quest, czasowe, GM, Marriage, Locked, Worthless, NonRefinable. Bound dozwolone. Nie zmieniano ItemInfo, flag ani wartości istniejących rekordów. Zmiany tylko przy jawnej, zatwierdzonej próbie.

## Konfiguracja

```ini
[EquipmentForge]
ForgeEnabled=False
ForgeGoldBase=50000
ForgeMaterialName=
ForgeMaterialBaseCount=1
```

Wymaga pełnego restartu, log Equipment Forge ON. GoldBase 1..10 000 000; MaterialBaseCount 1..100. Domyślnie gold-only (bez wymyślania istniejącego materiału w DB). Docelowy materiał np. **Forge Shard** — propozycja nazwy, nie istniejący potwierdzony rekord. Jeżeli właściciel doda go do ItemInfo, ustawić ForgeMaterialName=Forge Shard. Musi pasować do dokładnie jednego rekordu (bez rozróżnienia wielkości liter), typu Ore lub Consumable, StackSize > 1, ItemEffect None i nie być walutą. Brak lub duplikat/niepoprawny typ blokuje podgląd i próbę bez pobierania gold. Materiały liczone wyłącznie w Inventory, z wyłączeniem zablokowanych, czasowych/quest/GM i innych chronionych stacków. Nie pobiera z peta, magazynu, ekwipunku.

## NPC — konfiguracja w istniejącym edytorze

Nowe wartości enum dopisane na końcu, istniejące numery zachowane:
- NPCActionType.ForgePreview = 23; NPCActionType.ForgeUpgrade = 24
- NPCValueType.ForgeStatus = 5

W NPCPageView (po kompilacji aktualnych LibraryCore i serwera/klienta) utworzyć NPC i stronę wejściową z przyciskami dla slotów. Każdy przycisk prowadzi do osobnej strony podglądu; każda strona potwierdzenia jest inną stroną, z równym IntParameter1. Nie konfigurować innych akcji TakeGold/TakeItem na tych stronach; Forge sam obsługuje koszt.

Przykład dla broni (slot 0):
1. Strona Forge_Weapon_Preview: DialogType None. Say: `<1:Forge unavailable.>\n[Confirm upgrade:1]\n[Back:2]` (w edytorze użyć rzeczywistych podziałów linii). Actions: ForgePreview, IntParameter1=0. Values: ValueID=1, ValueType=ForgeStatus. Buttons: ButtonID=1 -> Forge_Weapon_Result, ButtonID=2 -> menu. Nie pozostawiać pustego Say/automatycznego SuccessPage.
2. Forge_Weapon_Result: DialogType None. Say: `<1:Forge unavailable.>\n[Try again:1]\n[Back:2]`. Actions: ForgeUpgrade, IntParameter1=0. Values: ValueID=1, ValueType=ForgeStatus. Buttons: ponowny podgląd -> Forge_Weapon_Preview, menu -> wejście. W żadnym wypadku nie umieszczać Preview i Upgrade na tej samej stronie.
3. Dla pozostałych slotów powtórzyć parę stron, zmienić IntParameter1: Armour 1, Helmet 2, Necklace 4, BraceletL/R 5/6, RingL/R 7/8, Shoes 9, Shield 15. Wyłącznie aktualnie założony przedmiot. NPC tekst pokazuje nazwę, obecny i kolejny rank, szansę, gold/materiał, faktyczny przyrost oraz wynik. Na razie +rank widoczny w dialogu NPC; zwykły tooltip pokazuje zaktualizowane AddedStats, ale bez osobnej odznaki +rank. Dedykowane okno z item slotem i podglądem do kolejnego etapu.

Bezpieczeństwo: maks. 3 pola od NPC, ta sama mapa, żywy gracz, bez trade. Potwierdzenie ważne 30 s, jednorazowe, powiązane z NPC, stroną, mapą, slotem, instancją itemu, Info, rankiem i pity. Ponowne otwarcie NPC czyści podgląd. Przed pobraniem sprawdza aktualny gold, materiał i item. Wykonanie wymaga oddzielnej strony osiągniętej z aktywnego podglądu. Po próbie aktualizuje istniejące pakiety item stats / inventory / gold; success i failure pokazują dialog. Nie dodano własnych pakietów ani nowych warunków dropu. Brak osobnej transakcji dyskowej: precheck wszystkich kosztów w wątku gry, ale awaria w trakcie zapisu DB wymaga testu integralności i backupu.

## Dane i testy

UserItem ma dwa nowe pola MirDB (int, początkowo 0): ForgeRank, ForgeFailures. DBMapping jest nazwami właściwości, lecz migracja rzeczywistej wersji bazy, backup i relog/restart są obowiązkowe przed wdrożeniem. Żadnej kopii DB nie edytowano. ForgeEnabled=False blokuje nowe próby, istniejące ranki nadal są liczone po StatsChanged, żeby nie zabierać zarobionych bonusów. Powrót do starszego binarium bez nowych pól nie jest bezpiecznym zachowującym rank rollbackiem; wymaga kopii bazy.

```powershell
dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj
dotnet build ServerLibrary/ServerLibrary.csproj
```

Dopisano testy czystej polityki dla każdego ranku, kosztu, najgorszego RNG, gwarancji pity, braku utraty ranku, limitów, roundingu i overflow. Brak SDK .NET 10 w środowisku roboczym — nie uruchomiono build/test C#.

Testy na kopii DB, zgodny klient i narzędzie GM:
1. Backup bazy, OFF, otworzyć istniejące refine/socket/upgrade; rank wszystkich starych itemów 0, statystyki identyczne z poprzednim buildem; utrwalić zapis, restart.
2. ON, stworzyć NPC według instrukcji. +1/+2 gwarantowane, koszt 50k/200k; +3 wzór 90%, kontrolowany RNG; test +10 z wymuszoną serią porażek w harnessie, nie na produkcji. Rank nie spada, pity rośnie o 10 pp i zeruje po sukcesie. Sprawdzić rozliczenie po każdej próbie.
3. Preview, zamiana itemu w slocie, trade, zmiana mapy, odejście, ponowne otwarcie NPC, 30 s expiry, podwójny packet potwierdzenia i bezpośrednia próba strony result: bez kosztu/zmiany w odrzuconych przypadkach. Brak gold, brak materiału, dwa stacki, niepoprawna nazwa/duplikat, locked/quest/companion/storage, niepoprawne sloty, cap +10.
4. Porównać raw DC/MC/SC, AC/MR, HP/MP, item tooltip, statystyki gracza. Zwykła broń bazowe 100 + refine 20 + rank10 = 140. Socket, craft reroll i reset refine nie skalują ani nie usuwają ranku; sprawdzić rzeczywiste ścieżki podglądu statystyk. Niekwalifikowane itemy odrzucane.
5. Relog/restart/migracja MirDB, trade, consign, mail, ground drop, kopia itemu i zniszczenie itemu; rank/pity zachowują się zgodnie z cyklem życia itemu, nie dublują bonusu. Item stackable nie może w ogóle wejść do Forge. Zweryfikować pełny inwentarz oraz losowe przerwanie podczas zapisu na testowej bazie.
6. Zmierzyć rzeczywistą ekonomię gold/h oraz DPS 4 klas +0/+5/+10, także z legacy refine. Po akceptacji ustalić materiał, szanse jego dropu, koszty, ewentualne dedykowane UI; nie podkręcać bazowych itemów ani petów. Nie merge'ować przed wykonaniem testów.


## Stage 4C extension
The optional keyboard window and typed Forge runes are documented in [Equipment Forge window and runes](MID_HIGH_RATE_FORGE_WINDOW_RUNES.md). NPC upgrade remains supported.
