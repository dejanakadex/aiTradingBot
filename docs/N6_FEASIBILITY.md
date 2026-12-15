# N6 — tehnička provjera izvedivosti EUR/USD

## Što smo provjerili 15.12.2026.

Primarni scenarij za izvedivost sada koristi **500 simuliranih USD**. Izvorna istraživačka konfiguracija sa 100 USD ostaje dokaz za prijašnja mjerenja. Referentni tehnički scenarij sa 50.000 simuliranih USD služi provjeri životnog ciklusa kada postojeća pravila dopuštaju veličinu. Ni jedan iznos nije zahtjev za uplatu. Postavke aktivnog kolektora, odobrenja i računi nisu mijenjani.

[Strojno čitljiv dokaz](evidence/n6-training-feasibility-2026-12-15.json) koristi postojeći zamrznuti početak treninga 14.12. od 09:00 do 09:09 Zagreb, 30.008 događaja odnosno 15.004 para bez duplikata. Nema prijavljenih prekida u tom uzorku. Povijest ima 18 opažanja pravila. Za svih devet odluka odabrano je opažanje od 14.12. u 00:11:15,0606854 UTC. Naknadno večernje opažanje nije korišteno za ranije odluke.

| Simulirani USD | Signali | Otvoreno / zatvoreno | Ishod | Dovršene labele / sve | Od toga za prihvaćene signale |
| ---: | ---: | ---: | --- | ---: | ---: |
| 500 | 9 | 0 / 0 | 9 odbijanja prije ulaza | 0 / 40 | 0 |
| 50.000 | 9 | 4 / 4 | 4 vremenska izlaza, 5 preskočenih zbog preklapanja | 24 / 40 | 8 |

**500 USD nije izvedivo u testiranom standardnom profilu.** Limit izloženosti je 500 USD, poluga 1×, rizik po nalogu 5 USD i dnevni limit gubitka 15 USD. Minimum od 20.000 EUR pomnožen s askom na devet odluka daje nominalnu vrijednost 21.537,40–21.546,80 USD. Već samo 10 pipova do stopa za tu količinu znači 20 USD prije troškova. Odbijanje je ispravan funkcionalni ishod. Nema realiziranog rezultata za taj scenarij. Pravila vrijede za ovaj snimljeni profil. Iz njih se ne zaključuje o dostupnosti drugih veličina ili drugih brokera.

**Kontrola potvrđuje simulirani tok od signala do zatvaranja timerom.** Količina u svakoj poziciji iznosi 20.000 EUR, uz hipotetski kapacitet po kotaciji, latenciju 500 ms, klizanje 0,2 pipa po strani i stvarni povijesni bid/ask. Bruto rezultat po simuliranim cijenama iznosi −19 USD, provizije 16 USD, sigurnosna rezerva 4,30905 USD i neto −39,30905 USD. Za iste četiri realizacije aritmetička osjetljivost `bruto − faktor × (bruto − neto)` daje −44,3863 USD pri 1,25×, −49,4636 USD pri 1,5× i −59,6181 USD pri 2×. Time se mijenjaju provizije i rezerva. Cijene, klizanje i putanja pozicija ostaju isti. Puna vremenska evaluacija i stres izvršenja još čekaju podatke.

Svaka se labela simulira zasebno. U 24 dovršene ulaze i hipotetske labele blokiranih kandidata. Osam prihvaćenih signala ima dovršenu labelu. Kontinuirana simulacija portfelja primjenjuje zabranu preklapanja pa stvarno zatvara četiri virtualne pozicije. Nema dokaza o SL/TP na ovom uzorku, brokerskom izvršenju, profitabilnosti ni spremnosti za N7. Devet minuta nije prihvat cijelog dana. Minimum za trening je 100, za validaciju 30 i za završni test 50 primjera.

## Ponovljiva naredba

Iz korijena repozitorija, nakon Release builda. Svako pokretanje zahtijeva novi izlazni direktorij izvan zamrznutog skupa. Naredba ne prihvaća `--db`. Stvara novu `research.db` i `report.json`. Izvorni JSON određuje strategiju, povijest pravila i troškove. Parametar `--equity-usd` mijenja samo kapital i standardne proračunske limite u memoriji na jednak način kao `fx-prepare`. Prilagođene limite odbija. Ne spaja postavke iz okoline.

```powershell
$sample = "$PWD/TestResults/n5-morning-20261214"
$parent = "$PWD/TestResults/n6-$([guid]::NewGuid().ToString('N'))"
foreach ($budget in 500,50000) {
    foreach ($attempt in 1,2) {
        dotnet TradingBot.ModelOps/bin/Release/net10.0/TradingBot.ModelOps.dll fx-feasibility --config "$PWD/TestResults/n5-evening-20261214/research-v6-100.json" --equity-usd $budget --dataset "$sample/quotes" --plan "$PWD/docs/evidence/n5-reserved-splits-v6-2026-12-09.json" --coverage "$sample/coverage.json" --from 2026-12-14T08:00:00Z --to 2026-12-14T08:09:00Z --output-dir "$parent/$budget-$attempt"
        if ($LASTEXITCODE -ne 0) { throw 'FX feasibility failed' }
    }
}
```

Izvorni podaci su lokalni i nisu u Gitu. Koristiti samo zamrznut trening uzorak. Uz izvedeni skup navesti pripadajući `coverage.json`. Provjerava se eksplicitna rezervacija, pokrivenost točnog raspona, manifest bez validacije i završnog skupa te postojeća verifikacija u `RunForexResearchAsync`. Gornji presjek je jedan .NET tick prije isključivog kraja zbog uključivog trenutka primitka i zaključivanja svijeća. Odluke tehničke simulacije mogu biti u rubnom intervalu. U zaseban broj dopuštenih labela ulaze samo dovršene, uz provjeru stvarnog izlaza i punog prozora promatranja prema `ContainsLabel` i rezerviranom odmaku. Naredba ne mijenja pravila generičkog CLI-ja za evaluaciju ili trening.

U ponavljanjima su svi podaci izvještaja osim identifikatora pokretanja identični. Uspoređeni su i `ResultsJson`, uređeni signali te identitet, status, vrijeme, neto rezultat i ulazni hash labela, uz nultu toleranciju. Sve četiri istraživačke baze imaju nula naloga, brokerskih izvršenja i modela. Izlazni kod 0 označava dovršen pokus, čak i kad su svi signali odbijeni.

## Daljnji rad

- N5 v6 ostaje otvoren. Provjeriti drugi dan i validaciju, obnavljati pravila prije isteka i sačuvati odvojeni završni uzorak. Prije njegove upotrebe vezati odabrani plan uz evaluaciju i trening. U slučaju nedovoljnih labela zabilježiti odbijanje.
- N6 još treba dulji reprezentativni replay, unaprijed ograničene varijante, stres troškova i kašnjenja, drawdown i neovisnu procjenu. Provjeriti izvedivost manjeg nominala samo uz dokumentirana pravila i realistične troškove. Ne smanjivati minimum u postojećem profilu.
- EUR/USD trenutno gradi midpoint barove od 5 i 15 sekundi. Detektor i replay koriste 5 sekundi i najmanje 26 uzastopnih barova. Planirani izlaz timerom je 60 sekundi od prvog izvršenja. Mogući zaseban pokus je filtriranje 5-sekundnih signala trendom zadnje dovršene 5-minutne svijeće. Usporediti s istim signalima bez filtra, uz izričite granice dostupnosti i warmup. FX podrška za 300 sekundi nije uključena. Sadašnja validacija dopušta 1, 5 ili 15 sekundi. Postojeće dioničke strategije ostaju nepromijenjene.
