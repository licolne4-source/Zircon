# Mid/High Rate — etap 1B: Party EXP i źródła progresji

Gałąź feature/mid-high-rates. Kontynuacja [etapu 1A](MID_HIGH_RATE.md). Kod do kompilacji i testów; wszystkie nowe przełączniki domyślnie False. Nie zmieniano master, bazy ani serwera produkcyjnego.

## Konfiguracja

Dodać do MidHighRate.ini (pełny restart procesu po zmianie). Każdą funkcję można testować niezależnie od profilu MonsterExperience/Enabled. 100 = ×1; 200 = ×2 itd. Nie ustawiać równocześnie globalnych mnożników jako zamiennika konfiguracji.

```ini
[PartyExperience]
PartyEnabled=False
PartyRange=12
PartyActivitySeconds=30
PartyMemberSharePercent=90
PartyMaxRewardMembers=6

[Progression]
QuestEnabled=False
QuestExperiencePercent=200
SkillEnabled=False
SkillExperiencePercent=500
CraftingEnabled=False
CraftingExperiencePercent=300
CompanionEnabled=False
CompanionExperiencePercent=300
```

Po włączeniu PartyEnabled log startowy Party EXP ON. Jeżeli opcje są błędne, Party pozostaje OFF. Włączenie jednego lub kilku źródeł Progression tworzy wspólny bezpieczny snapshot; jeżeli aktywne źródło ma błędny rate, cały blok Progression pozostaje OFF i serwer loguje przyczynę. QuestEnabled wymaga prawidłowej tabeli EXP i MaxLevel 1–100. Nie testować na produkcji.

## Party EXP

| Aktywni | Pula bazowej nagrody | Na osobę z bazowego EXP 1000 |
| --- | ---: | ---: |
| 0 | 0 | 0 |
| 1 | ×1 | 1000 |
| 2 | ×1.8 | 900 |
| 3 | ×2.7 | 900 |
| 4 | ×3.6 | 900 |
| 5 | ×4.5 | 900 |
| 6 | ×5.4 | 900 |
| 8 | ×5.4 | 675 |

Każdy kwalifikowany gracz otrzymuje równy udział przed zastosowaniem stawek własnego levelu, kary za niski level moba, buffa i rebirth. Przykład dwóch aktywnych na lvl 35 i 65 przeciw mobowi lvl 65 (base 1000 po modyfikatorach mapy, brak rebirth i bonusów, MonsterExperience włączony): 900 ×12 = 10 800 oraz 900 ×5 = 4500. Pula nie rośnie powyżej sześciu uczestników; ośmiu dzieli 5400 na osiem, nie na sześć. Nowa ścieżka nie dolicza legacy 6% per member i bonusu kompletnego składu klas. Dla rebirth na nowej ścieżce usuwamy ExtraExperienceRate przez dzielenie przez (1 + ExtraExperienceRate), czyli przez faktyczny wcześniejszy mnożnik; istniejąca ścieżka solo/legacy bez zmian.

Warunki: żywy, obecny, ta sama mapa/instancja i grupa, w zasięgu 12 pól lub mniejszego MaxViewRange. Dodatkowo co najmniej jedno serwerowo potwierdzone zdarzenie PvE w ostatnich 30 sekundach: obrażenia dzikiemu mobowi (także pet właściciela, poison i zaakceptowana kontrola), faktyczne przyjęcie dodatnich obrażeń od moba lub ukończone wsparcie grupowego sojusznika, który sam był w walce PvE. Obsługiwane wsparcie: Heal, MassHeal, MagicResistance, Resilience, BloodLust, udane Resurrection. Przy zmianie mapy, grupy lub wyjściu z grupy stamp jest czyszczony. Self-heal, ruch, mining, puste ataki, wzajemne wsparcie bez PvE i PvP nie odświeżają stampu. Śmiertelny cios rejestruje aktywność przed synchronicznym rozliczeniem EXP.

To filtr aktywności, nie pełne wykrywanie botów. Znacznik dotyczy ostatniej aktywności PvE na mapie, a nie wkładu w każdy konkretny cel. Bufowanie lub przyjęcie obrażenia może kwalifikować gracza bez potwierdzenia ręcznego sterowania. Do testów w grze: inne czary wsparcia i możliwe nadużycia, zwłaszcza spam buffów, pet pozostawiony bez opieki, celowe podkładanie się mobom. Nie zmieniono listy odbiorców dropu ani zasad GroupLoot.

