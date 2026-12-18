# EUR/USD — pauza nakon N5 v6

## Završni presjek 18.12.2026.

**Prikupljanje je pauzirano.** Rezervacija je istekla u 09:00 po Zagrebu. [Dnevni rezultati N5](N5_DATASET_READINESS.md) potvrđuju prolaz oba trening dana i pad validacije 16.12. s 93,23 % zdravih barova. Za završni uzorak pregledani su samo operativni prekidi i statistika pohrane. Nema novog kruga, odobrenja modela ni brokerskog testa. [Zapis provjera](evidence/fx-pause-final-2026-12-18.json) sadrži UTC vremena i kontrolne sažetke.

- Kolektor je radio i nakon 09:00. U 15:16 pokrenuto je zaustavljanje preko Ctrl+C nakon provjere procesa i postavljanja oznake `collection-recovery.disabled`. Windows zadatak ostaje registriran. Njegova skripta odgovara repozitoriju i prijavljuje `Disabled`. TWS je ostavljen pokrenut.
- Proces je izašao sam. Prekoračio je 30 s čekanja, a `MarketDataQualityService.StopAsync` prijavio je `TaskCanceledException` pri čekanju zaključavanja u `MarketDataQualityCheckpoints.cs:273`. Završna kontrolna točka kvalitete ostaje nepotvrđena. Posljednji izvještaj spremišta u 15:17:05 ima prazan red i nula grešaka. SQLite i Parquet slažu se za identifikatore i vremena zadnjeg para u 15:17:02.
- Provjereni su sažeci zadnje kontrolne točke manifesta, 222 delte i 464 pripadajuće Parquet datoteke. Zasebna provjera od 14:56:31 do kraja nalazi 23.170 parova i jedan bid bez para u 15:16:05, prije zahtjeva za gašenje. Tada počinje evidentirani prekid zbog zakašnjele ili neuspješne kontrolne točke kvalitete. To je izvan rezervacije. Uzrok nije dokazan. Nije izvršena korekcija podataka.
- **N3 ostaje otvoren.** U 503 izvještaja pohrane od ponoći do 09:00 nema prijavljenih pogrešaka pisanja. Najsporiji upis trajao je 22,929 s, od toga 22,857 s za manifest. Najdulje vrijeme od ulaska u red do trajnog zapisa bilo je 27,940 s.

Prije eventualnog nastavka zasebno dogovoriti opseg, provjeriti obnovu stanja kvalitete na izoliranoj kopiji i istražiti čekanje pri gašenju te nepotpuni par. Oznaku pauze u operativnom direktoriju ostaviti na mjestu. Pri nastavku provjeriti paper okruženje i `AnalysisOnly`, aktualna pravila, vezu, svježinu i usklađenost kotacija. Ranije rupe i granice v6 ostaju sačuvane.

## Polazište 15.12.2026.

**Dopuna 15.12. u 18:06.** [Drugi trening dan](evidence/n5-v6-day2-2026-12-15.json) prolazi s 480 minuta i 99,46 % zdravih barova. [Pravila za validaciju](evidence/n5-v6-validation-prep-2026-12-15.json) pokrivaju sutrašnji dnevni prozor. Očuvati i lokalne mape `TestResults/n5-v6-day2-20261215` i `TestResults/n5-validation-prep-20261215` izvan ranijeg popisa 26 datoteka.

**Odluka 15.12.2026.** Dovršiti tekuće prikupljanje i provjere koje su moguće do 18.12., evidentirati i negativne rezultate, zatim privremeno zaustaviti daljnji razvoj EUR/USD. Sljedeći razvojni prioritet je kripto u istom botu. Zadržati FX i dioničke funkcije. Ne pokretati novi krug N5, mijenjati rizik, naručivati pretplate ili slati naloge u sklopu ovog završetka.

Git polazište pripreme bilo je `89c4211` na `trading-bot-v2`. Provjereni kolektor koristio je raniji `c085d41` u načinu `AnalysisOnly`. Kod iz novijeg checkouta nije objavljen na kolektor.

## Što radi i gdje prestaju dokazi

