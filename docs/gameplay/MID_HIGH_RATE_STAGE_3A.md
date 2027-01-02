# Mid/High Rate — etap 3A: Advanced Drop i Gold

Kontynuacja [1A](MID_HIGH_RATE.md) i [1B](MID_HIGH_RATE_STAGE_1B.md). Etap 2 (Hero) pozostaje zablokowany do wskazania rzeczywistej implementacji Hero. Nie dodano schematu DB, nowych przedmiotów ani automatycznego wipe. Kod na feature/mid-high-rates; do kompilacji i testów.

## Konfiguracja — niezależne moduły domyślnie OFF

Dodać do MidHighRate.ini na kopii testowej. Pełny restart procesu; odczytać stosowny log ON albo INVALID CONFIG. Rate 100 oznacza ×1; dopuszczalne 1–10000, cap 0–100. Nie włączać obu naraz w pierwszym teście.

```ini
[Drop]
DropEnabled=False
DropNormalPercent=300
DropRarePercent=150
DropBossPercent=200
DropBossChasePercent=150
DropPersonalBonusCapPercent=20

[Gold]
GoldEnabled=False
GoldPercent=200
GoldPersonalBonusCapPercent=20
```

## Jeden roll — jedna kategoria

| Źródło | Rarity z ItemInfo | Mnożnik szansy |
| --- | --- | ---: |
| zwykły mob | Common | ×3 |
| zwykły mob | Superior lub Elite | ×1.5 |
| boss (MonsterInfo.IsBoss) | Common lub Superior | ×2 |
| boss (MonsterInfo.IsBoss) | Elite | ×1.5 |

O klasyfikacji decydują istniejące pola DB, nie nazwa moba lub przedmiotu. Boss bez flagi IsBoss nie dostanie boss rate. Elite z bossa jest kategorią chase; tę konwencję trzeba zweryfikować podczas audytu itemów, bo błędny Rarity spowoduje błędne mnożenie.

Przykład (szanse nominalne, solo, bez bonusów i Fortune): wpis 1/100 daje 3% Common, 1.5% Superior/Elite z moba, 2% zwykłego lootu bossa lub 1.5% Elite z bossa. Wpis 1/10000 Elite z bossa daje 0.015%, nie 0.03%. Cap 100% szansy. Mnożnik nie dodaje drugiego losowania i nie zwiększa liczby sztuk w pojedynczym trafieniu.

Nowa ścieżka używa bazowej szansy 1/(Chance × liczba graczy), kategorii, osobistego DropRate od -100 do +20% i istniejącego mnożnika składu grupy, mapy i growth. Pomija BaseDropRate. Przykład 1/100 Common z +200% osobistego bonusu: 3.6% (cap +20%), a nie 9%. Party korzysta z istniejącej ścieżki podziału, nie z nowej puli EXP. Współdzielony loot nadal losuje raz. Nie zmieniono właściciela, zasad zbierania, podatków ani istniejących kontroli ItemBot/GoldBot.

Wyłączenia z nowej klasyfikacji: wpisy Chance=1, PartOnly, EasterEvent, zarejestrowane waluty, ItemType.Currency, ItemPart, LootBox, Bundle, ItemEffect.Experience i ItemPart. Zachowują legacy, w tym jego BaseDropRate. Quest drops rozliczane osobno bez nowych stawek; inne źródła lootu (eventy poza MonsterObject.Drop, skrzynki, crafting) nie są zmieniane. Zwykłe źródła o specjalnym znaczeniu bez żadnego z tych znaczników wymagają audytu DB. Nie interpretować tego jako globalny rate wszystkich źródeł.

Fortune: akumulacja wg tego samego progu używanego przez nowy roll, z zachowaniem istniejącej ilości i zapisanych progress/count na koncie (bez migracji). Stare konto może posiadać historyczny progress. Fallback fragmentu po nieudanym losowaniu zachowuje próg legacy, nie jest dodatkowo mnożony; częstość fragmentów może pośrednio spaść, bo mniej prób pełnego przedmiotu kończy się porażką. PartOnly działa jak poprzednio. W nowej ścieżce próg jest wyłączny (roll < threshold): 0 nigdy nie trafia z RNG, maksymalny próg zawsze trafia; Fortune nadal może wypłacić już zgromadzony postęp. Legacy zachowuje swoją dotychczasową nierówność.