## Źródła progresji

- Quest ×2: wyłącznie bezpośrednia nagroda ItemEffect.Experience przy zweryfikowanym QuestComplete. Nie mnoży zwykłych itemów, lootu, gold ani EXP pozyskanego poza tym wywołaniem. Zastępuje stary globalny i osobisty rate dla tej ścieżki; zachowuje rebirth; bez monster-bandu i bez EXP broni. Wiele awansów i cap jak w 1A. Jeśli w bazie quest nagradza zwykłym przedmiotem do ręcznego użycia, nie jest on automatycznie skalowany; należy sprawdzić konfigurację questów.
- Skill ×5: bazowy poprawnie przyznany przyrost LevelMagic; zastępuje Stats[SkillRate], nie mnoży go drugi raz. Wymogi levelu i standardowe awanse bez zmian.
- Crafting ×3: po udanej próbie; nie wpływa na szansę sukcesu, materiały i ilość wyprodukowanych itemów. Zachowano pętlę poziomowania craftingu.
- Companion ×3: mnoży natywny przyrost z ticka i catch-up niższego Companiona, zamiast dodawać stary Stats[CompanionRate]. Nie zmieniono głodu, auto-feed, progów DB, zbierania, limitu czy liczby ticków.
- Guild ×2: odłożony do integracji osobnej gałęzi feature/guild-progression (GuildInfo.Progression.cs, HuntExperience). Nie mieszamy jej teraz z master.
- Hero: w kompletnych drzewach dostępnych gałęzi nie ma pliku zawierającego nazwę Hero; w rdzeniu master nie znaleziono systemu. Potrzebny właściwy branch, fork lub pliki rzeczywistej implementacji. Nie zmieniamy Companiona jako zamiennika Hero.

## Testy akceptacyjne

```powershell
dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj
dotnet build ServerLibrary/ServerLibrary.csproj
```

Testy konsolowe obejmują progi EXP 1A, pulę grup, granicę czasu 30 s, walidację, źródła progresji i overflow. Nie są uruchomione w środowisku roboczym bez SDK .NET 10.

- [ ] Wszystkie profile OFF: porównać party, quest, skill, crafting, Companion, zwykłe itemy EXP z 1A i master (z uwzględnieniem poprawki loadera tabeli).
- [ ] Party ON: 0/1/2/3/4/5/6/8 uprawnionych, sprawdzić bazę i realne punkty, razem z MonsterExperience OFF i ON. Zalogować różnych leveli, komplet klas, rebirth; nie kumulować starych bonusów.
- [ ] Cios zabijający ożywionego moba, poison i pet kill: właściciel kwalifikuje się przed naliczeniem. Tank, Heal, MassHeal, buff i wskrzeszenie kwalifikują się tylko w grupie po realnym PvE.
- [ ] AFK bez aktywności, samotne machanie bronią, mining, PvP, self-heal, wzajemne buffy bez walki, martwy, inna mapa, 13 pól, opuszczenie/dołączenie, 30.000 s/30.001 s: brak nieuzasadnionej nagrody. Jedno zdarzenie, jeden odbiorca, jeden przydział.
- [ ] Quest: 1000 → 2000, zwykły exp-item 1000 bez nowego x2, wybór reward, full bag, powtórne kliknięcie, gold/item nie zmieniony, kilka leveli i cap. 
- [ ] Skill z bazą 3 → 15, zgodne wymaganie lvl i cap, stare SkillRate nie zwiększa x5.
- [ ] Craft succes/fail: 10 → 30 tylko przy sukcesie, brak powielonych przedmiotów. Companion base tick 1 → 3, catch-up base 5 → 15, głód/awans bez regresji.
- [ ] Zła konfiguracja w każdym bloku, restart, moduł OFF, pozostałe poprawne moduły nadal działają. Telemetria i load test wielu grup.

## Następny etap

Testy build/gry na kopii DB; po pozytywnej weryfikacji drop i ekonomia na aktualnej strukturze DropInfo, Fortune i group loot, potem klasy/bossy. Hero wymaga wskazania rzeczywistego kodu.