| Područje | Provjereno | Preostalo |
| --- | --- | --- |
| [Prikupljanje](FOREX_COLLECTION.md) i [N1](N1_QUOTE_COVERAGE.md) | Paper TWS daje stvarne bid/ask kotacije. Kolektor uspoređuje L1 i tickove, bilježi prekide i sprema Parquet i operativni SQLite. | Prekide zadržati u dokazima. Minutne svijeće ne rekonstruiraju nedostajuće tickove. |
| [N2](N2_STREAMING_RESEARCH.md) i [N4](N4_TRADE_LIFECYCLE.md) | Postoji kontinuirana simulacija i lokalni testovi izvršenja, oporavka i obračuna s testnim brokerom. | Višednevni stvarni ulaz treba zasebnu provjeru. Potpuni zajednički portfolio replay iz točke 25 ostaje otvoren. |
| [N3](N3_COLLECTION_LATENCY.md) | Noćni puni checkpointi trajali su 24,36 i 18,94 s. | Tehnički dug. Zadržati pragove, provjere integriteta i provjeriti red tickova odvojeno od upisa. |
| [N5 v6](N5_DATASET_READINESS.md) | [14.12.](evidence/n5-v6-day1-2026-12-14.json) i [15.12.](evidence/n5-v6-day2-2026-12-15.json) prolaze s po 480 minuta, 99,70 % i 99,46 % zdravih barova. Validacija 16.12. ne prolazi. | Završni uzorak ostaje odvojen. Nisu potvrđeni kontinuirani skup i dovoljan broj vremenski valjanih ishoda. |
| [N6](N6_FEASIBILITY.md) | [Dvaput po scenariju](evidence/n6-training-feasibility-2026-12-15.json) na istih devet minuta treninga. Rezultati se poklapaju bez tolerancije. | Tehnički dokaz obuhvaća izlaz timerom. Nema dokaza profitabilnosti ni dovoljnog uzorka za ocjenu strategije. |
| N7–N9 i [FX-12](FX12_PAPER_PROTOCOL.md) | Pripremljeni su alati i protokol. | Nema prihvaćenog modela iz ovog kruga, svježeg testa njegovih odluka bez naloga ni potvrđenog IBKR paper ciklusa. Live ostaje isključen. |

**Zašto pauziramo.** Uz 500 simuliranih USD, polugu 1× i limit rizika od 5 USD po poziciji svih devet signala ispravno je odbijeno. U snimljenom standardnom profilu 20.000 EUR znači minimalnu količinu osnovne valute u nalogu. Nominalna vrijednost na tim kotacijama bila je 21.537,40–21.546,80 USD. Iz toga se ne može zaključiti da je 20.000 EUR potreban polog za sve račune ili za simulaciju. U kontrolnom scenariju s 50.000 virtualnih USD zatvorene su četiri pozicije timerom, pet signala preskočeno je zbog preklapanja, a neto rezultat bio je −39,31 USD. Tehnička izvedivost i ekonomska prednost ocjenjuju se odvojeno.

**Postavke za eventualni povratak.** EUR/USD koristi sredinu bid/ask za barove od 5 i 15 s, uzorke traži na 5 s i traži barem 26 uzastopnih barova. Timer u simulaciji je 60 s od prvog izvršenja. Usporedba s filtrom trenda posljednje dovršene petominutne svijeće ostaje prijedlog. Nije uključena u ovaj krug.

## Izvorni raspored provjera od 15.12.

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

- Lokalna SQLite kopija `C:\PrivateGit\aiTradingBot\data\fx-pause-20261218\trading-snapshot.db` (21.428.723.712 bajtova) napravljena je SQLite backup API-jem nakon zaustavljanja. Na kopiji su prošli `quick_check` i `foreign_key_check`. Broj naloga, izvršenja i trgovanja je nula. Sažetak SHA-256 nalazi se u završnom zapisu i datoteci `snapshot-check.json` među lokalnim izvještajima. Kopija je na istom disku i ne uključuje Parquet. Nije testirano ponovno pokretanje iz kopije.
- Završni lokalni izvještaji i izolirani dnevni skup za 16.12. nalaze se u `TestResults/n5-v6-validation-20261216-final` izvornog worktreeja. Svih 26 datoteka s ranijeg popisa ponovno je provjereno. Nisu ponovljene provjere sadržaja svake povijesne Parquet datoteke.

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

Slijedi K1 iz [plana za spot kripto](CRYPTO_PLAN.md), uz očuvanje funkcija za ETF i FX. Prvi cilj uključuje javne podatke BTC/USDC i lokalnu simulaciju sa 100 virtualnih USD. Za taj rad ne treba ponovno pokretati EUR/USD kolektor niti koristiti završni uzorak v6.
