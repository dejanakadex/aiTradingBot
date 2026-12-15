# EUR/USD — priprema za pauzu nakon N5 v6

**Dopuna 15.12. u 18:06.** [Drugi trening dan](evidence/n5-v6-day2-2026-12-15.json) prolazi s 480 minuta i 99,46 % zdravih barova. [Pravila za validaciju](evidence/n5-v6-validation-prep-2026-12-15.json) pokrivaju sutrašnji dnevni prozor. Očuvati i lokalne mape `TestResults/n5-v6-day2-20261215` i `TestResults/n5-validation-prep-20261215` izvan ranijeg popisa 26 datoteka.

**Odluka 15.12.2026.** Dovršiti tekuće prikupljanje i provjere koje su moguće do 18.12., evidentirati i negativne rezultate, zatim privremeno zaustaviti daljnji razvoj EUR/USD. Sljedeći razvojni prioritet je kripto u istom botu. Zadržati FX i dioničke funkcije. Ne pokretati novi krug N5, mijenjati rizik, naručivati pretplate ili slati naloge u sklopu ovog završetka.

Ovo je priprema za pauzu. Završni presjek slijedi nakon **18.12. u 09:00 po Zagrebu**. Aktivni kolektor dotad ostaje u načinu `AnalysisOnly`. Git polazište je `89c4211` na `trading-bot-v2`. Provjereni kolektor koristi raniji `c085d41`. Kod iz novijeg checkouta nije objavljen na kolektor.

## Što radi i gdje prestaju dokazi

| Područje | Provjereno | Preostalo |
| --- | --- | --- |
| [Prikupljanje](FOREX_COLLECTION.md) i [N1](N1_QUOTE_COVERAGE.md) | Paper TWS daje stvarne bid/ask kotacije. Kolektor uspoređuje L1 i tickove, bilježi prekide i sprema Parquet i operativni SQLite. | Prekide zadržati u dokazima. Minutne svijeće ne rekonstruiraju nedostajuće tickove. |
| [N2](N2_STREAMING_RESEARCH.md) i [N4](N4_TRADE_LIFECYCLE.md) | Postoji kontinuirana simulacija i lokalni testovi izvršenja, oporavka i obračuna s testnim brokerom. | Višednevni stvarni ulaz treba zasebnu provjeru. Potpuni zajednički portfolio replay iz točke 25 ostaje otvoren. |
| [N3](N3_COLLECTION_LATENCY.md) | Noćni puni checkpointi trajali su 24,36 i 18,94 s. | Tehnički dug. Zadržati pragove, provjere integriteta i provjeriti red tickova odvojeno od upisa. |
| [N5 v6](N5_DATASET_READINESS.md) | [14.12.](evidence/n5-v6-day1-2026-12-14.json) i [15.12.](evidence/n5-v6-day2-2026-12-15.json) prolaze s po 480 minuta, 99,70 % i 99,46 % zdravih barova. | Validacija, odvojeni završni uzorak, kontinuirani skup i dovoljan broj vremenski valjanih ishoda. |
| [N6](N6_FEASIBILITY.md) | [Dvaput po scenariju](evidence/n6-training-feasibility-2026-12-15.json) na istih devet minuta treninga. Rezultati se poklapaju bez tolerancije. | Tehnički dokaz obuhvaća izlaz timerom. Nema dokaza profitabilnosti ni dovoljnog uzorka za ocjenu strategije. |
| N7–N9 i [FX-12](FX12_PAPER_PROTOCOL.md) | Pripremljeni su alati i protokol. | Nema prihvaćenog modela iz ovog kruga, svježeg testa njegovih odluka bez naloga ni potvrđenog IBKR paper ciklusa. Live ostaje isključen. |

**Zašto pauziramo.** Uz 500 simuliranih USD, polugu 1× i limit rizika od 5 USD po poziciji svih devet signala ispravno je odbijeno. U snimljenom standardnom profilu 20.000 EUR znači minimalnu količinu osnovne valute u nalogu. Nominalna vrijednost na tim kotacijama bila je 21.537,40–21.546,80 USD. Iz toga se ne može zaključiti da je 20.000 EUR potreban polog za sve račune ili za simulaciju. U kontrolnom scenariju s 50.000 virtualnih USD zatvorene su četiri pozicije timerom, pet signala preskočeno je zbog preklapanja, a neto rezultat bio je −39,31 USD. Tehnička izvedivost i ekonomska prednost ocjenjuju se odvojeno.

**Postavke za eventualni povratak.** EUR/USD koristi sredinu bid/ask za barove od 5 i 15 s, uzorke traži na 5 s i traži barem 26 uzastopnih barova. Timer u simulaciji je 60 s od prvog izvršenja. Usporedba s filtrom trenda posljednje dovršene petominutne svijeće ostaje prijedlog. Nije uključena u ovaj krug.

## Raspored i preostale provjere

Sve su satnice lokalne za Zagreb. [Izvorna rezervacija v6](evidence/n5-reserved-splits-v6-2026-12-09.json) je mjerodavna za UTC granice i zaštitni razmak od 120 s. Dnevna provjera 09–17 pokriva samo dio rezerviranog razdoblja.

