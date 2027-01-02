# Zircona Mid/High Rate — etapy 0–1A (01.01.2027)

Baza: master f60f4a1f82803bf7653f996f445510b150355ae7.
Projekt: [Plan serwera Mid/High Rate](https://chatgpt.com/space/page_1ccbe629727c8191a7b9702d9e814c85).

## Etap 0: mapa kodu i ryzyka

- `ServerLibrary/Envir/Config.cs`: [Players] MaxLevel ma domyślnie 10; [Rates] ExperienceRate/DropRate/GoldRate są bonusami procentowymi (0 = x1); SkillRate jest stosowany jako bezpośredni mnożnik przez LevelMagic; CompanionRate trafia do statystyk. Nie wpisywać 20, żeby uzyskać x20 EXP.
- `ServerLibrary/Models/MonsterObject.cs` YieldReward: wywołuje GainExperience po rozliczeniu mapy, growth, bonusu składu party i podziału wg leveli. Aktualny udział grupowy: zasięg Config.MaxViewRange, 6% za członka przy grupie >1, dodatkowy bonus kompletnego składu klas. Brak dowodu na filtr aktywności 30 s. Nie zmieniono party w 1A.
- `PlayerObject.cs` GainExperience: mnoży bonus osobisty i bazowy, uwzględnia rebirth i przyznaje EXP broni od już zwiększonego EXP. Stary kod robi najwyżej jeden awans na nagrodę.
- `SEnvir.cs` LoadExperienceList: odczyt Config/ExperienceList.txt miał odwrócone rozgałęzienie Add/index; poprawione. Błąd mógł fałszować wyniki levelowania. Dane własnej tabeli mogą teraz faktycznie zacząć obowiązywać, także przy wyłączonym profilu; wymagane sprawdzenie CAŁEJ tabeli przed użyciem, backup pliku i test na kopii DB. Nie edytowano pliku na żywym serwerze.
- `MonsterObject.cs` Drop: osobne prawdopodobieństwo dla golda, przy przedmiotach szansa ~1/Chance modyfikowana przez rate i liczbę graczy; Fortune i DropGroup mają osobne rozliczenie. Kategorie drop wymagają uwzględnienia Fortune, part-only, eventów i trybu group loot. `LibraryCore/SystemModels/DropInfo.cs` i ItemInfo.cs/MonsterInfo.cs/MapInfo.cs opisują dane; nie ma tutaj zrzutu rzeczywistych tabel broni, map/spawnów i dropu z serwera.
- Hero: w odczytanym drzewie master oraz rdzeniach PlayerObject, CharacterInfo i MonsterObject nie znaleziono systemu Hero. Companion i Taoist summon to nie Hero. Należy ustalić gałąź lub źródło kodu rzeczywistego Hero przed poprawką; nie tworzyć fikcyjnej mechaniki. Obliczenie catch-up z planu zostaje do integracji po identyfikacji.
- `ServerLibrary/Models/Magics/Assassin/Massacre.cs`: obecnie efekt bierze overkill i uderza sąsiednie potwory w promieniu 1 (bez bossów), z opóźnieniem 600 ms. Zgłoszenie całej mapy może oznaczać wyzwalanie łańcuchowe kolejnych zabójstw; nie zwiększać promienia do 3 przed odtworzeniem. 
- `ServerLibrary/Models/Monsters/InfernalSoldier.cs`: AI Infernal, nie wyłącznie statystyki przywołania. Najpierw potwierdzić ścieżkę przywołania, właściciela, HP/AC/MR, śmierć i CD. Nie osłabiać wszystkich petów.
- Do sprawdzenia na testowej bazie: LL, bazowe EXP/h, gold/h i DPS, spawn/loot, dostępność questów, statystyki itemów. Bez bazy i działającego buildu te pomiary są otwarte.

## 1A: mechanizm monster EXP, domyślnie OFF

Nowa konfiguracja **MidHighRate.ini**, obok Server.ini (ConfigReader automatycznie odczytuje klasy posiadające ConfigPath z tej samej assembly). Oddzielny plik celowo nie zmienia struktury istniejącego INI. Na testowej kopii najpierw użyć domyślnej tabeli EXP albo przejrzeć własny Config/ExperienceList.txt; w Server.ini [Players] ustawić MaxLevel=100 dopiero po potwierdzeniu dostępności progów. Nie używać na produkcji przed testami.

```ini
[MonsterExperience]
Enabled=False
TraceRewards=False
Exp1To20Percent=2000
Exp21To40Percent=1200
Exp41To55Percent=800
Exp56To65Percent=500
Exp66To75Percent=300
Exp76To85Percent=200
Exp86PlusPercent=150
PersonalBonusCapPercent=50
WeaponExperiencePercent=300
```

2000 = x20, 150 = x1.5. Zmiany po pełnym restarcie środowiska; po poprawnej walidacji log [MidHighRate] ... ON. Invalid config pozostawia profil OFF. Włączenie Enabled=True wyłącznie na kopii testowej. TraceRewards=True tylko na krótki pomiar; loguje wejście, poziomy, rate, karę, bonus, rebirth i nagrodę.

- Działa tylko dla dwóch miejsc przekazania monster EXP w YieldReward. Questy, przedmioty dające EXP, drop, gold, statystyki klas, Hero, Companion i party share pozostają bez zmian. Nie dodano jeszcze aktywności party i nowych mnożników party.
- Rate jest liczony wg levelu odbiorcy sprzed nagrody; bonus osobisty ograniczony do -100%..+50% (domyślnie); pomijamy cały stary BaseExperienceRate na tej ścieżce, więc ExperienceRate z Server.ini nie będzie mnożone ponownie. Modyfikatory mapy/growth i podział party istnieją już w wejściowej puli, poza capem osobistym. Rebirth pozostaje x0.5 za każdy rebirth.
- Różnica levelu gracz - mob: <=10 x1, 11..20 x0.5, 21+ x0.1. Wyższy mob bez dodatkowego bonusu.
- Weapon EXP z tego samego udziału po karze i rebirth, niezależne x3 bazowego share/10. Zachowano właściwe wymagania broni i istniejące flagi ulepszenia; dotyczy tylko zabójstw mobów. Limit poziomu postaci nie blokuje EXP broni/HuntGold.
- Przy włączonym profilu można przejść kilka poziomów jedną nagrodą; rate nie jest liczony powtórnie. Po osiągnięciu limitu nadwyżka nowej nagrody zostaje odrzucona. Postać już na limicie nie otrzymuje nowego monster EXP; wcześniej zapisanej nadwyżki nie usuwamy. Legacy GainExperience nadal działa jak przedtem, gdy profil wyłączony (poza niezależną poprawką loadera tabeli).
- Przykład: level 35, mob 35, udział 1000, brak bonusu: 12000 EXP, 300 weapon EXP. Z +200% osobistego bonusu 18000 EXP, weapon 300. Oryginalny udział party jest wejściem, nie dodatkowym mnożnikiem.

## Testy

```powershell
dotnet run --project Tests/MidHighRateChecks/MidHighRateChecks.csproj
dotnet build ServerLibrary/ServerLibrary.csproj
```

Test konsolowy bez dodatkowych pakietów sprawdza progi, kary, rebirth, bonus, weapon rate i odrzucanie niepoprawnej konfiguracji. Wykonać na SDK .NET 10. W środowisku roboczym brak SDK; tych komend NIE potwierdzono.

Testy w grze (do wykonania):
1. Backup kopii DB/Server.ini/ExperienceList.txt; zbudować serwer i zgodnego klienta. Profil OFF: porównać raw EXP, drop, quest i broń do master; zweryfikować własną tabelę EXP, ponieważ naprawiono loader.
2. Włączyć profil i trace. Wyczytać log startu; level 20/21, 40/41, 55/56, 65/66, 75/76, 85/86. Potwierdzić x20/x12/x8/x5/x3/x2/x1.5.
3. Ustawić powtarzalnego moba, test różnic 10/11/20/21. Bonus 0, +50, +200. Przetestować solo, party oraz rebirth.
4. Przejść kilka leveli jedną nagrodą, potwierdzić state klienta, EXP i limit 100 (bez zapisywania nadwyżki), relog, restart, próba zdobycia EXP na max level. Ekwipunek, HuntGold i quest przy okazji.
5. Ustawić zły rate (np. 0), sprawdzić log INVALID CONFIG i legacy. Przywrócić Enabled=False i zrestartować.
6. Zmierzyć rzeczywistą medianę EXP/h dla 4 klas, dopiero wtedy skorygować rate i tabelę levelowania.

## Kolejne etapy (niezaimplementowane)

1B: ustalenie i wdrożenie party activity, puli EXP, quest EXP oraz pozostałych rate (skill/crafting/companion/guild); osobny audyt event/buff i UI stawki. 
2: Hero EXP po wskazaniu rzeczywistej gałęzi/implementacji.
3: kategorie drop i ekonomia, audit ItemInfo/DropInfo na kopii DB, targetowe loot bossów.
4: klasowe korekty PvE/PvP, Infernal i Massacre (najpierw łańcuch proców), testy, żadnego globalnego nerfu.
5: boss AI/pathing, loot i testy LL. 
6: integracja pozostałych feature branches pojedynczo, nie wszystko na raz.

Gałąź feature/mid-high-rates jest do przeglądu i testów; nie merge'ować na master przed kompilacją i akceptacją. Brak zmian na serwerze i w bazie.

## Aktualizacja etapu 1B

[Party EXP i źródła progresji — nowe opcje i testy](MID_HIGH_RATE_STAGE_1B.md). Powyższy opis etapu 1A pozostaje historyczny: 1B dodaje niezależne przełączniki Party, Quest, Skill, Crafting i Companion. Guild/Hero oraz drop nadal oczekują.

## Aktualizacja etapu 3A

[Advanced Drop i Gold — kategorie, konfiguracja, Fortune, testy](MID_HIGH_RATE_STAGE_3A.md). Domyślne stawki ×3/×1.5/×2/×1.5 oraz gold ×2, domyślnie OFF. Hero/Guild i audyt tabel lootu nadal otwarte.

## Aktualizacja etapu 4A

[Massacre i opcjonalny Skill Damage Manager](MID_HIGH_RATE_STAGE_4A.md). Domyślnie OFF, wszystkie początkowe stawki 100:100. Na życzenie właściciela odłożono balans przedmiotów i petów; kod wymaga kompilacji i testów.

## Aktualizacja etapu 4B

[Equipment Forge — osobna ranga +0…+10, pity, koszty i NPC](MID_HIGH_RATE_EQUIPMENT_FORGE.md). Domyślnie OFF i gold-only; brak zmian w realnej DB, wymagany test migracji nowych pól UserItem.

### Stage 4C — Equipment Forge hotkey and typed rune slots
See [Equipment Forge window and runes](MID_HIGH_RATE_FORGE_WINDOW_RUNES.md). Separate test flags; no pet or base item changes. Code implementation awaiting matched client/server build, migration and playtest.

### Stage 5A — Boss System pilot
See [Boss System](MID_HIGH_RATE_BOSS_SYSTEM.md) for explicit boss/map tier rules, two HP phase warnings, optional bounded pursuit recovery and one optional bonus material roll per real death. All switches default OFF, no DB edits, no pet or base item changes. Requires a .NET 10 build and playtest before enabling.


### Stage 5B — Boss encounter mechanics
See [Boss encounter mechanics](MID_HIGH_RATE_BOSS_MECHANICS.md). Optional ground strikes, damage barrier and temporary reward-free guardians; exact opt-in boss/map profiles; default OFF. Requires 5A and a matched test build. No changes to existing pets or base item stats.


### WC1 — Daily Hunt Contracts
See [Daily Hunt Contracts](MID_HIGH_RATE_HUNT_CONTRACTS.md). Optional NPC-based rotating natural-monster hunts by level, one contract per account/UTC day, persisted character-bound progress and one fixed Gold reward. OFF by default; no new item templates or changes to existing loot/pets. DB-copy migration, editor setup and gameplay tests required.


### WC2 / DL1 — hotkey panels and DeLevel
See [Progression panels and DeLevel](MID_HIGH_RATE_DELEVEL.md). Shift+H Hunt Contracts + Shift+Y DeLevel (rebindable, collision-aware); shared server contracts logic, positive EXP lock, guarded paid reduction, recovery history. Both modules OFF by default via their own flags. Requires matched builds, DB-copy migration and test. No pet or item base changes.

## M1 — Mastery Specializations

Optional level-60 system, Shift+M with rebind, 5 branches / rank 5 / budget 10, qualified hunting credits and 72h reset. Separate direct PvE/boss/PvP power, incoming natural-monster mitigation and character-only EXP modifiers. Default OFF; no pet/item template changes. [Configuration and acceptance tests](MID_HIGH_RATE_MASTERY.md).

## A1 — native Milestone extension

Reuses the existing J / Milestones title and one-time rewards. Add Shift+A (rebind), class-filtered summary/score, rewards-ready filter and five optional event counters for Hunt/Forge/Mastery/DeLevel/natural boss kills. No parallel reward system or automatic DB records. [Starter catalog, settings and tests](MID_HIGH_RATE_ACHIEVEMENTS.md).

### W1 — Weekly Challenges

Independent weekly rotation (Shift+W), one character per account, normal mobs, bosses and distinct active days. Fixed Gold and completion bonus, optional OFF. [Configuration and tests](MID_HIGH_RATE_WEEKLY_CHALLENGES.md).

### TH1 — Treasure Hunt

Optional daily exploration (Shift+T), existing MapRegion checkpoints on distinct world maps, five rarity tiers and account hunter XP 1–20. Configurable Gold/XP and site clues, default OFF. [Configuration and tests](MID_HIGH_RATE_TREASURE_HUNT.md).

### MM1 — Monster Mutations

Optional natural world-spawn mutations, configurable chance, five individual mechanics and server-validated EXP/Gold bonus; read-only Shift+V guide. Explicit base AI 0 map/monster pairs, default OFF, no DB fields. [Configuration and tests](MID_HIGH_RATE_MONSTER_MUTATIONS.md).

### WP1 — World Progress

Optional account-wide weekly world goal, Shift+P, four community stages and personal Gold claim requirements. No party multiplication, daily/weekly caps, UTC resets, account-contribution-backed aggregate. Default OFF. [Configuration and tests](MID_HIGH_RATE_WORLD_PROGRESS.md).

### WE1 — World Events

Optional scheduled three-wave world invasion on explicitly configured ordinary map Area regions, Shift+E, account contribution tiers and Gold reward after victory. Default OFF; no native respawn or base item/pet changes; active event is cancelled on restart. [Configuration and tests](MID_HIGH_RATE_WORLD_EVENTS.md).