## Gold

Zmienia się ilość złota w nagrodzie, nie nominalny próg RNG. Fortune nadal rozlicza postęp w jednostkach ilości; rzeczywistą częstość z Fortune ON należy zweryfikować osobno. GoldInfo: po randomizacji i podziale przez liczbę graczy ×2, następnie własny GoldRate ograniczony do -100..+20%, zachowane map/growth. Nowa ścieżka pomija BaseGoldRate; zaokrągla w dół na końcu. Np. 1000 → 2000, +200% osobistego bonusu → 2400; czterech odbiorców indywidualnie: bazowy udział 250 → 500 przed buffami i podatkiem. Wpisy PartOnly/EasterEvent pozostają legacy. Inne waluty, group currency sharing, podatki gildii, Companion i GoldBot zachowują istniejące ścieżki. Automatyczne zbieranie przez Companion nie jest tu modyfikowane.

Drobna niezależna poprawka bezpieczeństwa danych: pomijamy niepoprawne rekordy (ujemna Chance, Amount<=0, players<=0; Chance=0 było już pomijane). Bezpieczna randomizacja amount jako long, również przy wyłączonych profilach. Z tej przyczyny OFF oznacza poprzednią ekonomię dla poprawnych rekordów, nie identyczne zachowanie dla błędnych danych lub skrajnych przepełnień.

## Testy i akceptacja

```powershell
dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj
dotnet build ServerLibrary/ServerLibrary.csproj
```

Testy konsolowe obejmują klasyfikację, wszystkie domyślne rate, grupowy dzielnik, cap bonusu, progi, ochronę specjalnych wpisów, Gold x2, cap, zero i niepoprawne konfiguracje. Brak SDK .NET 10 w środowisku roboczym — nie uruchomiono build/test C#.

Na oddzielnej migracyjnej kopii DB (backup):
1. OFF/OFF: porównać z master na tej samej wersji DB; solo, grupy indywidualne i sharing. Sprawdzić logi.
2. Drop ON/Gold OFF: cztery kategorie, test Chance 2/100/10000; do częstych prób min. 100k losowań w kontrolowanym harnessie, bez Fortune albo ze śledzeniem jego wypłat osobno.
3. Fortune ON/OFF, nowe i stare konto, PartOnly i zwykłe fragmenty, gwarantowane, quest, EasterEvent, waluty, skrzynki, DropSet, ItemBot oraz Companion i harvest. Brak dodatkowego losowania grupowego.
4. Drop OFF/Gold ON: identyczna nominalna szansa RNG (Fortune OFF); średnia ilość złota ×2 przy braku buffów; bonus +200% daje max +20%, z podziałem i podatkiem. GoldBot, waluty inne niż gold, map/growth.
5. Oba ON: 60 i 120 minut powtarzalnego farmienia dla każdej klasy solo i party na tych samych mapach, również LL; mierzyć gold/h, koszt potów i napraw, liczby Superior/Elite, DPS i zgony. Nie porównywać samych stacków bez czasu i liczby zabitych mobów. Jeśli gold/h wypiera nagrody bossów lub Elite przestają być rzadkie, korygować rate, nie mnożyć dodatkowo globalnego INI.
6. Zły DropNormalPercent / GoldPercent (0), restart, sprawdzić że tylko odpowiedni moduł pozostaje OFF. Rollback: ustawić oba False, restart; rollback nie usuwa już zdobytego lootu.

## Następne kroki

3B: aktualna kopia DB i audyt tabel MonsterInfo, ItemInfo, DropInfo, CurrencyInfo, map i sklepów. Uporządkować poziomy/statystyki sprzętu (broń lvl 20 nie dominuje nad porównywalną lvl 49 bez uzasadnienia), listy bossów, osobne tokeny/pity oraz docelowe szanse; nie tworzyć nazw ani ID przed sprawdzeniem realnej DB. Następnie osobno balans klas, petów (Infernal), AoE Massacre i boss AI/LL. Nie merge'ować przed buildem i testami ekonomii.
