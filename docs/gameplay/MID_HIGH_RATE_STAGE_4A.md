# Mid/High Rate — etap 4A: Massacre i Skill Damage

Decyzja właściciela: na razie nie zmieniamy przedmiotów, ich statystyk, petów ani summonów. Nie ruszono DB, bonusów ekwipunku, Infernal, summon cooldownów ani AI bossów. Zmiany tylko w kodzie serwera, testach i dokumentacji na feature/mid-high-rates. Oba nowe moduły domyślnie OFF i niezależne.

## Konfiguracja w MidHighRate.ini

```ini
[Massacre]
MassacreGuardEnabled=False
MassacreMaxTargets=8

[SkillDamage]
SkillDamageEnabled=False
SkillDamageRates=FireBall:100:100;FireSword:100:100;EvilSlayer:100:100;Massacre:100:100
```

Po zmianie pełny restart procesu; sprawdzić stosowny log ON albo INVALID CONFIG. Nie włączać modułów na produkcji przed buildem i testami. Błędne wartości wyłączają odpowiedni moduł, nie pozostałe. W przypadku Massacre OFF oznacza dotychczasową ścieżkę, wraz z jej potencjalnym błędem.

## Massacre: diagnoza z kodu

W AttackLocation kilka opóźnionych ataków może dostać ten sam List<MagicType>. W pierwotnym AttackCompletePassive Massacre dopisuje siebie do tej listy i przekazuje ją następnym DelayAttack. Player.Attack rozpoznaje Massacre w liście, wówczas podmienia power na extra; nie ma w pierwotnym Massacre blokady kolejnej fali po zabiciu własnym prociem. To dwa konkretne mechanizmy, które mogą powodować zanieczyszczenie kolejnych trafień i rozchodzenie się fali. Nie odtworzono dotąd zgłoszenia w grze, więc nie przesądzamy, że to jedyna przyczyna.

Profil Guard ON:
- Źródło: overkill (ujemne HP) po rzeczywistym trafieniu fizycznym, zgodnie ze starym wyzwalaczem; własne trafienia oznaczone Massacre nie tworzą kolejnej fali.
- Promień 1 pola i 600 ms opóźnienia pozostają oryginalne. Nie zwiększamy obszaru do 3.
- Do 8 różnych, kwalifikowanych MonsterObject na jedno normalne zabicie (ustawienie 1–8); kolejność odległość od miejsca śmierci, potem ObjectID. Boss nadal odporny na falę, PvP bez bezpośredniego trafiania graczy. Pety nie zmieniają statystyk; legalność celowania w istniejącego peta nadal zależy od CanAttackTarget.
- Zamiast współdzielonego List<MagicType> przechowujemy target, oryginalną instancję mapy, miejsce śmierci i moc; przy wykonaniu sprawdzamy żywego właściciela, mapę, zasięg od punktu wybuchu, boss flag, aktualne warunki CanAttackTarget i CanUseMagic. Cel wychodzący poza falę przed trafieniem nie dostaje obrażeń.
- Każdy opóźniony hit otrzymuje własną listę zawierającą jedynie Massacre. Nie odziedziczy Karma, BladeStorm lub innych wpisów z ataku źródłowego; nie modyfikuje innych oczekujących ataków. Zachowana standardowa ścieżka Attack, w tym obrona/odporności, accuracy, EXP skilla i rozliczenia trafienia.
- Moc pozostaje abs(ujemne HP) * Magic.GetPower() / 100, zabezpieczona przed overflow. Limit jest na falę, a nie na całe wielocelowe użycie innego skilla: kilka legalnych zwykłych zabójstw może utworzyć kilka niezależnych fal. Nie jest to globalny cap DPS.

## Skill Damage Manager — pierwsza wersja

Format: nazwa MagicType:procent PvE:procent PvP, wpisy rozdzielone średnikiem. 100 = bez zmiany. Przykład tylko do testów: FireBall:110:85 oznacza +10% mocy pojedynczego bezpośredniego trafienia w dzikiego moba i −15% w gracza. To NIE rekomendacja nerfu Wizarda. Początkowa konfiguracja dla czterech klas to 100:100.

