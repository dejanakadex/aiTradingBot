# Automatska provjera FX cijena

## Razlog i opseg

Dana 2.12.2026. EUR/USD `BidAsk` callbackovi sadržavali su pozitivne cijene blizu nule, dok su odvojeni minutni MIDPOINT barovi bili oko 1,08. Provjera pozitivnosti i pravilnog spreada nije dovoljna. Ova nadogradnja otkriva neslaganje prije objave kotacije u pipeline, SQLite quality stanje, Parquet i kratke agregate. Ne prepravlja cijene i ne uvodi fiksni EUR/USD cjenovni prag. SPY/stock pretplate ostaju nepromijenjene.

Za svaki FX instrument stvarni adapter uz `reqTickByTickData(BidAsk)` otvara zasebnu `reqMktData` L1 pretplatu **istog ugovora**. Bid se uspoređuje s bidom, ask s askom. L1 mora potvrditi real-time tip 1; frozen/delayed nije dovoljan. Zasebni request ID-jevi i stanje sprječavaju miješanje instrumenata ili prethodnih pretplata.

To su dva API toka istog brokera, **ne dva neovisna pružatelja cijena**. Podudarna pogrešna cijena u oba toka i dalje može proći. Uzrok ranije greške u TWS-u, prijenosu ili SDK-u nije dokazan; zaštita nije dokaz popravka tog vanjskog uzroka. Povijesni audit i usporedba s minute history ostaju potrebni.

## Pravila

`MarketDataCollection:ForexFeedConsistency` vrijedi za svaki IBKR FX tick stream, bez opcije isključivanja:

| Postavka | Zadano | Značenje |
| --- | --- | --- |
| `MaximumDeviationBps` | 5 | Najveće relativno odstupanje svake strane od njezine L1 reference (0,05%). Sanity provjera, ne kriterij profita ili spread. |
| `ReferenceMaximumAgeSeconds` | 5 | Maksimalna lokalna starost svake strane reference. |
| `RequiredConsecutiveMatches` | 5 | Najmanje toliko uzastopnih podudarnih opažanja. |
| `MinimumObservationSeconds` | 2 | Ta opažanja moraju obuhvatiti barem dvije sekunde. |
| `StartupTimeoutSeconds` | 15 | Dolazni tickovi bez uporabljive reference nakon ove granice prekidaju pokušaj. |

Vremenske granice provjere koriste monotoni sat, pa Windows resync ne produljuje valjanost. L1 size update osvježava već poznatu cijenu svoje strane; ne stvara nedostajuću cijenu. Početno čekanje i potvrđivanje ne objavljuju tickove. Ako nema nikakvih tickova, postojeći heartbeat timeout ostaje krajnja zaštita prikupljanja; UI i novi ulazi ranije prepoznaju zastarjelu potvrdu.

**L1 šalje promjene, ne periodički heartbeat.** Prvi stvarni test u 00:06 Zagreb 3.12. potvrdio je jednake cijene, ali je bez aktivnog osvježavanja reference uzrokovao nepotrebne prekide nakon pet sekundi mirovanja. Zato adapter obnavlja samo L1 pretplatu kada starost bilo koje strane dosegne polovicu njezina roka. Stara referenca vrijedi samo do izvornog isteka; samo pokretanje novog zahtjeva ne osvježava je. Nema preklapanja obnove dok oba nova price callbacka ne stignu. Svaka obnova dobiva novi request ID; zakašnjeli callbackovi/errori otkazanog zahtjeva se zanemaruju, uz isti lock za zamjenu reference i obradu njezinih callbackova. Tick pretplata, njezina session oznaka i agregati ostaju neprekinuti. Neuspjeh ili izostanak odgovora i dalje blokira tok.

Pri zadanom roku provjera se obavlja svake sekunde i obnova najranije nakon 2,5 s bez potvrde jedne strane. To koristi jednu aktivnu dodatnu L1 liniju po FX instrumentu; kod mnogo instrumenata treba izmjeriti brokerske limite i pacing. Kolektor s jednim EUR/USD instrumentom nije dokaz skaliranja na proizvoljan broj instrumenata.

Neslaganje, neispravna cijena, nedostupna/zastarjela referenca nakon potvrde, ne-real-time referenca ili brokerski prekid trajno blokiraju tu generaciju pretplate. Niti jedna strana sumnjivog para ne ulazi u kanal. Kanal se zatvara s razlogom; postojeći kolektor bilježi coverage gap, resetira FX agregate i obnavlja pretplatu uz backoff. Backoff se resetira tek nakon prihvaćenih podataka. Nova generacija počinje bez referentnih cijena i mora ponovno proći potvrdu.

Warmup je zaseban trajni coverage gap. Završava jedan vremenski tick prije receipt vremena prvog verificiranog događaja, tako da ga replay ne odbaci. Normalni podaci već u redu ostaju sačuvani. Stare snimke i odbijeni dan ne mijenjaju se.

Neposredno prije svakog stvarnog FX BUY submit/modify poziva adapter ponovno zahtijeva svježu uspješnu provjeru za taj instrument. Postojeće provjere rizika, starosti kotacije, paper dopuštenja i ugovora ostaju. SELL zaštita/izlaz i otkazivanje naloga ne ovise o ovoj novoj BUY provjeri. Provjera ne otkazuje već poslane naloge i ne zatvara postojeću poziciju.

