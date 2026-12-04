# Ancient Relic System — uruchomienie testowe

## 1. Przygotowanie
- Pobierz gałąź feature/ancient-relic-system, nie master.
- Zrób kopię bazy systemowej i bazy graczy. Użyj osobnego środowiska testowego.
- Zbuduj Server i Client z tej samej rewizji, konfiguracja Release, .NET 10. Użyj istniejącej konfiguracji zależności Zircona (w tym DevExpress).
- Nie mieszaj starego klienta z nowym serwerem: dodanie pakietów zmienia numerację protokołu.
- Kompilacja CI nie zastępuje testu uruchomienia gry.

## 2. Konfiguracja
1. Otwórz Server.exe, pozostaw serwer zatrzymany.
2. Otwórz Ancient Relic Manager.
3. Kliknij Create missing class presets.
4. Wybierz artefakt właściwy dla klasy postaci testowej.
5. Ustaw Enabled, Minimum character level = 1, Monster unlock = 10000 (100%), Boss unlock = 10000.
6. Do szybkiego testu ustaw EXP per monster = 1000000, EXP rate = 100.
7. Dla każdej ewolucji wybierz materiał z Item Info i ilość albo ustaw ilość na 0 dla testu bez materiałów.
8. Kliknij Apply and Save. Uruchom serwer.
9. Zaloguj się zgodnym klientem, zabij potwora przyznającego zwykłe EXP i otwórz Ctrl+Shift+R.

Wartości powyżej służą wyłącznie do testów. Przed produkcją zmniejsz szanse i EXP. Domyślne presety są wyłączone, szansa odkrycia wynosi zero.

## 3. Lista testów ręcznych
- [ ] Pierwszy artefakt zostaje odblokowany i aktywowany.
- [ ] Kolejne zabójstwa zwiększają EXP, bez tworzenia duplikatów.
- [ ] Awans aktualizuje HP, a okno odświeża się co około 3 sekundy.
- [ ] Relog i restart serwera zachowują poziom, EXP, talenty, aktywację i ewolucję.
- [ ] Party: żywi gracze w zasięgu dostają nagrodę, martwi i odlegli nie.
- [ ] Pet Taoisty zabijający potwora daje właścicielowi należny EXP.
- [ ] Talenty: maksymalnie 5 rang na gałąź, 10 punktów ogółem przy poziomie 50.
- [ ] Ewolucja bez odpowiedniej liczby materiałów nie pobiera żadnego przedmiotu.
- [ ] Ewolucja pobiera dokładną ilość z kilku stosów, omija zablokowane przedmioty.
- [ ] Powtórzone żądanie ewolucji nie pobiera materiałów drugi raz.
- [ ] PvP: brak efektów klasowych PvE, limit bonusu obrażeń 5%.
- [ ] PvE: limit bonusu bezpośrednich obrażeń 30%.
- [ ] Warrior: Dragon Fury; Wizard: Arcane Explosion; Taoist: Soul Blessing; Assassin: Shadow Strike.
- [ ] Wyłączony artefakt nie daje bonusu ani EXP po restarcie.
- [ ] Usunięcie postaci nie pozostawia osieroconych danych artefaktów.
- [ ] Powrót do poprzedniego wydania wyłącznie z odpowiednią kopią bazy.

## 4. Jednostki
100 punktów bazowych = 1%. 10000 = 100%. EXP rate 100 = zwykłe tempo.
Zdolności klasowe są pasywne, nie mają osobnych animacji ani aktywnych przycisków.

Nie wdrażaj produkcyjnie przed przejściem testów ręcznych i aktualnej kompilacji.