| Kada | Što evidentirati |
| --- | --- |
| 15.12. u 12:06 | Privremeno Healthy. Od 09:00 nema evidentiranog prekida. 186 izvještaja bilježi 2.217 barova od 5 s. Na posljednjih deset provjerenih delta odgovara SHA-256 za 21 datoteku. Ovo nije prihvat cijelog dana. |
| 15.12. poslije 17:00 | Završeno. Uspoređeni su izvorni i izvedeni skup, izuzeća, značajke, prekidi i pravila. Dodano 19. opažanje. |
| 16.12. | Provjeriti pokrivenost validacije, zadržati izvorne pragove i evidentirati noćne prekide. Obnoviti pravila oko 17:00, prije isteka u 18:01:07. Provjera kvalitete nije evaluacija modela. |
| 17.12. | Sačuvati odvojeni završni ulaz. Ne otkrivati ishode radi izbora strategije ili praga. Provjeriti da pravila pokrivaju i preostalu noć do kraja rezervacije. |
| 18.12. nakon 09:00 | Zaključiti razdoblje, potvrditi zadnji upis i zabilježiti stanje svakog kriterija. Ako izbor modela ili vremensko razdvajanje nisu spremni, ostaviti završni skup netaknut. Zapisati neprovedene provjere i pauzirati FX bez automatskog novog kruga. |

Za trening i validaciju slijediti [N5 postupak](N5_DATASET_READINESS.md). Svaki dan mora imati najmanje 360 upotrebljivih minuta i 95 % zdravih finalnih 5-sekundnih barova. Dodatno provjeriti pravila, prekide i izuzeća. Prije evaluacije provjeriti stvarne završetke labela i minimume 100/30/50. `check_n5_session.py` služi samo dnevnim izvještajima prije završnog skupa, a `fx-feasibility` samo treningu. Generičke naredbe za replay i trening ne štite rezervaciju automatski.

**Na dan pauze** odvojeno zabilježiti status prikupljanja, strategije, simulacije i brokerske provjere. Ako se kolektor gasi, prvo provjeriti identitet procesa i spriječiti automatsko ponovno pokretanje. [Watchdog](../scripts/watch-forex-collection.ps1) prepoznaje oznaku `collection-recovery.disabled` u direktoriju kolektora. Sama oznaka ne zaustavlja aktivni proces. Nakon urednog zaustavljanja potvrditi pražnjenje reda, zadnji manifest i da se proces nije vratio. Ništa od toga nije promijenjeno 15.12.

## Što sačuvati

- Operativni direktorij `C:\PrivateGit\aiTradingBot\data\eurusd-collection` uključuje `trading.db`, podatke `datasets`, manifest, dnevnik metapodataka i logove. Za arhivu koristiti konzistentnu kopiju SQLitea i provjeriti mogućnost čitanja. Sam Git ne sadrži podatke.
- Lokalne rezultate sačuvati prije eventualnog uklanjanja worktreeja `C:\Users\Dorinet\.codex\worktrees\dd5e\aiTradingBot`. Ključne mape su `TestResults/n5-opening-20261214`, `n5-morning-20261214`, `n5-evening-20261214`, `n5-v6-day1-20261214` i `n6-20261215` te kasnije sesije. Čuvati cijela stabla kotacija, odgovarajuća pravila, pokrivenost, izvještaje i istraživačke baze. Paziti na slobodan prostor.
- [Kontrolni popis od 15.12.](evidence/fx-pause-inputs-2026-12-15.json) sadrži SHA-256 za 26 lokalnih datoteka. Uključuje manifeste, ne svaki Parquet. Ne obuhvaća aktivnu bazu ni buduće sesije. Ovo je popis za provjeru, ne sigurnosna kopija. Završne artefakte pohraniti odvojeno. U Git ne dodavati baze, tržišne podatke, osobne postavke ili tajne.

Provjera popisa iz korijena izvornog worktreeja ili njegove kopije s lokalnim rezultatima

```powershell
$inventory = Get-Content -Raw -LiteralPath 'docs/evidence/fx-pause-inputs-2026-12-15.json' | ConvertFrom-Json
foreach ($item in $inventory.files) {
    $file = Get-Item -LiteralPath $item.path -ErrorAction Stop
    if ($file.Length -ne $item.bytes -or (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne $item.sha256) {
        throw "Ne odgovara datoteka $($item.path)"
    }
}
Write-Output "Provjereno datoteka $($inventory.files.Count)"
```

## Nakon FX pauze

Za kripto zadržati postojeći .NET, Blazor, SQLite, Parquet, indikatore, replay, risk, odabir signala i upravljanje pozicijama. Prije integracije odabrati mjenjačnicu i provjeriti dostupnost tržišnih podataka i testnog okruženja. Za prvi instrument zasebno definirati raspored 24/7, preciznost cijene i količine, minimalnu vrijednost naloga, naknade, ograničenja API-ja i ponašanje nakon prekida. Prvo dokazati prikupljanje i ponovljiv replay. Nisu odabrani mjenjačnica, par, model ni način izvršenja. ETF razvoj ostaje sačuvan.