## Upozorenja i pregled

- NLog na prijelazu u grešku zapisuje `FX feed consistency`, instrument, stanje i razlog; mismatch uključuje oba para i prag. Ne zapisuje se Error za svaki sljedeći tick istog incidenta.
- Razlog prekida sprema se u `TickCoverageGapRecords`. Početne provjere također imaju eksplicitan gap; minute backfill ne popravlja tickove.
- `/api/market-data/forex-consistency` prikazuje stanje, cijene, starost obje reference, broj prihvaćenih/zadržanih parova i obnova reference, prag i posljednji incident. Brojači su za aktualnu generaciju tick pretplate.
- `/instruments` osvježava prikaz svake dvije sekunde iz memorije, bez periodičkih SQL upita. Nepotvrđene FX cijene prikazuje kao nedostupne, s upozorenjem o blokiranim novim ulazima. Posljednji incident ostaje vidljiv nakon oporavka unutar istog procesa; nakon restarta povijest ostaje u bazi i logovima.

Nema e-maila ili vanjskih obavijesti. Prikaz ne uključuje automatsko dopuštenje trgovanja. Aktivni EUR/USD kolektor ostaje AnalysisOnly, s read-only adapterom i isključenim nalozima.

## Provjera i preostali posao

Automatski testovi pokrivaju pozitivne cijene 0,00001–0,00073 naspram L1 oko 1,08, neispravne i prekrižene parove, oba uvjeta warmupa, stare/nedostajuće/delayed reference, monotoni sat, izolaciju instrumenata i request ID-jeva, terminalnu grešku, novu generaciju, upozorenja, atomsku blokadu para u stvarnom adapter kanalu te FX BUY zaštitu uz očuvane stock/SELL putove. Test prikaza provjerava čekanje, neslaganje i oporavak uz zadržani incident.

Stvarni kratki read-only test potvrđuje integraciju i primanje reference, ne ponašanje svih kvarova niti cjelodnevnu stabilnost. N5, FX-12, paper order ciklus i profitabilnost time nisu završeni. Prije novog istraživačkog kruga treba pregledati dulju sesiju uz ovu zaštitu, potvrditi pokrivenost i obnoviti unaprijed rezervirane vremenske podjele. Odbijeni krug v3 ostaje odbijen.

## Stvarna integracijska provjera — 3.12.2026.

Objavljen je runtime `29c1457`, uz svih šest zabrana/ograničenja AnalysisOnly kolektora i isti službeni DLL. U intervalu **00:13:48–00:15:46 Zagreb** 40 opažanja ima 30 puta Healthy i 10 puta Stale zbog izostanka svježeg ticka u tihom tržištu. Najveća opažena starost L1 reference iznosi 3.244 s; reference nisu prekoračile pet sekundi. Do kraja je prihvaćeno **176 parova**, osam zadržano pri početnoj provjeri, a referenca obnovljena **30 puta bez ponovne tick pretplate**. Nema novog incidenta, tick reconnecta ili prekida nakon warmupa. Warmup je trajno zapisan od 23:13:42,8596776 do 23:13:46,5262878 UTC. `/instruments` vraća HTTP 200 s prikazom provjere.

Zamrznuti **00:14–00:15 Zagreb** uzorak ima 16 datoteka sa svim provjerenim hashovima; unutar raspona su 84 događaja / **42 potpuna para**, jedna callback sesija, cijene **1,08383–1,08388**, bez nepotpunih, odbijenih ili stale parova. Nastalo je samo **9/11 finalnih 5s prozora**, bez 26-bar framea; tihi noćni uzorak ne zatvara N5. Operativna baza ima nula naloga, izvršenja, tradeova i modela. **893/893 testova** prolaze, kao i stvarni SDK publish/integrity guardovi.

[Strukturirani dokaz](evidence/fx-feed-consistency-2026-12-03.json) razdvaja prvi pokušaj, ispravak i stvarnu provjeru. Prvi pokušaj bez osvježavanja reference uzrokovao je 11 dodatnih prekida; ti zapisi nisu izbrisani niti se taj interval smije prikazati kao kontinuirano prikupljanje. Novu zaštitu treba dalje promatrati u duljoj dnevnoj sesiji prije novog prihvatnog istraživačkog kruga.

## Dnevna provjera — 3.12. navečer

[Audit cijele sesije i stvarnih upozorenja](N5_DATASET_READINESS.md#dnevna-provjera-zaštite-i-rezervacija-v4--3122026) nalazi 496.087 potpunih normalnih parova bez mismatcha. Nedostupna L1 referenca i kasniji brokerski prekid pravilno su blokirani; upozorenje ostaje vidljivo nakon oporavka. Oporavak TWS-a tek u 10:28 ostavlja 81,47% pokrivenosti cijelog dana, pa N5 nije zatvoren. Runtime i pragovi nisu mijenjani. Novi rezervirani krug v4 ima dnevne sesije 7.–10.12.; pravila i dostupnost moraju se ponovno provjeriti prije početka.