- 25–200% dla obu trybów, liczby całkowite. Nieznana nazwa, wpis cyfrowy, None, błędna składnia lub duplikat powodują OFF całego SkillDamage i log. Pusta lista oznacza brak korekt, nie globalne skalowanie.
- Profil działa wyłącznie w PlayerObject.Attack i PlayerObject.MagicAttack, po obliczeniu mocy i podstawowych odporności, przed ob.Attacked. Przy dodatnim wejściu zaokrągla w dół (min. 1), wynik saturuje do int.MaxValue. Dalsze istniejące tarcze, krytyk, rebirth itd. mogą zmienić rzeczywistą utratę HP. BladeStorm przy jednoelementowej liście skaluje moc przed podziałem na dwie połówki, nie podwójnie.
- Wymagana lista z dokładnie jednym typem skilla, faktycznie znanym przez postać. Nie zmieniamy normalnego ataku (pusta lista), złożonej listy skilli/passive/augment, summonów, trafień na petach, leczenia, buffów, samodzielnych DoT, dodatkowej procentowej porcji Karma i bezpośrednich wywołań Attacked poza powyższymi ścieżkami. Dot powstały z już zmienionego hitu może pośrednio zależeć od jego obrażeń. Masa AoE może mieć jeden typ na trafienie i wtedy kwalifikuje się; nie mnożymy skilla drugi raz za każdy wpis w liście.
- Nie jest to jeszcze konfigurator obejmujący każdą umiejętność i każdy wariant jej obrażeń. W szczególności melee często tworzy listę z kilkoma skillami, a dodatkowe obrażenia i statusy mogą omijać centralną ścieżkę. Przed kolejnym etapem audytować konkretne spelle i ich źródło damage, dołożyć jawne tagi tam, gdzie potrzeba. Żadna wartość czaru w bazie nie została zmieniona.

## Build i testy

```powershell
dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj
dotnet build ServerLibrary/ServerLibrary.csproj
```

Dopisano testy czystej polityki: overkill, brak łańcucha, promień, deduplikacja/cap, overflow, parser, niezależne PvE/PvP, brak efektu na złożone i podstawowe ataki. SDK .NET 10 nadal niedostępne — kompilacji i testów C# nie wykonano.

Na kopii serwera:
1. Guard OFF, odtworzyć Massacre przy gęstych grupach 20+ mobów i FlameSplash; zapisać obrażenia, mapę oraz liczbę procków. Guard ON: pojedynczy overkill, do 8 celów promienia 1, brak kolejnej fali po dobijaniu przez Massacre. Dwa zwykłe overkille mogą niezależnie tworzyć fale. Powtórzyć przy kilku celach na tej samej komórce i cap 1/3/8.
2. Cel rusza ponad promień, właściciel umiera/przenosi mapę, mob ginie, staje się bossem/nielegalnym celem lub zmienia mapę przed upływem 600 ms: brak trafienia. Pety nadal zgodnie z obecnymi regułami CanAttackTarget i bez zmian cooldownów/statystyk.
3. Guard ON, Damage OFF: sprawdzić overkill formula, EXP skilla, item durability, accuracy, resistance, rozdawanie EXP/loot i normalne AoE. Szczególnie FlameSplash/Karma: kolejny oryginalny atak nie może otrzymać znacznika Massacre.
4. SkillDamage ON, 100:100: takie same obrażenia w tych samych warunkach jak OFF. Następnie FireBall 110:85, pojedynczy mob i gracz, bez losowego krytyka/absorpcji, porównać power przed Attacked; pozostałe czary i ataki niezmienione. Powtórzyć FireSword, EvilSlayer i Massacre (z Guard ON).
5. Sprawdzić cel peta, własny pet hitting, leczenie, periodic damage, umiejętności z dodatkami, normalne ataki i Karma/BladeStorm. Nie oczekiwać, że każdy spell kwalifikuje się.
6. Zły rate, zły cap i restart: wskazany moduł OFF, drugi działa samodzielnie. Rollback: oba False, restart. Nie merge'ować na master przed pozytywnymi testami.

## Dalsze prace

Najpierw kompilacja, testy EXP/drop/Massacre, pomiar PvE/PvP. Audytować konkretne problematyczne czary bez odgórnej zmiany balansu; przedmioty i pety odłożone na życzenie właściciela. Boss AI i Hero nadal wymagają osobnego etapu. Nie dokładać nowych czarów ani generować przedmiotów automatycznie.
