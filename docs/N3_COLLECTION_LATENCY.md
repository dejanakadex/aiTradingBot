# N3 — dijagnostika i pouzdanost prikupljanja

## Presjek pri pauzi 18.12.2026.

U [završnom zapisu](evidence/fx-pause-final-2026-12-18.json) polje `nightStorage` sažima 503 izvještaja objavljena od 00 do 09 h po Zagrebu. Najsporiji upis od 22.929 ms uključuje 22.857 ms u fazi `ManifestWrite`, a najveće vrijeme od ulaska u red do trajnog zapisa je 27.940 ms. Nema prijavljenih grešaka upisa. Ti podaci ne izdvajaju uzrok čekanja unutar faze niti dokazuju zastoj SQLitea.

Pri [pauziranju kolektora](FX_PAUSE_2026-12.md) poslije rezervacije zabilježeni su i nepotpun par te istek čekanja na zaključavanje u `MarketDataQualityService.StopAsync`. Prvi događaj prethodi zahtjevu za gašenje. Za buduću provjeru odvojeno mjeriti čekanje na zaključavanje, pisanje manifesta i gašenje s punim redom na izoliranoj kopiji. Zadržati provjere integriteta.

## Odluka 15.12.2026. — otvoreni tehnički dug

N3 više ne odgađa offline N5–N7 na zasebno provjerenim ulazima. Prihvat od 23.11. odnosi se na tadašnju verziju i opterećenje. Novija mjerenja padaju na postojećim pragovima. Dug ponovno pregledati pri završetku N5 kruga, nakon promjene pohrane ili novog incidenta i prije dopuštanja paper naloga. Usporediti dnevnu sesiju i puni prirodni checkpoint, uključujući prekide, red tickova, obradu, trajnost upisa i paritet značajki. Ne ublažavati kriterije.

Prvo izmjeriti već razvijenu dijagnostiku izvan aktivne rezervacije. Na izoliranom skupu ispitati manje manifeste po instrumentu i danu te pripremu checkpointa izvan redovitog upisa. Zadržati provjeru cijelog lanca, atomsku objavu, oporavak i kompatibilnost ranijih skupova. Mjeriti i obične upise, SQLite i čekanje tickova odvojeno. Redis nije uveden. Točan uzrok povremenog čekanja na datoteke još nije utvrđen.

## Noć 15.12.2026. i početak drugog trening dana N5 v6

**N3 ostaje otvoren.** [Noćna mjerenja](evidence/n3-night-2026-12-15.json) za 00:00–09:00 Zagreb obuhvaćaju 532 izvještaja o obradi sa 398.637 događaja i 513 izvještaja o pohrani. Nema prijavljenih grešaka obrade ili pohrane. Dob izvora pri primitku prešla je dvije sekunde u 78 događaja. Isti kolektor c085d41 još nema zasebna mjerenja otvaranja datoteka, čitanja i izračuna SHA-256.

| Objava checkpointa (Zagreb) | Ponovna provjera 4.096 datoteka | Upis | Najdulje do zapisa u izvještaju |
| --- | ---: | ---: | ---: |
| 00:14:05 | 22.707 ms | 24.359 ms | 29.363 ms |
| 07:20:03 | 17.250 ms | 18.940 ms | 23.943 ms |

Oba upisa prelaze prag od 2.000 ms. U oba izvještaja prekoračen je i prag od 7.500 ms do zapisa, a red pohrane pri izvještavanju bio je prazan. U prozoru koji završava u 07:20:01 gornja procjena p99 i maksimalno čekanje tickova dosegnuli su 609 ms. Vremensko preklapanje s drugom provjerom ne dokazuje uzrok čekanja. U dnevnom prozoru u 09:09:24 zasebno je zabilježen SQLite SELECT nad InstrumentRolloutEvaluationRecords od 3.884 ms.

U SQLiteu je 15 uzastopnih faza grupirano u pet prekida pokrivenosti ukupnog trajanja 152,74 s. Tri su počela sa zastarjelom L1 referencom, jedan s cijenom −1 i jedan prekidom veze. Zadnji oporavak završio je u 06:28:11,569. Prekidi ostaju u povijesti. Do 09:12 nema novog prekida. Prvih 12 minutnih FX izvještaja bilježi 144 dovršena bara od 5 s i 48 od 15 s bez odbijanja. Brojanje po izvještajima može uključiti bar na početnoj granici. Konačna provjera cijelog dana zahtijeva zamrznuti uzorak poslije 17:00.

Za ponavljanje agregata pokrenuti `scripts/analyze-collection-latency.py` s `--log` za trading-2026-12-15.log, `--from 2026-12-14T23:00:00Z --to 2026-12-15T08:00:00Z` i novom putanjom za `--output`. Jutarnji presjek koristi 08:00–08:12 UTC. Zapisi o provjeri na c085d41 upareni su po lokalnom vremenu s objavom, a objava s krajem upisa unutar 100 ms. Uzorkovanje deset zadnjih delta i 20 Parquet datoteka u 09:12 potvrdilo je SHA-256 i po 1.203 retka bida i aska. To je ograničena provjera integriteta.

## Treći puni checkpoint i dnevni rezultat 14.12.2026.

**N3 ne prolazi.** Od 09:00 do 17:00 Zagreb na c085d41 (PID 13672) ima 476 izvještaja o obradi sa 944.505 događaja, jednom greškom obrade u jutarnjem prekidu i 458 izvještaja pohrane bez prijavljene greške upisa. Raspon je određen vremenom izvještaja. Za N5 se zasebno provjeravaju pojedinačne kotacije u točnom prozoru. Pet prozora prelazi pragove pohrane. Najviši minutni p99 čekanja doseže 523 ms, maksimum čekanja 1.001 ms, a obrada 3.237 ms. Četrdeset i četiri događaja imala su dob izvora preko dvije sekunde već na primitku. Sekundna preciznost vremena izvora i moguća kašnjenja prije callbacka ograničavaju tumačenje.

| Puni checkpoint po zagrebačkom vremenu | 4.096 provjera SHA-256 | Upis | Najdulje do zapisa u izvještaju |
| --- | ---: | ---: | ---: |
| 03:34, prije dnevnog prozora | 1.522 ms | 2.902 ms | 7.913 ms |
| 10:18 | 445 ms | 2.015 ms | 8.583 ms |
| 16:36 | 23.034 ms | 24.732 ms | 29.747 ms |

U 16:36:51 objavljen je checkpoint s 275.089 datoteka. Od ukupnih 24.657 ms za manifest čak 23.034 ms otpada na ponovnu provjeru metapodataka. Najsporije otvaranje, čitanje i provjera jedne datoteke zajedno su trajali 1.882 ms za 1.255 bajtova. Sljedeći upis na dubini 1 završio je nakon 126 ms. Do izvještaja u 16:36:56 red je bio prazan. Nije zabilježen novi prekid feeda. P99 čekanja tickova u tom razdoblju dosegnuo je 167 ms, iznad 100 ms. U 12:42 ranije je zabilježen i zaseban upis od 2.297 ms, od čega 2.165 ms u fazi ParquetSerialize koja uključuje sinkronizaciju na disk.

U vremenu trećeg checkpointa nema preklapanja s prijavljenim sporim SQLite commitom. Od 16:35 do 16:38 Windows nije vratio događaje iz pregledanih dnevnika System, Application, Defender Operational, Storage-Storport Operational i Ntfs Operational. Nema mjerenja niskorazinskog čekanja diska iz tog trenutka. Uzrok se ne može pouzdano pripisati hardveru, antivirusu, SQLiteu ili samom SHA-256 izračunu.

### Razvojna dijagnostika

Događaji 7302 i 7303 sada bilježe UTC vrijeme, tri dijela vremena najsporije datoteke (otvaranje i dohvat duljine, čitanje, SHA-256), trajanje provjere checkpoint datoteke, zbrojeve za delte i broj delta od barem 100 ms. Mjerenje čitanja uključuje nastavak asinkronog rada. Zbrojevi paralelnih čitača mogu biti veći od ukupnog trajanja. Izvan izmjerenih faza ostaju i troškovi poput iznajmljivanja međuspremnika. Isti čitači prolaze sve datoteke s istim ograničenjem 16 i istom obveznom provjerom svakog hasha prije objave.

Analizator čita UTC događaje i zasebno prikazuje pet grupa s najduljim čekanjem do zapisa iz OldestDurableBatch. Stara izdanja nemaju ta polja. Za njih su vremena checkpointa u [dnevnom izvještaju](evidence/n3-day-2026-12-14.json) uparena s lokalnim vremenom objave iz dnevnika. Nove dijagnostičke podatke treba prikupiti nakon kontrolirane objave i usporediti hladni start i prirodne checkpointe. Postojeće preklapanje pripreme s validacijom samo po sebi ne može ukloniti čekanje provjere od 23 sekunde.

Nakon 17:00 uzastopno su izvršeni ModelOps pregled, Release build i `dotnet test TradingBot.sln -c Release --no-build --no-restore -m:1` (951/951), zatim `pwsh -NoProfile -File ./scripts/verify-review-checks.ps1 -Scope Strategy -SkipBuild` (292/292). `python -m unittest discover -s scripts/tests -p test_collection_latency.py` prolazi 4/4. Do 17:13 na istom računalu nije bilo novog evidentiranog prekida. Nakon 17:00 izmjereno je do 2.292 ms upisa i 7.717 ms do zapisa. Lokalni rad mogao je utjecati na te vrijednosti. Nije bilo restarta, objave ni promjene produkcijskih postavki.

## Drugi puni checkpoint 14.12.2026. u 10:18 Zagreb

**N3 ostaje otvoren.** Na c085d41 od 09:00 do 11:00 u 119 tick izvještaja nalazi se 205.147 događaja, jedna greška obrade u jutarnjem prekidu i nula grešaka pohrane. Od prethodne provjere u 09:21 do 11:00 ima 98 izvještaja sa 145.432 događaja bez grešaka i prijavljene dobi izvora preko dvije sekunde. Taj poduzorak služi dijagnostici. Za prihvat se zadržava i jutarnji prekid. [Mjerenja](evidence/n3-second-checkpoint-2026-12-14.json).

U 10:18:30 dovršen je checkpoint sa 266.519 datoteka. Kolektor je provjerio 4.096 referenci za 444,58 ms. Ukupni upis trajao je 2.015,20 ms, uključujući 1.940,61 ms za manifest. Maksimalno vrijeme od ulaska u red do uspješnog zapisa u istom izvještaju je 8.582,63 ms. Prekoračeni su pragovi 2.000 i 7.500 ms. U idućem izvještaju red je prazan, maksimumi su 132,25 i 5.131,94 ms. Prijavljeni maksimumi mogu potjecati iz različitih upisa. U 10:45:42 čekanje ticka od 388 ms preklapa se s 383 ms između izvještaja latencije i resursa. Najviši minutni p99 čekanja od 09:21 je 388 ms uz prag 100 ms. Ranija izmjena očitanja resursa još nije na kolektoru.

### Rok za zapise koji čekaju prethodni upis

MarketDatasetWriterHostedService je dodjeljivao novi puni interval čekanja kad prvi zapis iz kanala prebaci u grupu za pisanje. Time se ranije čekanje iza sporog upisa moglo dodati na svih pet sekundi. U razvojnoj verziji rok se računa od najstarijeg monotonog vremena ulaska u kanal. Po isteku se zajedno šalju već dostupni zapisi do BatchSize. Redoslijed, ograničenje kanala, provjere manifesta i pražnjenje pri gašenju ostaju očuvani. OldestDurableBatch bilježi vrijeme do početka pisanja i trajanje pisanja za istu grupu s najduljim ukupnim čekanjem. Time se može provjeriti koliki je doprinos prethodnog upisa. Iz dosadašnjeg loga taj doprinos nije moguće precizno odrediti.

Release build testnog projekta i ovisnosti prošao je bez grešaka i upozorenja. U memoriji je simulirano 61 s zastoja i dodatnih 10 ms za sljedeći upis. Svih sedam zapisa spremljeno je u dvije grupe bez duplikata ili novog roka za tri zapisa koja su čekala. Prošli su CollectionTimingTests (8/8), HostedWriterPreloadsWithoutPublishingAndRechecksOnlyOnFirstAppend (1/1) i test_collection_latency.py (3/3). Lokalno su korišteni `dotnet test TradingBot.Tests/TradingBot.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~CollectionTimingTests|FullyQualifiedName~HostedWriterPreloadsWithoutPublishingAndRechecksOnlyOnFirstAppend"` u dva odvojena poziva i `python -m unittest discover -s scripts/tests -p test_collection_latency.py`.

Za vrijeme rezerviranog prozora izostavljena su velika mjerenja i puna regresija. Prije objave ponoviti cijeli solution i Strategy provjere izvan dnevnog prikupljanja. Potom je potrebna kontrolirana objava i novo mjerenje na kolektoru. PID i ReadOnlyApi provjereni su preko collector.json, a konfiguracija i DLL preko hashova objave. Izravno očitanje argumenata procesa nije dostupno. Ova provjera nije ponovno pročitala sve datoteke checkpointa.

## Prvi puni checkpoint na c085d41, 14.12.2026.

**N3 ostaje otvoren.** Na kolektoru 13672 od 13.12. u 23:15 do 14.12. u 09:00 Zagreb zabilježeno je 446.455 događaja u 463 izvještaja. Deset događaja imalo je dob izvora preko dvije sekunde. Nema prijavljenih grešaka obrade i pohrane. Pet prozora prelazi prag pohrane, uključujući prvi hladni upis. Maksimalna obrada 352,46 ms, čekanje 927,53 ms i najviši minutni p99 čekanja 444,82 ms također prelaze pragove. Prekidi do 01:10:37, u 06:02 i u 06:27–06:28 ostaju evidentirani. [Podaci i vremenske granice](evidence/n3-morning-2026-12-14.json).

U 03:34:36 prvi puni checkpoint sa 257.926 datoteka završio je za **2.902 ms** uz maksimum do trajnog zapisa **7.913 ms** u tom prozoru. Oba su iznad granica 2.000 i 7.500 ms. Prethodnih 51.121 ms i sadašnjih 2.902 ms dva su pojedinačna opažanja u različitim uvjetima. Od 2.843 ms pisanja manifesta ponovna provjera 4.096 SHA-256 referenci traje 1.522 ms. Stara verzija ne razdvaja ostalih 1.322 ms. Red se do idućeg izvještaja ispraznio. Usporedba dvaju zamrznutih manifesta i checkpointa potvrdila je očuvanje svih prethodnih unosa s hashovima. Sadržaj Parqueta provjeren je za odabrani uzorak.

SELECT nad ResearchCandidateRecords završio je u 01:22:09 nakon 686,52 s. Prvi novi kandidat zabilježen je 242 ms poslije. Slijed je u skladu s odgođenom obnovom FX stanja, ali zapis starog procesa ne identificira pozivatelja. Optimizaciju indeksa treba potvrditi pri sljedećem pokretanju.

U 09:07 i 09:08 čekanja u redu od 992 i 334 ms preklapaju se s intervalima od 991 i 333 ms između izvještaja latencije i resursa. Istodobno je bilo sporih SQLite operacija. Točno trajanje pojedinog poziva za disk nije izmjereno. Noćni zastoj od 928 ms nema to preklapanje.

U 09:18:22,857–09:18:51,833 zabilježeno je 28,976 s bez potvrđenog pokrića. Zaštita zbog neuspjelog ili zakašnjelog zapisa stanja kvalitete blokirala je obradu jednog događaja. UPDATE nad MarketDataStreamStateRecords trajao je 1.477 ms, faza provjere kvalitete 3.236 ms. Redovni Parquet upis na dubini 3.445 trajao je 13.192 ms, od čega 11.889 ms u fazi ParquetSerialize. Pretplata se automatski obnovila uz novu provjeru L1. Prekid je počeo tijekom pripreme lokalnog sintetičkog benchmarka na istom računalu, prije prvog mjerenog upisa u 09:18:36. Doprinos konkurentnog rada nije izoliran. Sljedeća intenzivna mjerenja na tom računalu planirati izvan rezerviranih dnevnih prozora.

### Razvojna verzija za sljedeću kontroliranu objavu

Za isti provjereni manifest pisac priprema sortirani JSON u memoriji tijekom ponovne provjere svih prethodnih referenci. Čeka završetak čitanja i pri neuspjeloj pripremi. Tek nakon uspješne provjere smije zapisati checkpoint i zamijeniti glavni manifest. Promijenjena generacija i dalje zahtijeva potpuno učitavanje. Događaj 7304 mjeri pripremu, zajedničko trajanje pripreme i provjere te upis nepromjenjive datoteke. Zajedničko trajanje ne treba zbrajati s događajem 7302.

Svaki čitač tickova očitava resurse u pozadini. Dok traje jedno očitanje, iduće se preskače uz upozorenje. Gašenje čeka završetak započetog rada. Testovi obuhvaćaju sporo izvještavanje, oštećenje tijekom provjere i neuspjelu pripremu s ponovnim pokušajem. Izmjene još nisu objavljene. Nakon zasebne objave provjeriti hladni start, prvi upis, prirodni puni checkpoint i dnevne pragove sa svim zastojima.

Mjerenje `dotnet run --project scripts/ManifestWriteBenchmark/ManifestWriteBenchmark.csproj -c Release --no-restore -- --mode journal-checkpoint --counts 250000 --samples 3 --depth 4095` dalo je 1.266, 1.536 i 895 ms. U ranijem izvođenju na c085d41 dobiveno je 1.313, 1.668 i 1.140 ms. Hash inventara podudara se za sva tri odgovarajuća uzorka. Razlika medijana iznosi samo 3,6 %. Testovi su izvedeni različitih dana uz zagrijanu predmemoriju i sintetičke metapodatke na računalu koje dijele s kolektorom. Rezultat ne potvrđuje prolaz N3.

## Prvi zapis nakon vikenda 14.12.2026.

**N3 ne prolazi.** Od otvaranja 13.12. u 23:15 do 14.12. u 01:19:36 Zagreb obuhvaćeni su svi izvještaji procesa 13672, uključujući prozor bez događaja i prvi hladni upis. Proces je pokrenut još u subotu, pa ponovno spajanje ne pomiče početak prihvata. TWS je bio nedostupan do 01:10:30, a usporedba L1 i tickova prošla je u 01:10:37. U devet tick izvještaja ima 7.115 događaja, dva s prijavljenom dobi iznad dvije sekunde. Nema prijavljenih dropova, grešaka obrade ili pohrane. Maksimalna obrada od 352,46 ms i najviši minutni p99 reda od 444,82 ms prelaze pragove 250 i 100 ms.

Prvi flush trajao je 55,934 s, do trajnog zapisa prošla je 61,005 s. Događaj 7301 mjeri 53,741 s za učitavanje prethodne generacije, od čega 51,385 s za slijedno čitanje 2.614 delta datoteka. Red s 1.179 stavki ispraznio se do 01:12:41. Dva kasnija prozora bilježe flush od 2,10 i 2,38 s uz 8,01 i 7,69 s do zapisa. Lokalni build, testovi i mjerenje na istom računalu oko 01:14–01:19 ostaju u uzorku. Njihov zaseban utjecaj nije izmjeren.

Provjeren je SHA-256 svih 78 novih delta datoteka i 165 Parqueta do dubine 2.692. Checkpoint je isti kao u petak, do novog nedostaju 1.404 batcha. Zadnji zapis u ResearchCandidateRecords u trenutku izvještaja još je od petka, bez dovršenog sporog SELECT-a u današnjem logu. Aktivni c085d41 još nema indeks za obnovu FX stanja. Potrebna je zasebna potvrda povratka zapisa kandidata. [Mjerenja, dijagnostički uzorak i testovi](evidence/n3-opening-2026-12-14.json).

### Priprema manifesta dok kolektor čeka podatke

Razvojna verzija unaprijed čita postojeći journal pri pokretanju writera. Učitavanje ne stvara datoteke i ne drži međuprocesno zaključavanje za pisanje. Prvi upis pod zaključavanjem ponovno čita head. Za istu generaciju mora proći SHA-256 svih referenci uz najviše 16 istodobnih čitanja (7303, FirstWrite). Za promijenjenu generaciju ili neuspjelu pripremu koristi se puni reader. Puni checkpoint i dalje zasebno provjerava sve reference (7302, Checkpoint). Kad podaci stignu prije dovršetka pripreme, čekanje ostaje vidljivo u mjerenju do trajnog zapisa.

Izolirana varijanta JournalLoadBenchmark sa 254.818 sintetičkih unosa i dubinom 2.614 naizmjenično je mjerila prvi upis iz istog početnog stanja. Bez pripreme trajao je 2.235 i 934 ms. Nakon pripreme od 1.016 i 1.037 ms upis je trajao 347 i 149 ms. Sva četiri izlazna inventara imaju isti hash. Predmemorija OS-a bila je zagrijana. Stvarni hladni start, prvi upis s već spojenim TWS-om te prirodni checkpoint treba izmjeriti nakon zasebne kontrolirane objave. Izmjena nije objavljena na kolektor.

**Aktualno 11.12.2026. u 14:15 Zagreb: N3 NE PROLAZI.** Prikupljanje radi na istom
PID-u 8360, ali prvi prirodni puni checkpoint uzrokuje **51,12 s flush / 56,13 s
do zapisa**, pretežno zbog **49,29 s čitanja delta metapodataka**. Dovoljnih 188
aktivnih prozora sada postoji; puni checkpoint je opažen i nije prošao prag.
Integritet novih datoteka prolazi, red se oporavio, rezervacije N5 ostaju iste.
Detalji i sljedeći koraci nalaze se u posljednjem odjeljku.

**Aktualno 11.12.2026. ujutro: N3 ne prolazi nakon restarta.** Noćni uzorak starog procesa prolazi lokalne pragove, ali nakon Windows Update restarta prvi zapis traje 25,29 s (23,92 s učitavanje journal manifesta), durable 30,29 s. Automatski recovery pokrenuo je novi kolektor; nakon ručne TWS prijave u 10:01 feed je Healthy. Puni checkpoint i reprezentativni dnevni prihvat ostaju otvoreni. Nema naloga ni promjene N5 rezervacije.

**Nastavak 11.12. u 11:02 Zagreb:** testirana fazna dijagnostika kontrolirano je
uključena na kolektoru PID 8360. Postavke i N5 rezervacije ostaju iste; feed i
recovery su Healthy. Prvi, zagrijani load traje 1,14 s, a prvi flush 1,44 s.
Redovno mjerenje unaprijed je postavljeno od **11:05**; trebaju najmanje 60
aktivnih prozora, prirodni puni checkpoint i zasebno opažanje hladnog starta.
Probno ubrzanje readera nije potvrđeno i povučeno je; jutarnji zastoj od 25,29 s
i dalje nije riješen. Detalji su na kraju dokumenta.

**Nastavak 11.12. u 11:29:** na zatvorenoj kopiji potvrđeno je nepotrebno
pregledavanje povijesti 1.548.020 kandidata kada nema nijedne generičke labele.
Pripremljena je indeksirana provjera praznog reda prije postojećeg upita;
**932/932 testova i 275/275 Strategy provjera** prolaze. **Nije objavljena** na
kolektor. N3 ima tek 24 izvještaja, bez punog checkpointa, uz sačuvan incident
zakašnjelih kotacija; prvotni SQL zastoj još nije jednoznačno pripisan pozivu.

23.11.2026. **N3 prihvat prikupljanja EUR/USD u AnalysisOnly načinu je završen.** Nova sesija od 69 aktivnih minutnih prozora prolazi zadane pragove, uz hash-provjerene podatke i potvrdu pariteta stare/nove quality putanje. Fizičko SQLite/NVMe čekanje i latencija paper izvršavanja nisu proglašeni riješenima. FX-12 i 25/30/31 ostaju otvoreni; N4 je sljedeći korak, nije započet.

## Što je promijenjeno

- `collection-timing-v2` jednom u minuti bilježi raspodjele p50/p95/p99 i maksimum za vrijeme do primitka, red prije obrade, quality provjeru (čekanje stream locka, čitanje, procjenu, spremanje), čekanje dataset reda i agregaciju. Fazna mjerenja koriste monotoni sat; market event/receive vremena i njihove tolerancije nisu promijenjeni.
- IBKR događaj nosi process-local monotoni enqueue timestamp, isključen iz JSON-a i Parqueta. `QueueMonotonic` mjeri vrijeme od enqueuea do preuzimanja, a postojeći `DequeueMinusReceipt` ostaje wall-clock dijagnostika. Negativne korekcije sata nisu prikrivene nulom. Receive-minus-event nije čista mrežna latencija jer IBKR event vrijeme ima rezoluciju sekunde.
- Histogram ima fiksni broj logaritamskih bucketova, obuhvaća sve nenegativne uzorke minute i daje **gornje granice kvantila**, s do približno 10% razlike bucketova; maksimum je stvarno opažen. Negativni wall-clock uzorci nisu uključeni u nenegativni histogram. Broj uzoraka ostaje vidljiv. Kvantile različitih minuta ne smije se prosječiti ili proglasiti globalnim p99.
- Uz tri spora primjera čuva se zaseban stvarni maksimum pipelinea i reda s vremenima istog događaja. Quality ukupno uključuje svoje podfaze: ne zbrajati ih još jednom u ukupno trajanje. Zapis nema cijene, veličine naloga, račune ni API ključeve.
- Writer posebno mjeri čekanje do dovršenog zapisa, ukupni flush, store lock, čitanje manifesta, Parquet serijalizaciju i zapis manifesta. `EnqueueToDurable` znači povratak uspješnog `WriteBatchAsync`, ne novi dokaz otpornosti diska na nestanak napajanja. Storage metrika je zajednička svim instrumentima tog writera.
- CPU procesa, working set, alokacije, GC delte, thread-pool pending, slobodan disk, veličina logova i status veze/pretplate daju korelacijski kontekst. Nisu dokaz uzročnosti. Manje od 5 GiB slobodnog diska ili više od 2 GiB logova daje WARN. Ništa se automatski ne briše i kolektor se time ne isključuje.
- SQL pozivi i početak/commit transakcije od barem 250 ms imaju zasebni WARN s trajanjem i context ID-em; komande dodaju samo vrstu operacije i naziv tablice. Nema SQL teksta, parametara ili connection stringa. Nije promijenjena trajnost SQLitea, timeout, risk ili pravilo prihvata ticka.

## Potvrđena greška i ispravak

Stari writer na svakom dolasku događaja stvarao je novi `Task.Delay(FlushInterval)`. Stalni sporiji tok koji ne napuni blok mogao je stalno odgađati vremenski flush, uz napuštene timer/wait zadatke. Rok se sada računa od **prvog zapisa u trenutačnom bloku**; novi dolazak ga ne produljuje. Čekanje ima otkazivi timer koji se odlaže nakon buđenja. Brz tok i dalje flush-a na veličini bloka.

Uredan stop zatvara producer stranu, dovršava započeti file/manifest zapis i prazni red u ograničenim blokovima. Stop token više ne prekida započeti zapis između datoteke i manifesta. Neuspjeh stvarnog I/O i dalje se prijavljuje; ovo nije zaštita od nasilnog gašenja procesa ili kvarova diska. Test s blokiranim zapisom potvrđuje jedan dovršen pokušaj bez cancellation/retry duplikata; test stalnog trickle toka potvrđuje flush prije popunjavanja bloka i očuvanje svih zapisa pri stopu.

## Dosadašnji stvarni nalazi

Prije izmjena najsporija dnevna minuta sadrži pipeline **2.005,76 ms**. Zastoj na callback primitku i lokalni zastoj nisu isto. Nove faze uhvatile su npr. **1.910,88 ms ukupno, od čega 1.910,37 ms `QualitySave`**, uz 0,41 ms quality čitanja i približno 0,01 ms za enqueue/agregaciju. Kasnije je opaženo i **1.946,96 ms ukupno / 1.946,32 ms spremanja**. Ostale kotacije zatim čekaju u redu. Iz ovoga se može zaključiti gdje se troši vrijeme, ali **ne još je li uzrok lock, commit/fsync, I/O ili drugi konkurentni rad**.

Zabilježen je i spor startup SELECT istraživačkih kandidata te spor UPDATE quality stanja. Cooldown upit već koristi postojeći pokrivajući indeks; ne dodajemo naslijepo drugi indeks niti isključujemo istraživanje radi ljepšeg rezultata. Nakon početnog zagrijavanja jedan storage prozor imao je 12 uspješnih flushova, maksimum 333,63 ms i maksimum enqueue-to-write 5,59 s. To potvrđuje kratki uzorak ispravljenog rasporeda, a ne cijelu sesiju bez zastoja. Početni cold flush imao je 2,54 s i ukupno čekanje do zapisa 8,28 s; taj outlier ostaje zapisan.

Windows Time je uključen i sinkroniziran; tri uzorka u 19:51 Zagreb daju približno **+26–28 ms** prema time.windows.com. To je opažena razlika prema tom izvoru, ne dokaz trajne točnosti ni objašnjenje dvosekundnog `SaveChanges` zastoja. Slobodno je oko 48 GiB, postojeći logovi ukupno oko 1,48 GiB, pretežno stariji SQL log. Nisu brisani.

Tijekom ugradnje dijagnostike kolektor je više puta uredno restartan kroz Ctrl+C uz provjeru identiteta procesa i završetka prije publish-a. To su **planirane rupe u prikupljanju**, nisu dokaz nenadziranog reconnecta i ne brišu se iz coverage evidencije. Novi proces automatski se pretplatio na postojeći paper TWS. Broker naloge blokiraju postojeći read-only i trading-off argumenti. SQLite provjera nalazi nula naloga, izvršenja, tradeova, rezervacija i modela. N3 nije mijenjao postojeću operativnu konfiguraciju, baznu shemu ili povijesne podatke.

Lokalni artefakti su `TestResults/n3-20261120`; sažeti dokaz je [N3 evidence](evidence/n3-collection-latency-2026-11-20.json). Dio kratkog uzorka prikupljen je uz restore/build/test i offline replay na istom računalu: ne uspoređivati ga kao izolirani benchmark s ranijim tržišnim uvjetima.

## Provjera koda

Puna regresija: **780/780**, uz 2 testa read-only izvještaja. Testovi pokrivaju histogram bez gubitka repa, neovisne async scopeove, wall-clock korekciju naspram monotone queue metrike, odvajanje najsporijeg pipelinea od queue outliera, vremenski flush, drain pri stopu i SQL log bez privatnih parametara. Postojeći stock/FX, overflow/reconnect i live/replay testovi ostaju aktivni. Obvezni IBKR publish/DLL guard mora proći prije objave commita.

Ponovljeni N2 dvosatni EUR/USD replay ima **isti input i output hash**. To potvrđuje nepromijenjene offline odluke/rezultate na istom ulazu. Ne dokazuje da je raspored live radnika pri zagušenju jednak offline rasporedu; to ostaje zasebna provjera.

## Ponovljiva prihvatna sesija — još potrebna

1. Zadržati paper TWS i računalo budnima. Nakon posljednjeg restarta odvojiti prve dvije minute kao startup, pa snimiti **barem 60 minuta aktivnog feeda**, poželjno 60–120 minuta u dnevnoj sesiji. Ne miješati različite PID-ove ili više instrumenata kao jedan uzorak. Zapisati namjerno opterećenje/backtest/build i prekide; kasnije ponoviti usporedivu sesiju.
2. Unaprijed zadani ciljevi za regularni dio: pipeline p99 svake minute ≤50 ms i maksimum ≤250 ms; monotoni queue p99 ≤100 ms i maksimum ≤500 ms; flush maksimum ≤2.000 ms i enqueue-to-write maksimum ≤7.500 ms pri konfiguriranom 5s flushu. Nula processing/storage grešaka i queue dropova. Startup, poznati reconnect i source-age outlieri prikazuju se zasebno, ne brišu. To su **operativni istraživački ciljevi**, ne novi trading gateovi.
3. Napraviti vremenski ograničen read-only izvještaj, bez prepisivanja starog rezultata:

```powershell
python scripts/analyze-collection-latency.py --log C:/PrivateGit/aiTradingBot/data/eurusd-collection/logs/trading-2026-11-20.log --from 2026-11-20T19:20:00Z --to 2026-11-20T20:20:00Z --instrument-id FX-CASH-EUR-USD-IDEALPRO --output C:/research/n3-session-new.json
```

Navedeni sati su primjer; koristiti stvarni raspon nakon završnog restarta. Alat ne šalje naloge, ne mijenja log/bazu i odbija postojeću izlaznu datoteku. `worstWindow...P99` je najviši minutni kvantil, ne globalni kvantil. Duplikati logova i drugi instrumenti ne povećavaju broj tick prozora. Nedostatak tick/storage dokaza ne može proći pragove. Sam `localLatencyThresholdsMet` **ne zatvara N3**.

4. Uz izvještaj provjeriti `TickCoverageGapRecords`, collection status, stanje sata, rast/manifest Parqueta, disk i logove. Označiti stvarne i planirane prekide. Iz istih zamrznutih kotacija ponovno usporediti featuree/signale, bez promjene vremena ili tolerancija radi prolaza.
5. Za svaki preostali `QualitySave` outlier povezati isti UTC interval s SQL i transaction zapisom te opterećenjem. Ako SQL vrijeme ne pokriva cijeli `SaveChanges`, dodatno izmjeriti transaction/reader completion i I/O. Popraviti potvrđeni uzrok i ponoviti istu proceduru. **Ne spuštati kriterije niti proglasiti problem riješenim zato što je prosjek dobar.**

N4 nije započet. Za zatvaranje N3 još nedostaju objašnjeni outlieri i reprezentativan ponovljeni operativni dokaz nakon popravka.

## Stabilna večernja sesija i dopuna SQL mjerenja — 20.11.2026.

Za proces 4388 analiziran je raspon **19:20–21:05 UTC (20:20–22:05 Zagreb)**. Log daje 104 minutna tick prozora / 155.604 događaja, bez processing grešaka, source-age >2 s ili negativnih monotonic delta. SQLite u tom rasponu nema coverage gapova, dropova ni quality incidenata. Najviši minutni pipeline p99 je 11,56 ms, ali **17 minuta ima maksimum >250 ms**, najviše **1.883,22 ms**, od čega **1.882,60 ms QualitySave**. Monotoni red doseže 1.897,14 ms. Pragovi N3 zato **nisu prošli**. Storage maksimum flush-a 1.263,66 ms i enqueue-to-write 6.272,27 ms prolaze zadane pragove; storage grešaka nema. CPU kolektora najviše 0,462% računala ne objašnjava SQL repove.

Zamrznuta kopija ima 2.296 datoteka / 155.548 manifest redaka, sve s valjanim hashom. Unutar točnog audit raspona nalazi se **155.544 quote događaja / 77.772 potpuna para**, bez nepotpunih i zastarjelih parova. Dva događaja su 4,1911 ms ispred primitka, unutar postojeće tolerancije; vremena nisu mijenjana. Offline rekonstrukcija daje **1.259/1.259 finalnih 5s barova**, 1.234 framea s najmanje 26 barova te **419/419 finalnih 15s barova**, 394 zagrijana framea. Nema praznih ili potisnutih intervala. Broj događaja iz minutnih logova nije točan quote-range count: prozori logova prelaze rubove raspona; manifest uključuje rubne retke datoteka. Ne izjednačavati te brojeve niti prikazivati offline rekonstrukciju kao dokaz potpunog live signal pariteta.

**Potvrđena praznina u dijagnostici:** vrijeme ExecuteReader završava nakon početnog rezultata; kasniji Read/NextResult rad nije bio obuhvaćen SQL upozorenjem. Dodan je `Phase=ReaderLifetime` na EF `DataReaderDisposing`, uz postojeći `Phase=Execute`. Oba vremena mogu se preklapati i ne zbrajaju se. Lifetime je vrijeme do poziva disposal hooka, ne uključuje rad poslije tog hooka; kod SELECT-a uključuje i potrošačevo čitanje/materijalizaciju, pa nije čisto engine vrijeme. Nema novih SQL tekstova, parametara ili podataka računa u logu.

Nakon urednog restarta u 21:16 UTC novi proces 23344 uhvatio je UPDATE `MarketDataStreamStateRecords`: završetak **21:20:05.2689234 UTC**, ReaderLifetime **1.552,60 ms**. Isti market događaj primljen je u **21:20:03.7155497 UTC**, pipeline 1.555,53 ms / QualitySave 1.555,06 ms. Time je gotovo cijeli zastoj smješten u kasniji dio rada SQL readera, a ne procjenu kvalitete ili agregaciju. Sam hook još ne razlikuje SQLite commit/sync, disk/driver i čekanje raspoređivanja. Pregled [Microsoft.Data.Sqlite 10.0.12 readera](https://raw.githubusercontent.com/dotnet/efcore/v10.0.12/src/Microsoft.Data.Sqlite.Core/SqliteDataRecord.cs) potvrđuje zasebne `sqlite3_step` / `sqlite3_reset` pozive nakon početnog retka; to objašnjava prazninu Execute mjerenja, ali nije dokaz koji je native poziv čekao u ovoj sesiji.

Pasivno čitanje WAL-index brojača s korakom 20 ms u početnih sedam minuta uhvatilo je osam checkpoint intervala od približno 20 ms, ali nijedan spori save u tom intervalu. Nakon restarta, oko navedenog sporog UPDATE-a brojači ostaju bez checkpoint napretka; zapis se pojavljuje na mxFrame 843, ispod uobičajenog praga 1.000. To **ne potvrđuje automatski checkpoint kao uzrok**. Promjene uzorkovane izvana nisu potpun engine trace. [SQLite WAL dokumentacija](https://www.sqlite.org/wal.html) opisuje i checkpoint u commit niti; [synchronous dokumentacija](https://www.sqlite.org/pragma.html#pragma_synchronous) razlikuje trajnost FULL i NORMAL. Nisu promijenjeni checkpoint, pooling, busy timeout ili trajnost baze na temelju pretpostavke.

Drugi UPDATE završava u **21:25:21.5536681 UTC**, ReaderLifetime **758,74 ms**. Unutar njegova intervala Windows PhysicalDisk(_Total) bilježi **6 zahtjeva u redu u 21:25:21.1700938 UTC**, dok WAL ostaje bez checkpoint napretka (mxFrame 514 → 520, nBackfill/nBackfillAttempted 0). To je vremenska korelacija s diskovnim čekanjem, ne dokaz da su svi zahtjevi kolektorovi niti identifikacija konkretnog procesa, filtra ili diska. Jednosekundni prosjek vremena pisanja nije trajanje pojedinačnog flush-a. Dijagnostički uzorak nakon restarta uključuje lokalni build/test/audit i nije nova prihvatna sesija.

Windows detaljno DiskIO/FileIO snimanje odbijeno je s **0x80070005 (Access denied)** jer zahtijeva administratorski proces. Pasivni brojači diska ostaju dostupni, ali ne identificiraju pojedinačni SQLite flush. Za sljedeći nivo dokaza potrebno je kratko administratorsko snimanje preko Windows Performance Recorder-a, uz UTC korelaciju istog ReaderLifetime upozorenja. ETL s lokalnim putanjama zadržati lokalno, ne commitati ga. Ne isključivati antivirus niti oslabljeti trajnost radi boljeg mjerenja.

Provjera ove dopune: **781/781 .NET testova**, 2 testa izvještaja, obvezni IBKR publish/DLL guard prolaze. Novi test namjerno usporava tek drugi SQL rezultat i potvrđuje da ga Execute mjerenje propušta, a ReaderLifetime bilježi. Odluke/trading logika nisu mijenjane; prethodni N2 paritet ostaje prethodni dokaz, ne novo mjerenje. Kolektor je uredno restartan radi dijagnostike; planirana rupa ostaje u evidenciji. Naloga, izvršenja, tradeova, rezervacija i modela u operativnoj bazi i dalje je nula.

Artefakti: `TestResults/n3-stable-20261120`; sažetak [stabilne sesije](evidence/n3-stable-session-2026-11-20.json). **N3 ostaje otvoren:** nedostaje potvrđen niži uzrok sporog SQL dovršavanja, ciljani popravak i usporediva prihvatna sesija nakon njega. N4 nije započet.

## ETL potvrda diskovnog čekanja — 20.11.2026.

Korisnik je u administratorskom prozoru potvrdio aktivno DiskIO/FileIO snimanje i uspješno ga spremio. Prethodna neprivilegirana provjera `wpr -status` nije ga vidjela; njezin rezultat nije bio pouzdan dokaz da administratorsko snimanje ne radi. **Administratorska blokada prikupljanja ETL-a je riješena.** Analizirana snimka obuhvaća **21:29:50.608–21:36:52.324 UTC (22:29:50–22:36:52 Zagreb)**, bez izgubljenih događaja/buffera.

Pet primarnih SQL zastoja vremenski odgovara zapisu u `trading.db-wal` procesa kolektora 23344, na fizičkom disku 0:

| Kraj SQL operacije (Zagreb) | SQL faza | SQL ms | Najsporiji pripadajući WAL write ms |
| --- | --- | ---: | ---: |
| 22:30:42.652 | ReaderLifetime | 1.377,968 | 1.314,066 |
| 22:31:37.719 | ReaderLifetime | 965,087 | 963,177 |
| 22:33:02.759 | ReaderLifetime | 562,531 | 561,162 |
| 22:34:13.104 | Commit | 705,897 | 701,172 |
| 22:35:48.953 | Commit | 1.558,483 | 1.554,364 |

Za prvi slučaj kernel `FileIoFlush` iste WAL datoteke traje **1.377,808 ms** (SQL 1.377,968 ms). Isti 12 KiB write povezan je kroz originalni IRP s StorPort dispatch/completion intervalom **1.314,044 ms**, `RequestDuration` **1.314,036 ms**, dok BuildIo/StartIo traju samo **0,0037/0,0077 ms**. Zahtjev završava uspješno. Čekanje je tako dokazano i ispod datotečnog sustava, u storage putu. Istodobno čekaju drugi zapisi na istom disku. Dodatna Begin/Execute čekanja drugih contexta preklapaju se s tim zastojima, što je u skladu s posljedicom SQLite single-writer zaključavanja, a ne zasebnom potvrdom sporog SELECT-a.

**Zaključak:** neposredni uzrok tih dugih save/commit poziva jest čekanje završetka diskovnog zapisa/flush-a. To nije dokaz kvara SSD-a, antivirusnog skeniranja ni konkretnog firmware buga. Xperf `Disk SrvT` se ne smije tumačiti izolirano kao fizičko vrijeme svake paralelne operacije; u ovom nalazu korišteni su ukupni intervali i povezani StorPort zahtjev. [Microsoftov opis storage mjerenja](https://learn.microsoft.com/en-us/troubleshoot/windows-server/networking/high-cpu-usage-issue-smb-server) uključuje i vrijeme reda upravljačkog programa.

Snimka sama piše **1.799.358.464 bajta** svojih ETL podataka, naspram 45.043.712 bajtova WAL writeova. Zato učestalost i opterećenje ovog intervala nisu neopterećeni benchmark. Zastoji su dokazani i prije WPR-a, ali snimanje može utjecati na raspored/opterećenje. Sirovih 1,84 GB ETL-a i CSV izvozi s lokalnim putanjama ostaju izvan Gita; [sažeti dokaz i hash](evidence/n3-storage-trace-2026-11-20.json) omogućuju ponovnu provjeru.

### Hipoteza i kontrolirani sljedeći test

Disk je **KINGSTON OM8SEP4512Q-AA**, firmware **SBI00111**, na Acer Aspire A517-58GM. Računalo je na mrežnom napajanju s planom Balanced: primarna/sekundarna NVMe tolerancija 15/100 ms, PCIe ASPM 2. U izdvojenom intervalu StorNVMe šalje Set Features za FID 2 s traženim PS3 pa PS0 neposredno uz zastoj. [Power Management polje](https://learn.microsoft.com/en-us/windows/win32/api/nvme/ns-nvme-nvme_cdw11_feature_power_management) označava traženo power stanje; vremenska blizina još ne dokazuje uzročnost. [Microsoftova NVMe pravila](https://learn.microsoft.com/en-us/windows-hardware/design/component-guidelines/power-management-for-storage-hardware-devices-nvme) opisuju odabir idle stanja prema tim tolerancijama; 0/0 ms odgovara AC tolerancijama performance plana.

Pripremljen je opt-in `scripts/test-nvme-power.ps1`:

```powershell
# Pregled bez promjena:
./scripts/test-nvme-power.ps1
# Samo u administratorskom PowerShellu, na punjaču i uz aktivne kotacije:
./scripts/test-nvme-power.ps1 -Run -Minutes 10
```

Skripta kopira aktivni plan u jedinstveni privremeni plan, mijenja **samo dvije AC NVMe tolerancije na 0 ms**, aktivira kopiju i nakon mjerenja vraća izvorni plan. Izvorne postavke, battery/DC, PCIe ASPM, zaštite, SQLite i bot ne mijenjaju se. Ako korisnik tijekom testa sam odabere drugi plan, taj se izbor čuva. Briše se samo vlastita neaktivna testna kopija. JSON s UTC početkom/krajem i potvrdom cleanup-a nalazi se u `TestResults/nvme-power-<guid>/session.json`. Prozor treba ostati otvoren; nasilno gašenje procesa/računala može preskočiti finally. Za takav slučaj skripta unaprijed ispisuje točnu naredbu za vraćanje izvornog plana.

Syntax/preview provjere prolaze; četiri izolirana mock scenarija potvrđuju normalan povratak, pogrešku prije aktivacije, pogrešku nakon aktivacije i očuvanje naknadnog korisnikova izbora. To nije dokaz da konkretni Windows prihvaća/primjenjuje testni plan; stvarni test i njegov rezultat moraju se zasebno potvrditi. Pri usporedbi koristiti potpune minutne prozore unutar testa, svjež feed i isti PID, bez WPR-a/builda/backtesta. Kratko poboljšanje nije dokaz trajnog rješenja: potreban je povratni uzorak nakon restore-a i kasnije reprezentativna dnevna prihvatna sesija. Ako nema aktivnih kotacija, rezultat je **nedovoljan uzorak**, nikad prolaz.

Botov kod i persistence pravila u ovoj dopuni nisu mijenjani. Nema razloga oslabiti `synchronous`, gasiti antivirus ili naslijepo mijenjati checkpoint/indexe. **N3 ostaje otvoren:** dokaz diskovnog čekanja postoji; okidač na razini SSD-a/napajanja i provjereno rješenje još nedostaju.

## Usporedni NVMe test — 20.11.2026.

Stvarni administratorski test trajao je **22:01:05–22:11:05 UTC (23:01–23:11 Zagreb)**. Potvrđene su ciljane AC tolerancije 0/0 ms; DC vrijednosti 50/100 ms ostale su iste. Skripta je uredno vratila izvorni **Balanced** plan s AC 15/100 ms i uklonila vlastitu testnu kopiju, bez greške. Nema trajne promjene postavki.

FX sesija se zatvorila u **22:00 UTC**; posljednji tick je 21:59:59 UTC. Zato odsutnost sporih quality zapisa nakon početka testa **nije dokaz poboljšanja bota**: novih kotacija više nema. N3 prihvatna sesija i live/replay paritet time nisu provjereni.

Umjesto toga izveden je izolirani storage pokus na istom C: disku, bez pristupa operativnoj bazi/brokeru. Python SQLite 3.53.1, jedna mala testna baza, isti UPDATE + commit svakih 500 ms, **WAL + synchronous FULL** u obje faze. Samo testna baza ima auto-checkpoint 0 kako checkpoint ne bi pao u samo jednu fazu; WAL je ograničen trajanjem i malim brojem zapisa. To ne mijenja operativne SQLite postavke. Ista konekcija/baza koristi se u oba petominutna intervala, prvo B (testni plan), zatim A (izvorni plan nakon automatskog povratka). Prvih 30 sekundi svake faze isključeno je unaprijed. Sve periodične provjere potvrđuju očekivani plan i AC napajanje.

| Faza | Uzorci nakon zagrijavanja | Medijan ms | p95 ms | p99 ms | Maksimum ms | Zapisi >250 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| B — NVMe AC 0/0 | 539 | 1,77 | 2,31 | 3,99 | 829,41 | 1 |
| A — izvorni Balanced | 539 | 9,77 | 10,72 | 12,40 | 13,11 | 0 |

Rezultat pokazuje razliku u uobičajenoj latenciji ovog malog workload-a. Međutim, u B fazi postoji **829,41 ms** commit u **22:07:33.910–22:07:34.739 UTC**, pa sama promjena NVMe tolerancija **nije potpuno uklonila zastoj**. To nije mjerenje EF Core pipelinea, nema randomiziranog ponavljanja niti kontrole svih pozadinskih Windows operacija. Povoljan p99 ili mali broj outliera ne dokazuje uzročnost/rješenje i ne zatvara N3.

[Strukturirani rezultat i hashovi](evidence/n3-nvme-comparison-2026-11-20.json); lokalni ulazi i skripta: `TestResults/n3-power-20261120`. Nakon usporedbe testna konekcija se zatvara; operativni kolektor ostaje aktivan s izvornim postavkama i zabranom naloga.

Sljedeći smisleni koraci: tijekom aktivne dnevne sesije ponoviti reprezentativno mjerenje; preostali outlier povezati s kratkom storage snimkom pri poznatim power postavkama. Tek potom razdvojiti NVMe idle, PCIe ASPM, firmware/driver i drugo I/O opterećenje. Ovaj pokus nije razlog za trajno mijenjanje plana, isključivanje antivirusne zaštite, slabljenje SQLite trajnosti ili naslijepo prepisivanje persistence sloja. **N3 ostaje otvoren.**

## Kompaktni manifest i NVMe dovršavanje — 20.11.2026.

Dodatno povezivanje postojeće snimke preko IRP/SRB/CID daje 649 završenih NVMe naredbi u izdvojene tri sekunde, bez neuparenih početaka. WAL write CID 49 (opcode 1) predan je na relativnih 50.665.225 µs i dovršen na 51.979.240 µs: **1.314,015 ms**, uz uspješan status. Čekanje se, dakle, vidi i između StorNVMe predaje i dovršetka naredbe. To još ne razdvaja firmware/hardver, napajanje i raspoređivanje dovršetka. Šest obližnjih deallocate naredbi završava za 1,57–3,72 ms; nema dokaza da je sam TRIM blokirao 1,5 s i nema razloga isključivati ga.

U istoj sedmominutnoj snimci fizički zapisi kolektora u manifest iznose **423.047.168 bajtova** kroz 6.543 diskovna zahtjeva, naspram 45.043.712 bajtova WAL zapisa. Manifest se pri svakoj trajno spremljenoj grupi ponovno serijalizira u cijelosti. Prethodno formatiranje s uvlačenjima povećavalo je taj trošak s rastom inventara. WPR također piše vlastite podatke; ovo nije neopterećen benchmark niti dokaz da manifest uzrokuje WAL zastoje.

`ParquetMarketDatasetStore` sada zapisuje kompaktni JSON. Na kopiji operativnog inventara s **11.895 datoteka**, ista struktura smanjuje se sa **7.482.927 na 6.269.611 bajtova**: **1.213.316 bajtova / 16,2% manje**. To je ušteda veličine manifesta u tom uzorku, ne izmjereno ubrzanje SQLite-a ili ukupnog diska. Potpuno prepisivanje manifesta ostaje; veća rekonstrukcija pohrane nije dio ove izmjene.

Čitanje starih formatiranih manifesta ostaje podržano. Idempotentno ponavljanje iste grupe ne prepisuje stare bajtove; tek normalno dodavanje nove grupe zapisuje novi kompaktni manifest i njegov odgovarajući SHA256. Nema promjene Parquet datoteka, kanonskih hashova zapisa, sheme, flush ritma ni SQLite trajnosti. Hash samog manifesta ovisi o bajtovima i zato se pri formatiranju mijenja; zamrznuti izvorni skupovi nisu preformatirani.

Provjere: **782/782 testova**, uključujući stari manifest → idempotentni retry → novi append s očuvanim starim Parquet bajtovima/hashovima; obvezni IBKR publish/DLL guard prolazi. Na zasebnoj kompaktnoj kopiji stvarnog snapshot-a provjereno je **2.296 datoteka / 155.548 redaka**, bez pogreške. Cijeli rezultat collection audita jednak je izvornome: **77.772 potpuna para**, 1.259 finalnih 5s barova i 1.234 zagrijana framea. Izvorni snapshot hash ostaje očuvan. To nije novi full-trade replay niti prihvatna sesija.

Kolektor 23344 uredno je zaustavljen u **22:38:23 UTC (23:38:23 Zagreb)** i zamijenjen verzijom s kompaktnim zapisom, PID 19572. Hash deployanog Infrastructure DLL-a odgovara testiranom buildu, health vraća 200, broker je spojen i pretplate aktivne izvan sesije. ReadOnly API, onemogućeni trading, FX paper execution i automatski signali ostaju potvrđeni. Nije ručno prepisan operativni manifest; novi format primjenjuje se na sljedeći normalni zapis. Planirani restart nije dokaz neprekinute prihvatne sesije.

[Strukturirani dokaz](evidence/n3-manifest-io-2026-11-20.json), lokalni artefakti `TestResults/n3-storage-deep-20261120`. **N3 ostaje otvoren:** ovo uklanja izmjereno nepotrebno zapisivanje, ali ne potvrđuje uklanjanje dugih NVMe/WAL čekanja. Sljedeći korak je aktivna dnevna sesija s izvornim Balanced planom, bez WPR-a/builda/backtesta, usporedba QualitySave/ReaderLifetime/commit/queue repova i integriteta prikupljanja. Ako zastoj ostane, povezati novi događaj sa storage snimkom; ne mijenjati trajnost ni vremenske pragove kako bi test izgledao uspješno. N4 nije započet.

## Dnevna provjera nakon kompaktnog manifesta — 23.11.2026.

Kolektor PID **2440**, commit `1e0f7e2`, pokrenut je oko **09:17 Zagreb**. Sat je tada zaostajao oko **550–558 ms**, više od FX future tolerancije 250 ms. To je uzrokovalo ponavljane quality odbijenice i ponovne tick pretplate. Običan resync i restart servisa nisu uklonili opaženo odstupanje. Korisnikova jednokratna korekcija sata oko **09:30:22**, s automatskim vraćanjem `MaxAllowedPhaseOffset=1`, smanjila ga je na oko 0,1 ms. Windows je u 09:30:39 ponovno prijavio uspješnu sinkronizaciju bez greške. Posljednja ponovna pretplata je 09:30:33; kumulativni broj reconnectova 33 kasnije se nije povećao. Početni interval nije prihvatni uzorak i ostaje u logovima. Pri analizi oko 11 sati tri NTP uzorka pokazuju **37–40 ms**; to nije kontinuirano mjerenje niti usporedba s brokerovim satom.

Zamrznuta je kopija podataka za **08:32–09:58 UTC (09:32–10:58 Zagreb)**, bez restarta kolektora. Time su isključene korekcija sata, početni reconnecti i prva puna minuta nakon oporavka. Provjera **1.908 Parquet datoteka / 173.794 reda** prolazi sve hashove. U točnom rasponu nalazi se **173.608 quote događaja / 86.804 potpuna para**, jedna callback sesija, bez nepotpunih parova, future/stale kotacija ili resetiranja audita. Rubne datoteke sadrže nešto događaja izvan raspona i audit ih filtrira.

- 5s: **1.031/1.031** finalnih barova, **1.006** frameova s najmanje 26 barova i spremnim cjenovnim featureima.
- 15s: **343/343** finalnih barova, **318** takvih frameova.
- SQLite u intervalu: **0 coverage gapova, 0 dropova, 0 quality incidenata**. Operativnih naloga, izvršenja, tradeova, rezervacija i modela i dalje je nula.

Log daje **85 minutnih tick prozora / 172.280 događaja**; njihove granice nisu iste kao točan audit raspon. Nema processing/storage grešaka, source-age >2 s ni negativnih queue clock delta. **17/85** prozora ipak ima pipeline maksimum iznad 250 ms.

| Mjera | Petak 20.11., 105 min | Ponedjeljak 23.11., 86 min | Prihvatni prag |
| --- | ---: | ---: | ---: |
| Najviši minutni pipeline p99, ms | 11,56 | 11,56 | ≤50 |
| Pipeline maksimum, ms | 1.883,22 | **1.915,50** | ≤250 |
| QualitySave maksimum, ms | 1.882,60 | **1.914,67** | unutar pipelinea |
| Monotoni queue maksimum, ms | 1.897,14 | **1.942,36** | ≤500 |
| Flush maksimum, ms | 1.263,66 | 358,02 | ≤2.000 |
| Enqueue-to-write maksimum, ms | 6.272,27 | 5.446,65 | ≤7.500 |

Najviši minutni queue p99 također ne prolazi: **1.806,64 ms**, prag 100 ms. Najveći CPU je 0,521% cijelog računala. Najsporiji pipeline počinje u **09:26:39.789 UTC**; pripadajući UPDATE `MarketDataStreamStateRecords` ima ReaderLifetime **1.912,104 ms**, gotovo cijelo QualitySave trajanje. U rasponu postoji 19 ReaderLifetime, 9 Commit, 8 Execute i 4 Begin sporih SQL upozorenja; to nisu nužno neovisni zastoji i brojevi se ne zbrajaju kao broj jedinstvenih incidenata.

**Zaključak:** kompaktni manifest nije uklonio duga SQLite čekanja. Kraći flush u ovom uzorku nije dokaz uzročnog poboljšanja jer se razlikuju trajanje sesije, količina/ritam kotacija i inventar. Nova sesija ima isti SQL timing obrazac kao raniji storage problem; nema novog ETL-a kojim bi se svaki današnji outlier zasebno pripisao NVMe-u. **N3 ne prolazi prihvatne pragove.** Offline agregati jesu potpuni, ali ovo nije live feature/signal paritet, novi trading replay ili potvrda profitabilnosti.

### Sljedeći kontrolirani pokus uz stvarne kotacije

Računalo je na mrežnom napajanju, aktivan je izvorni Balanced plan (primarna NVMe AC tolerancija 15 ms). Postojeći provjereni `scripts/test-nvme-power.ps1` spreman je za **20 minuta**, uz isti PID i aktivni feed. Korisnik ga mora pokrenuti u administratorskom PowerShellu. Nakon automatskog povratka izvornog plana ostaviti još 20 minuta aktivnog prikupljanja. Usporediti potpune minute prije/tijekom/poslije, izostaviti rubne minute i zabilježiti promjenu quote ratea, sve repove latencije i integritet. Tijekom testa ne pokretati WPR, build, audit ili replay. Ni povoljan dvadesetominutni rezultat sam ne zamjenjuje prihvatnu sesiju od barem 60 minuta. Petkov izolirani SQLite test bez feeda ostaje koristan prethodni dokaz, ali nije ovaj pokus. **Naknadno dovršeno istog dana; rezultat je u sljedećem odjeljku.**

Ova dopuna mijenja samo dokumentaciju/dokaze. Kolektor ostaje aktivan s istom verzijom i zabranom naloga, bez promjena SQLite trajnosti ili quality pragova. Dva testa izvještaja prolaze; audit je izvršen iz već provjerenog buildu s 782 testa. Ne navoditi novi lokalni full-suite run: kod nije promijenjen. [Strukturirani rezultat](evidence/n3-day-session-2026-11-23.json); lokalni log, snapshot, audit i hashovi su u `TestResults/n3-day-20261123`.

## NVMe usporedba uz aktivni feed — 23.11.2026.

Korisnik je pokrenuo postojeću reverzibilnu skriptu na 20 minuta. Test traje **10:23:29.649–10:43:30.452 UTC (11:23:29–11:43:30 Zagreb)**. Potvrđene su AC NVMe tolerancije **0/0 ms**, uz nepromijenjene DC 50/100 ms. Skripta je automatski vratila izvorni Balanced plan i AC **15/100 ms**, uklonila svoju privremenu kopiju i završila bez greške. Kolektor **PID 2440** nije restartan. Povratno prikupljanje trajalo je barem do **11:03:30 UTC (12:03:30 Zagreb)**.

Lagane provjere jednom u minuti potvrđuju mrežno napajanje, aktivnu pretplatu i nepromijenjen broj reconnectova 33. Tijekom mjerenja nisu pokretani lokalni build, audit, replay ili WPR; dva puta pročitana je mala završna sekcija postojećeg loga. Statusne HTTP provjere stvaraju uobičajene log zapise i nisu potpuno bez utjecaja na opterećenje. Nema novog ETL-a niti dokaza da svaki konkretni zastoj pripada istom nižem storage mehanizmu kao petkom.

Iz svake dvadesetominutne faze isključena je prva i zadnja minuta. Zatim su uzeti samo **cijeli reporting prozori** čiji početak (`AsOfUtc − ElapsedSeconds`) i kraj ulaze u preostali raspon: **17 tick prozora i 16 storage prozora po fazi**. Tick trajanje dolazi iz log zaglavlja, storage trajanje iz JSON metrike. Ista stroža selekcija na ranijem jutarnjem uzorku daje 84 prozora / 16 sporih minuta, naspram ranijih 85/17 po samom vremenu izvještaja; izvorni raniji izvještaj nije prepisan. Kvantili ostaju maksimumi minutnih gornjih granica, ne globalni percentili.

| Mjera | Raniji Balanced (A0) | NVMe AC 0/0 (B) | Vraćeni Balanced (A2) |
| --- | ---: | ---: | ---: |
| Potpuni tick prozori | 84 | 17 | 17 |
| Quote događaji u tim prozorima | 168.933 | 23.094 | 25.414 |
| Događaji/s | 33,30 | 22,47 | 24,70 |
| Pipeline maksimum, ms | 1.915,50 | **985,98** | **908,59** |
| QualitySave maksimum, ms | 1.914,67 | **985,19** | **907,53** |
| Monotoni queue maksimum, ms | 1.942,36 | **1.046,63** | **919,53** |
| Najviši minutni pipeline p99, ms | 11,56 | 3,68 | 12,72 |
| Najviši minutni queue p99, ms | 1.806,64 | **1.019,80** | **919,53** |
| Pipeline minute >250 ms | 16 | **2** | **3** |
| Flush maksimum, ms | 358,02 | 224,28 | 1.097,10 |
| Enqueue-to-write maksimum, ms | 5.446,65 | 5.330,93 | 6.216,67 |

**Obje faze ne prolaze N3:** pipeline maksimum, queue maksimum i queue p99 prelaze unaprijed definirane pragove. Najsporiji B događaj započinje u **10:35:06.112 UTC** i gotovo cijelih 986 ms provodi u QualitySave. Najsporiji A2 događaj počinje u **10:52:17.583 UTC**, uz 907,53 ms QualitySave. Nema processing/storage grešaka, source-age >2 s ni negativnih queue delta u odabranim prozorima. Četiri spora SQL upozorenja u svakoj eksperimentalnoj fazi nisu četiri nužno neovisna storage incidenta.

Naknadno zamrznut cijeli 40-minutni raspon ima **876 provjerenih datoteka / 56.946 redaka**, od čega se **56.788 quote događaja / 28.394 potpuna para** nalazi unutar zadanih granica. Potvrđeno je svih **479 očekivanih 5s barova**, s **454** framea spremna za cjenovne featuree; 15s ima **159/159** barova i **134** takva framea. SQLite nema coverage gapova, dropova ili quality incidenata u rasponu. Nalozi, izvršenja, tradeovi, rezervacije i modeli ostaju nula. Završni NTP uzorci odstupaju 35–43 ms. Ovo je audit spremljenih podataka, ne potvrda live signalnog vremena ili paper izvršenja.

**Zaključak:** postavljanje tih dviju NVMe tolerancija na 0 nije uklonilo zastoje. Manji maksimum u odnosu na jutro nije dovoljan za pripisivanje poboljšanja postavkama: i povratna faza ima manji maksimum, tržišni tok je slabiji, a uzorci su kratki i sekvencijalni. Nisu ispitani svi PCIe/driver/firmware mehanizmi, pa rezultat ne isključuje svaku hipotezu napajanja. **Nema osnove za trajnu promjenu plana. N3 ostaje otvoren.**

Sljedeći programski korak je pregled i priprema ciljane promjene blokirajućeg spremanja izvedenog quality stanja: sada svaki događaj čeka `SaveChangesAsync` prije nastavka pipelinea. Prije implementacije treba eksplicitno odrediti redoslijed, ponašanje nakon restarta, ograničenje reda, greške i trenutačnu blokadu neispravnih podataka. Trajnost naloga/pozicija, sirove kotacije i incidenti ostaju zaštićeni; ne uvoditi neograničeno pozadinsko spremanje niti popuštati pragove da bi test prošao. U trenutku ove NVMe usporedbe promjena još nije bila implementirana; naknadna implementacija opisana je u sljedećem odjeljku i ne zatvara istragu drivera/firmwarea.

[Strukturirani rezultat i hashovi](evidence/n3-live-nvme-comparison-2026-11-23.json); lokalni artefakti `TestResults/n3-live-power-20261123`. Ova dopuna mijenja samo dokaze/status, bez novog deploya ili naloga. Kolektor ostaje na izvornom planu. N4 nije započet.

## Periodično spremanje quality stanja — 23.11.2026.

Implementirana je ciljana promjena izvedenog `MarketDataStreamStateRecords` stanja, uključena samo u `ForexCollection` profilu. `QualityStateCheckpointMilliseconds=1000` spaja zdrava ažuriranja u jedan trenutni zapis po streamu. Zadana vrijednost ostaje **0**. Aktivacija zahtijeva AnalysisOnly, isključeno trgovanje, isključeno FX paper izvršavanje i isključen live. Paper/live konfiguracija ostaje na sinkronom spremanju svakog događaja; promjena načina rada tijekom procesa blokira checkpoint put i zahtijeva restart.

Svaki događaj i dalje prolazi postojeće provjere vremena, redoslijeda i kvalitete prije nastavka pipelinea. Najnovije stanje dostupno je iz memorije kroz quality servis; rollout dodatno odbija nezdravo trenutno stanje, čak i ako je stariji SQLite zapis zdrav. Nisu promijenjeni pragovi stale/future kotacija, algoritam agregacije, sirovi Parquet zapisi, order/position trajnost ili modeli. Zdravi live `IBKR.TickByTick` događaji bez eksplicitnog sequence broja jedini se mogu spojiti. Prvi watermark, quality incidenti, događaji s sequence brojem i drugi izvori ostaju sinkroni. Bar put ostaje nepromijenjen.

Memorija drži najviše tri fiksna stanja po konfiguriranom instrumentu i najviše jedan nespremljen incident po streamu; nema reda zdravih događaja koji raste sa sesijom. Worker hvata kratku kopiju pod stream lockom i sprema izvan njega, uz jednog serializiranog writera. Starija kopija ne može prepisati noviju spremljenu verziju niti poništiti noviju grešku. Incident i stanje spremaju se atomarno. Sukob s drugim writerom ili nejasan rezultat prethodnog commita ne prepisuje bazu: tok ostaje blokiran do razrješenja/restarta. Početi zapis dovršava se i pri otkazivanju; host zadržava svoj ukupni rok završetka.

Neuspjeli checkpoint ili pending starost preko `QualityStateMaximumLagMilliseconds=5000` blokira sljedeću procjenu prije prihvata događaja. Worker pokušava ponovno; collector koristi postojeće gap/reset/reconnect ponašanje. Starost je monotona i ne skriva se pomakom Windows sata. `/api/market-data/quality-persistence` i minutni `Quality checkpoint` log prikazuju pending/failed streamove, broj spremljenih ažuriranja, posljednji i najveći uspješni flush te najveću opaženu pending starost. Maksimumi vrijede za trenutni proces. Ovo su odvojene mjere od trajanja obrade pojedine kotacije.

Uredno gašenje prvo zaustavlja proizvođače, drenira dataset, a zatim sprema zadnje quality stanje. Nagli prekid može izgubiti nespremljeni **izvedeni** rep (uobičajeno do intervala, uz prihvat blokiran nakon granice kašnjenja); ne tvrdi se da svaki quality događaj ima zaseban trajan zapis. Postojeća Parquet buffer trajnost nije pojačana ovom promjenom. Restart konzervativno označava coverage od **najstarijeg** trajnog bid/ask/trade watermarka instrumenta, ne od najnovijeg, i ponovno zagrijava agregate. To može označiti veći raspon nego što stvarno nedostaje, ali ne proglašava nespremljeni rep potpunim.

Provjera: **802/802 Release testa**, obvezni IBKR publish i missing/changed-DLL guards prolaze. Novi testovi uključuju usporen/otkazan/neuspjeli zapis, starije snapshotove, retry incidenta bez duplikata, vanjskog writera, monotono kašnjenje, uredan i nagli restart, različite instrumente/kindove, siguran fallback za trading te rollout blokadu. Paritet provjerava iste quality procjene i latest quote prikaze; FX test s 320 kotacija daje iste 5s agregate na oba puta i više od 26 barova za warmup. To nije puna live signal/model/order parity potvrda.

Kolektor je dva puta planski uredno restartan radi deploya i završnog konzervativnog restart watermarka. Završni proces koristi hash testiranog DLL-a; read-only API, isključeno trgovanje i automatski signali potvrđeni su pri startu. Plan napajanja nije mijenjan. Kratki stvarni smoke rezultat i hashovi priloženi su u [strukturiranom dokazu](evidence/n3-quality-checkpoints-2026-11-23.json).

Kratka provjera konačne verzije (PID 14608, start **12:43:07 Zagreb**) ima četiri minutna latency izvještaja završena između 12:46 i 12:50: **4.318 događaja**, pipeline max **0,5734 ms**, najviši minutni pipeline p99 **0,1311 ms**, queue max **4,4531 ms** / p99 **1,4204 ms**, dataset flush max **252,333 ms**, enqueue-to-write max **5.266,932 ms**. Nema processing/storage grešaka, negativnih queue delta ili source-age >2 s. Pragovi u tom kratkom uzorku prolaze, ali nedostaje najmanje 60 prozora. Healthy quality read/save faze nemaju uzorke jer više nisu dio svakog ticka; to nije mjerenje nultog trajanja SQLitea.

Pozadinski quality flush u istoj sesiji stvarno doseže **983,688 ms**, pending starost **1.609,139 ms** (ispod 5 s); nijedan opaženi minutni status nije failed. Broj spremljenih stream ažuriranja raste s 194 na 594 između 12:45:11 i 12:49:15. To pokazuje da usporeni pozadinski zapis u ovom uzorku nije blokirao zdravu quote putanju; ne dokazuje da se duži zastoj neće ponoviti ili da svi drugi SQLite korisnici ostaju brzi.

Zamrznut zaseban quote raspon **12:45:15–12:49:15 Zagreb** ima 86 hash-provjerenih datoteka / 4.424 manifest retka, od čega 4.362 quote događaja / **2.181 potpuni par** unutar granica. Potvrđeno je svih **47/47** finalnih 5s barova i **22** zagrijana framea (15s: 15/15 barova, prekratko za warmup). Nema stale/future/nepotpunih parova, coverage gapova, dropova ili quality incidenata. Nalozi, izvršenja, tradeovi, rezervacije i modeli u operativnoj bazi ostaju nula. Granice minutnih latency prozora nisu identične granicama quote audita, pa broj događaja nije uspoređen kao da je isti uzorak. Naknadni NTP uzorci odstupaju 47,6–48,6 ms; Balanced plan ostaje aktivan.

**N3 ostaje otvoren.** Potrebna je nova reprezentativna sesija od najmanje 60 minuta nakon startup zagrijavanja, s istim pipeline/queue/storage pragovima i provjerom gapova/dropova. Fizičko SQLite/NVMe čekanje nije proglašeno riješenim; smanjen je broj zapisa i blokiranje zdrave collection putanje. Latencija paper izvršavanja, potpuni feature/signal paritet, FX-12 i 25/30/31 ostaju zasebno otvoreni. N4 nije započet; nema naloga ni model approvala.

## Prihvatna sesija i paritet — 23.11.2026.

**N3 je završen u opsegu prikupljanja EUR/USD za istraživanje (AnalysisOnly).** Dnevna sesija nakon popravka prolazi unaprijed postavljene pragove, a nepromijenjeni rezultati obrade potvrđeni su na stvarnim kotacijama i kontroliranom prihvaćenom signalu. Ovo nije tvrdnja da je fizički SSD problem uklonjen niti odobrenje paper/live izvršavanja. Paper/live zadržava per-event trajnost i njegovu latenciju treba zasebno provjeriti u N4/prije naloga. FX-12 i 25/30/31 ostaju otvoreni. N4 nije započet.

Isti kolektor **PID 14608**, pokrenut 12:43:07 Zagreb, ostao je aktivan bez restarta/reconnecta. Prihvatni quote raspon je **12:45:15–13:55:00 Zagreb** (69 min 45 s), nakon startup zagrijavanja. Analizirana su **69** tick i storage minutna izvještaja završena 12:46–13:55; njihove granice nisu identične quote auditu. Prvih nekoliko minuta uključuje raniji kratki audit/čitanje logova i pripremu commita, bez ponovnog builda kolektora; naknadni veliki audit, parity i testovi pokrenuti su nakon kraja ovog raspona. Nije pokrenut WPR niti mijenjan Balanced plan.

| Mjera | Opaženo | Zadani prag |
| --- | ---: | ---: |
| Događaji u latency prozorima | 144.960 | ≥60 aktivnih minutnih prozora |
| Najviši minutni pipeline p99 | 0,1442 ms | ≤50 ms |
| Pipeline maksimum | 45,7699 ms | ≤250 ms |
| Najviši minutni monotoni queue p99 | 39,7788 ms | ≤100 ms |
| Monotoni queue maksimum | 40,7272 ms | ≤500 ms |
| Dataset flush maksimum | 653,3832 ms | ≤2.000 ms |
| Enqueue-to-write maksimum | 5.655,5523 ms | ≤7.500 ms |
| Processing/storage greške, dropovi | 0 | 0 |

Nema source-age >2 s niti negativnih queue clock delta u log prozorima. Najsporija obrada u 13:33:01,900 Zagreb ima 45,7086 ms u `QualityAssess`, bez inline quality čitanja/spremanja. Ne pripisujemo taj ispodpragovni zastoj određenom GC/OS uzroku bez snimke. Pozadinski checkpoint doseže **1.996,134 ms**, a opažena pending starost **2.709,769 ms**, ispod 5 s. Svih 69 checkpoint statusa prihvaća događaje i nema failed streamova. Commit od **1.993,714 ms u 13:08:25,128 Zagreb** pokriva gotovo cijeli najveći checkpoint zastoj. Postoje i sporiji rollout INSERT/research SELECT pozivi: ovo je dokaz odvajanja zdrave quote putanje od izvedenog quality spremanja, ne uklanjanja svih SQL čekanja. Nema razloga mijenjati trajnost baze ili postavke napajanja.

Zamrznuto i hash-provjereno **1.536 datoteka / 146.260 manifest redaka** sadrži **146.094 quote događaja / 73.047 potpunih parova** unutar granica, jednu callback sesiju i nula nepotpunih/stale parova. Svih **836/836** finalnih 5s barova i **278/278** 15s barova postoji; **811** odnosno **253** framea imaju zagrijane cjenovne featuree. Nema praznih/potisnutih prozora, coverage gapova, dropova ili quality incidenata. Postoje 84 pojedinačne kotacije s brokerovim vremenom do **30,0252 ms** ispred primitka, unutar nepromijenjene 250ms tolerancije; nisu obrisane ni prepravljene. Naknadni Windows status je sinkroniziran, NTP uzorci pokazuju **52,2–53,5 ms** odstupanja. To nije kontinuirano mjerenje brokerova sata.

Na istom snapshotu novi izolirani alat `scripts/QualityParity` uspoređuje per-event i checkpoint servis kroz zasebne SQLite baze u memoriji. Svih 146.094 assessmenta mora biti jednako i odgovarati snimljenom quality statusu. Uspoređuju se agregati, svaki novi feature frame na vremenu dostupnosti bara, puni pattern/signal output, identitet signala i konačno durable quality stanje. Jedino se nasumični trace `CorrelationId` izuzima; deterministic `SignalId`, cijene, verzije, uvjeti, scoreovi i svi razlozi odluka ostaju uspoređeni. Potpuni sekvencijski hash odluka mora biti jednak. Usporedba daje 836 5s i 278 15s feature frameova (1.064 zagrijana), 836 signalnih batchova, 8.360 pattern evaluacija i 232 pattern kandidata, uz identičan hash odluka. Operativna konfiguracija i njezina prazna approval polja ostaju nepromijenjeni, pa se očekuje nula prihvaćenih signala; dokaz ne koristi umjetno odobrenje stvarne strategije.

Zasebni regresijski test `QualityCheckpointsPreserveAcceptedSignalAndDurableCooldownAcrossTriggerRestart` koristi kontrolirani pattern i dvije izolirane baze na disku: oba quality puta daju isti prihvaćeni signal, iste featuree i 290 trajnih odluka, a nakon restarta signalnog servisa jednako blokiraju duplikat i novi signal unutar cooldowna. Nema naloga. Time se provjera ne svodi na usporedbu dvaju praznih lista signala. Model inferencija i stvarni order/fill lifecycle nisu dio ovog dokaza.

Dokazi i hashovi: [prihvatna sesija](evidence/n3-checkpoint-session-2026-11-23.json). Lokalni artefakti: `TestResults/n3-checkpoint-session-20261123`. **803/803 Release testa**, IBKR publish/missing/changed-DLL guards i build offline dijagnostike prolaze. CI dodatno gradi dijagnostički alat. Ovaj korak dodaje provjeru, test i dokumentaciju; produkcijski kod/konfiguracija, kolektor, baza i odobrenja nisu mijenjani. Nalozi, izvršenja, tradeovi, rezervacije i modeli ostaju nula.

Preostalo za sljedeće točke: stvarno vremensko ponašanje timer/model signalnog toka, trajnost i latencija izvršavanja pod SQL zastojem, puni brokerski paper ciklus te višednevna strategijska evaluacija. Ovaj prolaz ne dokazuje profitabilnost. Ponoviti collection mjerenje ako se profil/opterećenje promijeni ili se pojave novi prekidi.

## Rast manifesta i odvojena SQLite kašnjenja — 10.12.2026.

**Potvrđen je zaseban skalirajući trošak u Parquet writeru.** Aktivni `_manifest.json` u 19:38 ima **125.061.454 bajta**. Do 19:30 log bilježi **237.129 datoteka**, naspram 11.899–30.701 tijekom 23.11. Postojeći `WriteBatchAsync` pri svakom trajnom batchu učitava cijeli JSON, dodaje novi unos, sortira cijeli inventar, serijalizira ga u privremenu datoteku s WriteThrough, ponovno računa SHA-256 i zamjenjuje manifest/hash. To se događa i kada batch sadrži samo mali broj novih kotacija. Ranije uklanjanje uvlačenja JSON-a smanjilo je veličinu, ali nije uklonilo taj obrazac.

### Stvarna mjerenja prije dijagnostičkog opterećenja

Za **10.12. 00:00–19:30 Zagreb** (raspon završava prije novog benchmarka) postoje **1.077 storage prozora / 10.539 flushova**, bez storage failures. Enqueue-to-durable maksimum je **13,44 s**, a lokalni monotoni red **1,27 s**; N3 ne prolazi. Posebni SQL logovi dosežu **2.021,69 ms** i ne proglašavaju se riješenima.

Od svakog storage prozora već se logira jedan najsporiji flush sa svojim fazama. U tih **1.077 odabranih flushova**, ukupno čitanje i zapis manifesta čine **80,13% zbroja njihova vremena**. To nije udio svih flushova niti globalni p99; nisu zbrojeni nepovezani maksimumi različitih histograma. Medijan ovog odabranog podskupa je 1.517,82 ms.

Najsporiji zabilježeni flush u 17:27:15 traje **7.021,48 ms** za 115 redaka: manifest read **539,23 ms**, manifest write **5.378,62 ms**, Parquet serialize **77,76 ms**, gate **0,0008 ms**. Ostatak vremena nije obuhvaćen navedenim fazama (npr. sortiranje, hash datoteke i drugi troškovi). Poziv Parquet writera ne izvršava SQLite; zajedničko opterećenje diska/GC-a može povezati pojave, ali ti fazni logovi ne dokazuju uzrok fizičkih SQL outliera.

Povijesna usporedba najsporijeg flusha po prozoru:

| Lokalni dan | Broj manifest datoteka, min–max iz loga | Medijan odabranih flushova | Udio manifest read + write |
| --- | ---: | ---: | ---: |
| 23.11. | 11.899–30.701 | 222 ms | 66,44% |
| 8.12. | 180.911–206.583 | 2.413 ms | 86,79% |
| 9.12. | 206.584–214.906 | 1.105 ms | 81,19% |
| 10.12. do 19:30 | 214.907–237.129 | 1.518 ms | 80,13% |

Dani nisu kontrolirani eksperimenti: razlikuju se opterećenje, promet, prekidi i verzije/runtime. Sama tablica ne dokazuje uzročnost.

### Izolirani sintetički test postojećeg writera

Dodana je [ponovljiva dijagnostika](../scripts/ManifestWriteBenchmark/README.md) koja poziva **isti produkcijski `ParquetMarketDatasetStore.WriteBatchAsync`**. Ne koristi SQLite, TWS, stvarne cijene, rezervirane skupove ili novi simulator. Jedan neprijavljeni slučaj zagrijava JIT/Parquet; za svaku veličinu inventara mjeri se tri puta isti oblik batcha od 100 sintetičkih bid/ask događaja. Svaki poziv stvara novu mapu u TestResults.

| Unosi prije prvog batcha | Početni manifest | Medijan zapisa | Min–max | Medijan alociranih bajtova po zapisu |
| --- | ---: | ---: | ---: | ---: |
| 1.000 | 0,52 MB | **35,95 ms** | 35,75–37,73 ms | 2,35 MB |
| 25.000 | 13,00 MB | **330,94 ms** | 233,93–484,58 ms | 21,07 MB |
| 250.000 | 130,00 MB | **1.497,81 ms** | 1.212,11–1.916,46 ms | 195,45 MB |

Veliki inventar u ovom mjerenju daje približno **42 puta** dulji medijan za isti broj novih događaja, bez ijednog SQLite poziva. To je konkretan dokaz troška rasta manifesta. Nije izolirani test SSD-a: cache je topao, slučajevi su sekvencijalni, a kolektor i ostatak računala rade istodobno. Alokacije nisu resident memory. Rezultati ne dokazuju da je manifest jedini uzrok svih queue/SQL outliera.

Seed inventar namjerno ima reference bez fizičkih starih Parquet datoteka; **output nije valjan replay/trening dataset** i tako je označen. Provjereni su rezultati devet stvarnih append poziva i hash svakog novog manifesta, ne integritet nepostojećih seed datoteka. Prvi exploratory run ostaje lokalno sačuvan; objavljeni rezultat ponovljen je nakon preciznijeg ograničavanja GC brojila na sam zapis, prije zasebne hash provjere.

### Implementirano i preostalo

Proširen je postojeći `analyze-collection-latency.py` sa `storageAttribution` i zasebnim maksimumom usporenih SQL operacija. Dodan je test koji provjerava uparivanje faza iz istog flusha i deduplikaciju logova. **3/3 testa izvještaja i 4/4 postojeća Parquet store testa prolaze**; benchmark build ima nula upozorenja/grešaka, tri nevaljana/osjetljiva argumenta odbijena su prije stvaranja outputa. CI dobiva mali 10/20-entry smoke test bez performansnog praga. Potpuni postojeći CI ostaje odvojen od lokalnog ciljanog testa.

**Produkcijski writer još nije promijenjen.** Sljedeća ciljana optimizacija treba ukloniti cjelovito čitanje/sortiranje/pisanje globalnog manifesta iz svakog append-a, primjerice malim nepromjenjivim zapisima novih datoteka i periodičnim checkpointom. Nije dovoljno samo povećati flush interval, smanjiti zaštitu trajnosti ili sakriti prekide. Promjena mora sačuvati stari format i javni dataset API, atomsku vidljivost snapshotova, SHA-256 provjere, idempotenciju, oporavak nakon prekida na svakom koraku i nepromijenjene replay/feature rezultate za stock i FX. Prvo se provjerava na izoliranom skupu, bez migracije aktivnog izvora kao nuspojave.

Nakon toga slijedi odvojeni deploy i nova reprezentativna ≥60-minutna prihvatna sesija prema istim pragovima. **N3 nije završen**, a fizički SQLite zastoji ostaju zaseban predmet provjere.

Kolektor PID 16096, trading način, automatski oporavak, brokerska pravila i N5 v6 nisu mijenjani. Feed je nakon dijagnostike Healthy; nema naloga/modela. Rezervirani validacijski/holdout ishodi nisu čitani. [Strukturirani dokaz](evidence/n3-manifest-growth-2026-12-10.json) veže logove, uzorkovanje, benchmark i ograničenja; lokalni artefakti su u `TestResults/n3-manifest-20261210` i navedenom benchmark outputu.

## Opt-in journal optimizacija — 10.12.2026. navečer

Implementiran je mali atomski manifest head s nepromjenjivim delta zapisima i
periodičnim punim checkpointom. Zadano je isključen; **aktivni kolektor nije
restartan, objavljen niti migriran**. Detalji formata, oporavka, kompatibilnosti i
granica trajnosti nalaze se u [protokolu](MANIFEST_JOURNAL.md).

Writer više ne mora pri svakom journal append-u čitati, sortirati i prepisivati
cijeli inventar. Ponavljanje nakon prekida između objave Parqueta i manifesta
sada uspoređuje kanonski sadržaj i dodaje nedostajući unos; prije je postojeća
neindeksirana datoteka mogla biti trajno preskočena. Hashovi, izvorna vremena i
pravila kvalitete ostaju sačuvani. Stari dataset format radi i dalje; postojeći
ModelOps snapshot izvozi legacy format iz oba izvora, a derived FX skupovi ostaju
nepromjenjivi. Nema novog replay simulatora niti promjene istraživačkih kriterija.

### Završna usporedba istog produkcijskog binarnog koda

Svaka brojka za običan zapis je medijan tri sintetička batcha od 100 događaja.
Pretvorba i checkpoint mjereni su zasebno, jednom po veličini. Nema SQLitea,
brokerske veze ili stvarnih/rezerviranih cijena; provjere cijele generacije i hashova
izvan su mjerenog zapisa. Lokalni Windows/.NET 10.0.405, topao cache; kolektor i
drugi procesi dijele resurse. Nema istodobnog testnog treninga za ove završne probe.

| Inventar | Legacy zapis | Journal append | Početna pretvorba | Puni checkpoint |
| ---: | ---: | ---: | ---: | ---: |
| 1.000 | 63,18 ms | 31,63 ms | 55,24 ms | 81,57 ms |
| 25.000 | 267,53 ms | 52,68 ms | 452,87 ms | 385,06 ms |
| 250.000 | **1.303,88 ms** | **39,49 ms** | **1.450,31 ms** | **1.675,24 ms** |

Na 250.000 unosa medijan običnog zapisa je oko **33 puta manji**; raspon journal
append-a 33,60–40,03 ms, legacy 1.260,72–2.111,05 ms. Medijan alokacija po append-u
pada s **203,02 MB na 1,51 MB**. Međutim, pretvorba alocira **704,62 MB**, a checkpoint
**781,82 MB** (ukupne alokacije, ne vršna rezidentna memorija). Checkpoint i hladni
start ostaju O(inventar), cache zadržava inventar, a stari metadata checkpointi se
namjerno ne brišu. To su stvarna memorijska/diskovna i povremena latencijska
ograničenja, ne dokaz potpunog uklanjanja N3 zastoja.

Oba završna benchmark izvještaja koriste Infrastructure SHA-256
`09246B79510AF771CA09375B77F1287791A656FDF2C91839565B03CC145B2EA0`:
`TestResults/manifest-write-benchmark/40ddf2f98a5b489da9d109e77e0de8f0/report.json`
(legacy) i `6eb6cea816f54b72a8be064dfe271e3d/report.json` (journal).
Svi **24 mjerena zapisa** daju očekivane brojeve novih datoteka/redaka i provjerene
generacije manifesta. Seed reference nemaju fizičke stare datoteke: izlazi su
isključivo benchmark, nikada replay/trening skupovi.

### Provjere i preostali prihvat

Nove provjere obuhvaćaju prekid i ponovno pokretanje writera prije/poslije objave,
otkazivanje, istodobne writere/capture, korumpirane/nedostajuće metapodatke i
Parquet, stare pinned generacije, prijelaz legacy → journal i legacy snapshot.
Windows test je otkrio prolaznu zabranu zamjene head-a pri konkurentnom čitanju;
zamjena sada koristi File.Replace i ograničeni retry. Čitanje izravno otvara head
umjesto File.Exists (koji može vratiti false zbog sharing greške); nedostajući
journal head uz postojeće metapodatke jest greška integriteta, nikada valjan
prazan skup. Trajna greška objave ostavlja stari head.

Stock feature vrijednosti identične su prije/poslije Parquet round-tripa u oba
formata. Sintetički FX replay ima identične signale, fillove, izlaze i troškove.
Kod jednakih particija identični su i input/output hashovi; različite particije
opravdano mijenjaju hash provenijencije, ali ne rezultate trgovanja. Sve koristi
postojeći engine i privremene baze. [Strukturirani dokaz](evidence/n3-manifest-journal-2026-12-10.json)
sadrži konačne testne rezultate, hashove i ograničenja.

**N3 ostaje otvoren.** Slijede zasebna kontrolirana aktivacija i najmanje 60 minuta
reprezentativnog prihvata s istim pragovima, uz mjerenje checkpointa/hladnog starta
i neovisnih SQLite outliera. N5 v6, stare rezervacije, pravila, odobrenja modela i
trading način nisu mijenjani; stvarni broker order/fill ciklus nije testiran.

Konačni provjereni scope: **924/924 Release solution testova**, od toga 39 ciljanih
(30 journal, pet stock/store i četiri snapshot); održavani Strategy postupak
**264/264**, Python runner **5/5**, IBKR publish i negative DLL guardovi prolaze.
Release build ima nula upozorenja/grešaka. Prethodna neuspjela konkurentna proba
sačuvana je lokalno; konačni izvještaji vežu ispravljeni binarni kod i stvarne
rezultate. Sam proces testiranja/builda nije mijenjao runtime niti slao naloge.

## Kontrolirano uključivanje — 10.12.2026.

Korisnik je izričito odobrio uključivanje optimizacije i početak N3 mjerenja,
bez naloga ili promjene N5 rezervacije. Objavljen je provjereni kod `9f10862`,
Infrastructure SHA-256 `09246B79510AF771CA09375B77F1287791A656FDF2C91839565B03CC145B2EA0`.
Nije bilo novih promjena produkcijskog koda niti ponovnog treninga.

- Recovery je privremeno pauziran markerom. Stari PID **16096** dobio je Ctrl+C
  samo u svojoj provjerenoj konzoli u **22:39:34 Zagreb**, uz potvrđen Application
  stopped. Nije korišteno prisilno gašenje kolektora ni TWS-a.
- Sačuvani su stara aplikacija/profili, manifest i SHA-256 te zatvorena SQLite baza
  od **14.167.080.960 bajtova**. Kopija baze hashom je jednaka izvorniku:
  `45C5BE92D9587DCEE9EE98EED4F69A7922AB3844788983FCBA318156FCF25A1B`.
  Backup je lokalno u
  `C:\PrivateGit\aiTradingBot\data\eurusd-collection\deployment-backups\20261210-223934`.
  Nema runtime podataka ili tajni u Gitu.
- Nova aplikacija pokrenuta je u **22:42:57**, PID **25628**, istim launcherom i
  sa svih šest zabrana: read-only API, trading disabled, AnalysisOnly, live disabled,
  FX paper execution disabled i automatic paper signals disabled. Jedine promjene
  profila su `DatasetStorage.UseManifestJournal=true` i
  `ManifestJournalCheckpointBatches=4096`; ostatak JSON postavki semantički je
  jednak, NLog byte-identičan. Recovery je vraćen; stvarni zakazani pozivi ponovno
  daju Healthy/rezultat 0 bez duplikata.
- Početna konverzija završila je u 22:43:07, najsporiji startup flush **1.947,23 ms**.
  To nije redovna prihvatna minuta niti opažanje periodičnog checkpointa. Head je
  smanjen na oko **635 bajtova**; privatni cache i puni checkpoint i dalje postoje.
- Proizvodni `CaptureManifestAsync` provjerio je journal metapodatke i sačuvao
  jednu generaciju. Svih **240.789 prethodnih unosa** ostalo je identično. Zasebna
  ograničena paralelna SHA-256 provjera svih **240.923 fizičkih datoteka** te
  generacije završila je u **22:56:42**, bez grešaka; manifest navodi 20.225.582 retka.
  Ovo potvrđuje očuvanje/integritet, ne tržišnu kvalitetu svih povijesnih događaja.
  Ranija spora sekvencijalna read-only proba zaustavljena je; kolektor nije prekidan.
- Baza čuva nepoznatu tick pokrivenost **22:39:31–22:42:59** i FX reference warmup
  **22:42:59–22:43:05**. U te dvije faze DroppedEvents=0 nije dokaz da nedostajući
  tickovi ne postoje. Praznina nije nadomještena minutnim barovima niti izbrisana.
- Nula naloga, izvršenja, tradeova, numeričkih modela i odluka o modelima potvrđena
  je prije/poslije. Hashovi **svih šest N5 rezervacija** ostali su jednaki;
  v6 i dalje rezervira 14.–17.12. Nisu analizirani rezervirani ishodi strategija.

### Pokrenuto mjerenje i kasnija analiza

NLog već kontinuirano snima `collection-timing-v2`. Plan je lokalno spremljen u
`C:\PrivateGit\aiTradingBot\data\eurusd-collection\n3-journal-measurement-20261210.json`
i uz [dokaz aktivacije](evidence/n3-journal-deployment-2026-12-10.json).
Prikupljanje redovnog perioda počinje **22:59 Zagreb / 21:59 UTC**, više od dvije
minute nakon završetka intenzivne diskovne provjere. Za izvještaje koji su
vremenski označeni krajem minutnog prozora koristiti **od 22:00 UTC**, kako se ne
bi uključio prozor koji prelazi početnu granicu. Zadržati startup/provjeru i njihove
outliere u zasebnom izvještaju; ne sakrivati ih u prihvatu.

Pragovi su nepromijenjeni: pipeline p99/max **50/250 ms**, queue p99/max
**100/500 ms**, flush max **2.000 ms**, durable max **7.500 ms**; nula processing/
storage grešaka i queue dropova. Treba najmanje **60 aktivnih tick prozora**, samo
PID 25628, odvojena evidencija prekida i stvarni periodični checkpoint. Checkpoint
nije prisilno ubrzan niti je prag prilagođen promatranim rezultatima.

Ovo je večernja tehnička proba. Kalendar ima pauzu **23:00–23:15 Zagreb**, a TWS se
može odjaviti u **23:45**; korisnik tada mora ponovno dovršiti prijavu. Ne računati
samo 60 proteklih minuta kao 60 aktivnih minuta. Potrebna je i usporediva dnevna
sesija; trenutni početak mjerenja ne zatvara N3, N5 ili FX-12. Kolektor se ne gasi
automatski nakon mjerenja.

Referentnih **22:20–22:30 Zagreb**, prije zahvata, ima 10 tick prozora / 6.076
događaja, bez processing/storage grešaka. Flush max **2.080,99 ms**, durable max
**7.935,31 ms** prelaze pragove; to je referentni uzorak, ne kontrolirani dokaz
uzročnosti. Njegov PID 16096 ne smije se spojiti s novim mjerenjem.

Početni dijagnostički raspon **22:42:57–22:59 Zagreb** ima 15 prozora / **8.077
događaja**, bez processing/storage grešaka; pipeline max **31,79 ms**, queue max
**47,73 ms**, flush max **1.947,23 ms**, durable max **6.951,91 ms**. Ovaj raspon
uključuje startup i intenzivnu provjeru hashova, zato nije redovni prihvat iako
lokalni pragovi tog kratkog izvještaja prolaze. Izvještaj označen **23:00–23:02**
nema tick/storage prozora: nedostatan uzorak, ne prolaz. U **23:03** proces 25628
i recovery zadatak rade (rezultat 0), ali feed je `InvalidReference`: TWS tijekom
kalendarske pauze vraća L1 cijenu `-1`, koju bot odbija. Oporavak poslije pauze
još nije opažen. Journal head ima dubinu 166; periodični checkpoint još nije dosegnut.

Za kasniju analizu upotrijebiti postojeći `scripts/analyze-collection-latency.py`,
oba dnevna loga ako raspon prelazi ponoć, stvarni završetak i novu izlaznu datoteku.
Provjeriti `processIds`, broj aktivnih prozora i coverage/reconnect/drop zapise.
SQL repovi, razlika quote/source vremena te ponašanje punog checkpointa i hladnog
starta ostaju zasebne provjere. Ne pokretati teške backtestove/buildove u odabranom
redovnom mjernom periodu. Staru aplikaciju/manifest iz backupa ne vraćati preko
novih journal zapisa; za povratak starom readeru prvo treba očuvati cijelu novu
committed generaciju u kompatibilnom legacy snapshotu.

## Provjera oporavka i prvog uzorka — 11.12.2026.

Read-only provjera nakon korisnikove potvrde da TWS radi: kolektor je i dalje
PID **25628**, pokrenut 10.12. u 22:42:57 Zagreb. Nema novog publisha, restarta,
promjene runtime postavki ili model odobrenja. Svih šest command-line zabrana
izvršavanja prisutno je; recovery nije pauziran, zadatak daje rezultat 0. U 00:25
L1 i tick cijene slažu se, `Healthy / CanUsePrices=true`. Baza ima nula naloga,
izvršenja, tradeova, numeričkih modela i odluka. Svih šest rezervacija ima iste
hashove; v6 ostaje 14.–17.12. Pravila nisu mijenjana (ranije opažanje vrijedi do
11.12. u 09:16 Zagreb).

Oporavak nakon dnevne pauze potvrđen je u **23:15:53**, ali slijede dodatni
heartbeat prekidi 23:16–23:20 i 23:42–23:44. TWS prekid **23:45:01–00:23:05**
ostao je zabilježen; nakon warmupa feed postaje Healthy u **00:23:12**. Minutni
backfill ne popravlja tick pokrivenost. Sačuvano je 16 coverage zapisa/faza,
s DroppedEvents=0: to nije dokaz da nedostajućih tickova nema.

Postojeći `scripts/analyze-collection-latency.py` pročitao je oba dnevna loga,
raspon krajeva izvještaja **10.12. 22:00 UTC – 23:25 UTC** (23:00–00:25 Zagreb).
Svi izvještaji pripadaju PID-u 25628:

| Mjera | Opaženo | Postojeći prag |
| --- | ---: | ---: |
| Pipeline max / najviši prozorski p99 upper | 1,6551 ms | 250 / 50 ms |
| Queue max / najviši prozorski p99 upper | 10,7629 ms | 500 / 100 ms |
| Flush max | 101,8291 ms | 2.000 ms |
| Enqueue-to-durable max | 5.130,4604 ms | 7.500 ms |
| Processing / storage greške | 0 / 0 | 0 / 0 |

31 tick izvještaj sadrži 6.090 događaja; storage ima 27 izvještaja. To su brojevi
po kraju prozora, ne precizan filter vremena pojedinog događaja. Dva tick prozora
traju **982,80 s** i **2.302,88 s**, jer se izvještavanje nastavlja po povratku
događaja; prvi preklapa početnu granicu mjerenja. Dodatna dijagnostička provjera
nalazi **20 prozora bez evidentiranog gap/boundary preklapanja**, a ostalih 11
ostavlja označenima. Niti jedan originalni outlier/izvještaj nije uklonjen iz
sirovog rezultata; ta podjela ne mijenja prihvatne kriterije i ne tvrdi da minuta
s događajima dokazuje neprekidnu likvidnost. `localLatencyThresholdsMet=true`
ovog uzorka **nije završetak N3**; `minimum60TickWindowsPresent=false`.

Najsporiji flush svakog storage prozora ima medijan **87,33 ms**; to nije medijan
svih zapisa. Udio manifest faza u tim odabranim opažanjima je 25,09%. Kratki noćni
uzorak nije kontrolirana usporedba s dnevnim prometom. Nema SQL upozorenja iznad
250 ms u tom rasponu; time fizička SQLite/NVMe čekanja nisu proglašena riješenima.
Journal ima dubinu **326** i isti početni checkpoint. Puni checkpoint nakon 4.096
batchova još nije opažen; ne ubrzavati ga promjenom konfiguracije. Windows Time
prijavljuje Leap=0/Stratum=5, ali aktualni offset nije zasebno izmjeren.

CI commita `a3f1eb0` je [prošao](https://github.com/dejanakadex/aiTradingBot/actions/runs/48658381405).
Ovaj nastavak mijenja samo dokumentaciju/dokaz; nema novih produkcijskih promjena.
Teški lokalni build/testovi nisu ponavljani kako ne bi opteretili aktivno mjerenje.
[Strukturirani dokaz](evidence/n3-journal-followup-2026-12-11.json) čuva izvještaj,
vremena prozora, coverage faze, status, sigurnosne zabrane i hashove rezervacija.
Kolektor nastavlja mjerenje; slijede najmanje 60 aktivnih prozora, stvarni checkpoint
i reprezentativna dnevna sesija. **N3/N5/FX-12 ostaju otvoreni**, bez paper naloga.

## Jutarnji reboot i hladno učitavanje — 11.12.2026.

Windows događaj 1074 u **02:33:04 Zagreb** navodi `MoUsoCoreWorker.exe`, razlog
`Operating System: Service pack (Planned)`, kod `0x80020010`; novi boot je u
**02:33:31**. Recovery je pokrenuo kolektor **10372 u 02:33:59**, a aplikacija je
zapisala start u 02:34:03. Ovo je stvarno opažanje oporavka nakon Windows restarta.
TWS prijava ostaje ručna: nova pretplata stigla je u **10:00:58**, a Healthy nakon
warmupa u **10:01:01**. Tick praznina **02:33:03–10:00:58** i warmup ostaju u SQLiteu;
minutni backfill nije zamjena za izgubljene tickove.

Izvještaji završavaju u **10:04 Zagreb**. Postojeći analyzer primijenjen je
odvojeno na PID 25628 i 10372, bez promjene mjernog početka ili pragova.

| Uzorak | Tick izvještaji / događaji | Flush max | Durable max | Lokalni pragovi |
| --- | ---: | ---: | ---: | --- |
| Stari PID, 23:00–02:33:59 | 158 / 140.862 | 1.602,53 ms | 6.611,67 ms | prolaze |
| Od toga noć, 00:25–02:33:59 | 127 / 134.772 | 1.602,53 ms | 6.611,67 ms | prolaze |
| Novi PID, uključujući oporavak | 3 / 8.627 | 25.286,15 ms | 30.293,62 ms | **ne prolaze** |

Stari proces ima 146 prozora bez evidentiranog gap/boundary preklapanja; novi samo
dva. Broj događaja odnosi se na izvještaje po vremenu kraja prozora. Dugi intervali,
startup i prekidi nisu izbrisani. Oba procesa imaju nula processing/storage grešaka
i nula opaženih source-age >2s u tim izvještajima. DroppedEvents=0 u coverage
zapisima ne dokazuje da nema nedostajućih tickova.

Prvi jutarnji zapis sadrži 684 retka. **ManifestRead = 23.919,22 ms (94,59% flusha)**,
ParquetSerialize = 944,46 ms, ManifestWrite = 79,45 ms; red naraste na 2.081 događaj.
To nije puni periodični checkpoint. `LoadForWriteAsync` na praznom procesnom cacheu
poziva `LoadJournalAsync`, koji provjerava checkpoint i zatim redom čita lanac
delta datoteka. Isti puni put koristi periodični checkpoint. Mjerenje ne odvaja
čitanje checkpointa, file I/O, hashiranje, JSON, indeksiranje i GC, pa **nije
dokazano da je svih 23,9 s disk ili SQLite**. Head na kraju ima dubinu 1.690 i isti
početni checkpoint; prag 4.096 nije dosegnut niti mijenjan. Kratki zagrijani uzorak
nakon 10:03 ima flush max 576,16 ms i durable 5.920,83 ms, ali ne zamjenjuje
neuspjeli prvi zapis.

SQL ostaje zaseban problem: noćni commit max **2.016,67 ms**; nakon boota SELECT
nad ResearchCandidateRecords traje **4.483,10 ms**, prije povratka tickova. To nije
ista operacija kao jutarnji ManifestRead. Nisu isključeni durability ili kontrole
kvalitete. Windows Time javlja Leap=0/Stratum=5 i uspješnu sinkronizaciju u 09:07:13;
trenutačni offset nije posebno izmjeren.

Recovery daje rezultat 0 i Healthy. Installed launcher/watch hashovi odgovaraju
pregledanom kodu; runtime profil i Infrastructure DLL jednaki su aktivaciji od
10.12. Iz ove sesije CommandLine S4U procesa nije vidljiv: šest zabrana potvrđuje
zakazani watcher, čiji `already running` put zahtijeva svaku zabranu. Ograničenje
nije prikazano kao izravno očitana komandna linija. Baza ima nula naloga/izvršenja/
tradeova/modela/odobrenja. Svih šest N5 rezervacija ima iste hashove. Novo read-only
opažanje pravila dostupno je tek od 10:04; staru prazninu od 09:16 ne popravlja.

Sljedeća dorada N3 treba reproducirati hladno učitavanje na **izoliranoj kopiji
metapodataka**, posebno izmjeriti checkpoint/lanac/hash/JSON/indeks i smanjiti
zastoj bez preskakanja integriteta ili skrivanja prvog zapisa. Potom provjeriti
stock/FX regresije i atomic retry, kontrolirano objaviti te ponoviti dnevni i
restart prihvat s punim periodičnim checkpointom. Nema nove produkcijske izmjene
ili restarta aktivnog procesa tijekom ovog pregleda.

Prethodni [CI je prošao](https://github.com/dejanakadex/aiTradingBot/actions/runs/48672520395).
Teški lokalni testovi nisu ponavljani tijekom mjerenja; korišteni su postojeći
analyzer, read-only SQL/status, hashovi i rules probe. [Strukturirani dokaz](evidence/n3-morning-reboot-2026-12-11.json)
čuva odvojene izvještaje, prekide i pojedinačni spor zapis.
**N3/N5/FX-12 ostaju otvoreni; kolektor nastavlja bez naloga.**

## Izolirana dijagnostika hladnog učitavanja — 11.12.2026.

Prije promjene readera proširen je postojeći `scripts/ManifestWriteBenchmark`:
`--mode journal-load --depth 1650 --counts 250000 --samples 3` stvara sintetički
checkpoint/lanac i koristi proizvodni `GetManifestAsync` s novim storeom po uzorku.
Nema drugog replay enginea, runtime/DB ulaza ili tržišnih podataka. Novi CI smoke
koristi 10/20 unosa i dubinu 32. Sve generacije provjerava stvarni reader; inventar
i hash sadržaja moraju ostati isti, a head se ne smije promijeniti čitanjem.

Zasebna lokalna read-only proba pinna jednu stvarnu generaciju metapodataka:
**2.025 delta zapisa + checkpoint, 129.538.293 bajta, 245.027 unosa inventara**.
Izvorni head SHA-256 je
`BF359EE5153EC8D211AC883F296EE675DDEF26156B71DAB4C11F2B53AA916E06`.
Svaka kopirana referenca provjerena je hashom. Kopija nema Parquet podatke i nije
istraživački dataset; nema pregleda rezerviranih ishoda ili modela. Aktivni izvor
nije zaustavljen niti mijenjan. Kopija ostaje u
`TestResults/n3-coldload-20261211/pinned-metadata` s oznakom da nije replay ulaz.

Probna izmjena čitala je male delte sinkrono, uz iste hash/strukturne provjere.
Početna sintetička proba izgledala je brže, ali slijed kandidat → stari reader →
kandidat na **istoj stvarnoj kopiji** nije potvrdio korist:

| Reader / tri čitanja | Vremena (ms) | Medijan (ms) |
| --- | --- | ---: |
| Probni kandidat A | 1.522,38 / 1.040,53 / 909,20 | 1.040,53 |
| Aktivna biblioteka `9f10862` | 1.634,30 / 983,32 / 937,36 | 983,32 |
| Probni kandidat B | 1.544,66 / 1.009,80 / 941,44 | 1.009,80 |
| Konačni async reader s dijagnostikom | 1.653,38 / 1.134,17 / 990,05 | 1.134,17 |

**Sinkrona I/O izmjena je povučena.** Sva 12 čitanja daju identičan hash inventara.
Cache storea bio je nov, ali OS/disk cache nije ispražnjen; datoteke su prethodno
kopirane/čitane, a procesi dijele računalo s kolektorom. Nema tvrdnje o statistički
potvrđenom ubrzanju, nultom overheadu dijagnostike ili reprodukciji S4U cold-start
zastoja od 25 s. Sačuvani su svi uzorci, uključujući prve/JIT troškove.

Konačni produkcijski diff dodaje samo fazno mjerenje u postojeći reader:
`DatasetJournalLoad` event 7301 bilježi broj/veličinu metapodataka, checkpoint
čitanje, delta čitanja, SHA-256, checkpoint JSON, delta JSON, path/index provjeru
i ukupno vrijeme. Jedan zapis nastaje nakon uspješnog potpunog učitavanja, bez
cijena, računa, ključeva ili loga za svaku deltu. Pogreške i otkazivanja i dalje
propagiraju; nema promjene formata, intervala 4.096, atomskih granica ili kriterija.

Konačna verzija: **Release build 0 upozorenja/grešaka, 928/928 testova solutiona,
268/268 Strategy provjera**. Četiri dodatna integritetna slučaja pokrivaju male i
velike metapodatke (65.535, 65.536, 65.537 i 131.072 bajta), stabilan capture i
odbijanje naknadne korupcije bez promjene heada. Prolaze novi load smoke i postojeći
journal conversion/append/checkpoint smoke. Dokaz veže konačni DLL
`5AF6EE8ADD0EEBFD716A4EE0FC03004889F9B709C69F58CA9870EDFD3BE5F34D`, TRX i source hashove.

**Nije objavljeno na kolektor.** PID 10372 i aktivni Infrastructure/profil hashovi
ostaju isti; završna kontrola feeda Healthy i svih šest N5 rezervacija nepromijenjeno.
Razdoblje razvoja od **10:26:44 Zagreb** do kraja teških provjera iz strukturiranog
dokaza označeno je dodatnim opterećenjem istog računala; zadržati njegove outliere,
ali ga ne prikazivati kao reprezentativno redovno N3 mjerenje.

Sljedeći konkretni korak je kontrolirana aktivacija dijagnostike pa opažanje novog
hladnog starta i punog checkpointa. Tada se mogu razlikovati stvarna I/O čekanja od
JSON/hash/indeks faza. Trenutačno nema dokaza za promjenu durabilityja, preskakanje
provjera, čišćenje OS cachea ili novu rekonstrukciju formata.
[Strukturirani dokaz](evidence/n3-coldload-diagnostics-2026-12-11.json) uključuje i
odbačenu probu. **N3/N5/FX-12 ostaju otvoreni.**

## Aktivacija fazne dijagnostike — 11.12.2026.

Na korisnikovo odobrenje objavljen je točno testirani `03aefa0`, Infrastructure
SHA-256 `5AF6EE8ADD0EEBFD716A4EE0FC03004889F9B709C69F58CA9870EDFD3BE5F34D`.
`dotnet publish -c Release --no-build --no-restore` koristi već provjeren build:
**928/928 solution testova, 268/268 Strategy provjera, 0 build upozorenja/grešaka**.
Testovi nisu nepotrebno ponavljani tijekom mjerenja; ovaj nastavak ne mijenja kod.

Stari S4U proces 10372 uredno je ugašen u **10:57:31 Zagreb** jednokratnom radnjom
postojećeg recovery zadatka u istoj Windows sesiji, uz provjeru identiteta procesa,
konzole i svih šest zabrana naloga. Nema force-killa ili gašenja TWS-a. Izvorni
watcher vraćen je prije gašenja; njegov hash, launcher i registracija ostaju isti.
Novi PID **8360** pokrenut je u **11:02:34**, sa svih šest zabrana. Automatski
recovery ponovno je uključen i potvrđuje Healthy/rezultat 0 bez duplog kolektora.

Sačuvani su aplikacija, konfiguracija, zatvorena baza **14.418.550.784 bajta** i
manifest u `C:\PrivateGit\aiTradingBot\data\eurusd-collection\deployment-backups\20261211-105833`.
Hash baze i kopije je jednak; provjerene su sve **2.272 referencirane metadata
datoteke / 129.858.387 bajtova**. Nakon objave prvih **95 novih delta zapisa / 199
unosa** ima ispravne hashove i nastavlja isti stari tail/checkpoint. Ovo nije novo
fizičko hashiranje svih Parqueta; prethodni puni audit ostaje zaseban dokaz.
Sve konfiguracijske datoteke i svih šest N5 rezervacija ostaju identični. U bazi
su i dalje nula naloga, izvršenja, tradeova, modela i odluka o odobrenju.

SQLite coverage čuva prekid **10:57:31–11:02:36**, zatim warmup do **11:02:39**.
Backfill minutnih barova ne popravlja izgubljene tickove. Sigurnosno kopiranje i
hashiranje završili su u 11:02:03; time su OS/disk cacheovi bili zagrijani.

Prvi load inventara od **245.541 unosa**, dubine 2.271, ima ukupno **1.144,63 ms**:

| Faza | ms |
| --- | ---: |
| Čitanje checkpointa | 46,03 |
| Čitanje delta zapisa | 184,39 |
| SHA-256 | 70,07 |
| Checkpoint JSON | 399,68 |
| Delta JSON | 24,10 |
| Indeks i putanje | 407,14 |

Prvi minutni izvještaj ima 3.301 događaj, flush max **1.443,29 ms**, durable
**6.570,36 ms**, pipeline **56,04 ms**, red **72,30 ms**, bez processing/storage
grešaka. To potvrđuje da dijagnostika radi, **ne rješava hladni zastoj 25,29 s**.

U 11:04:31 unaprijed je postavljen početak redovnog mjerenja na **11:05 Zagreb**.
Početna kontrola do 11:11:43 daje šest tick izvještaja / 22.331 događaj, flush max
**149,60 ms**, durable **5.252,08 ms**, pipeline **10,91 ms**, red **5,54 ms**, bez
processing/storage grešaka. Prvi izvještaj može prelaziti početnu granicu i ostaje
konzervativno uključen. Nema još 60 aktivnih prozora ni prirodnog checkpointa 4.096.

**Uzorak nije bez problema.** Ima 1.013 događaja sa source-age >2 s. Najstariji
događaj imao je **17.113,87 ms već pri primitku**, uz samo 0,0555 ms čekanja reda i
10,91 ms obrade tog događaja. Quality rejection pokrenuo je postojeći retry u
11:07:24; coverage čuva stale interval, prekid i warmup do 11:07:43. Nema dokaza
da je to bio TWS logout. Iz ovih metrika ne možemo razlikovati TWS/mrežu od čekanja
prije SDK callbacka; IBKR event vrijeme ima rezoluciju sekunde. Početak mjerenja
nije pomaknut radi uklanjanja incidenta; feed je pri kontroli ponovno Healthy.

**Zaseban SQLite nalaz:** SELECT nad `ResearchCandidateRecords`, `Phase=Execute`,
završio je u 11:05:16 nakon **153.922,90 ms** (početak približno 11:02:42).
To nije faza journal readera niti ReaderLifetime mjera. Sačuvan je u početnom
izvještaju iako je započeo prije 11:05. Commit maksimum u tom uzorku je **1.348,13
ms**, Begin **1.712,32 ms**, a jedan INSERT **1.593,65 ms**. SQL tekst i parametri
namjerno nisu logirani: točan SELECT poziv/plan i uzrok još nisu potvrđeni.
Sljedeći izolirani korak je provjera EF upita i indeksa na zatvorenoj kopiji,
uključujući startup pretragu pending labela i obnovu FX watermarka; ne gasiti
servise ili mijenjati aktivnu bazu kako bi mjerenje izgledalo bolje.

Nastaviti od istog početka, sa svim outlierima; prva provjera 60 aktivnih minuta
moguća je nakon **12:10**, a prirodni checkpoint treba pričekati prema stvarnom
ritmu batch-eva. Ne forsirati ga niti čistiti OS cache. Sljedeći prirodni restart
treba analizirati zasebno. **N3/N5/FX-12 ostaju otvoreni; nema paper izvršenja.**
[Strukturirani dokaz](evidence/n3-diagnostics-rollout-2026-12-11.json) čuva oba
izvještaja, faze, prekide, SQL outliere, hashove i unaprijed određeno mjerenje.

## Prazan red labela — 11.12.2026.

Nastavljena je izolirana provjera SQL upita na zatvorenoj kopiji od 10:57:31,
bez pregleda ishoda strategija. Kopija ima **1.548.020 `ResearchCandidateRecords`
i nula `CandidateLabelRecords`**. FX shadow kandidati namjerno nemaju generičke
stock labele; njihove izvršne labele pripadaju zasebnom FX istraživačkom postupku.
Nula ovih labela stoga nije nedostajući FX trening koji ovaj worker treba popuniti.

Stvarni EF upit iz `CandidateResearchService.LabelMatureCandidatesAsync` uhvaćen
je interceptorom prije izvršenja. Njegov SQLite 3.53.3 plan najprije prolazi
kandidate preko `IX_ResearchCandidateRecords_ReplayRunId`, zatim provjerava
label `EXISTS`, sortira i uključuje labele. Ograničena read-only proba prekinuta je
nakon **100.000 VM instrukcija / 34,07 ms**, bez čitanja tržišnih podataka ili
pisanja. To dokazuje nepotreban rad kod praznog reda; **nije dovršen baseline
benchmark i njegovo vrijeme nije nazivnik za izračun ubrzanja**.

Dodana je uska provjera `AnyAsync` nad labelama: isti Pending status, verzija i
dospjelost nakon grace razdoblja. Koristi postojeći
`IX_CandidateLabelRecords_Status_WindowEndUtc`; kada nema posla, vraća nulu prije
upita nad poviješću kandidata. Na istoj read-only kopiji stvarni servis sada
završava s nulom obrađenih labela za **33,63 ms**, prije prvog callbacka na 1.000
VM instrukcija, bez pristupa povijesti kandidata ili datasetu. Nije dodan indeks,
migracija, čišćenje baze, promjena label verzije ili isključivanje workera.

Kod nepraznog reda ostaje postojeći upit, uključujući live/replay scope, poredak
`EvaluatedAtUtc` pa `Id`, limit kandidata i sva računanja labela. Globalna početna
provjera može vidjeti posao drugog replaya, ali scoped upit ga i dalje isključuje.
Negativan rezultat nije cacheiran; novo umetnute ili naknadno dospjele labele
obrađuju se u sljedećem ciklusu. Pozitivan rezultat dodaje jedan mali read;
performanse velikog nepraznog reda nisu ovime optimizirane niti potvrđene.

Četiri nova slučaja u `CandidateLabelQueueTests` provjeravaju prazni indeksirani
red bez pristupa povijesti/datasetu, verzije/status/maturity, sljedeći ciklus,
live/replay scope, točnu grace granicu, stabilan redoslijed, dva horizonta unutar
jednog kandidatskog limita te cancellation/invalid limit. Postojeći stock
izračuni i availability testovi ostaju uključeni. Obje klase sada ulaze u
`verify-review-checks.ps1 -Scope Strategy`. Konačno: **Release build 0 upozorenja
i 0 grešaka, 932/932 testova solutiona, 275/275 Strategy provjera**.

**Granica zaključka:** sanitizirani runtime log za SELECT od 153,92 s ne sadrži
identitet metode ni SQL tekst. Potvrđena je konkretna neučinkovitost jednog
relevantnog workera, ali ne da je on jedini uzrok tog događaja, povremenog SQLite
commita od gotovo dvije sekunde ili hladnog journal učitavanja. Poslije zasebne
objave treba promatrati novi startup i ponavljanje SELECT outliera; ako ostanu,
sljedeća provjera je FX watermark upit i ciljana dijagnostika identiteta upita.

**Kolektor nije mijenjan:** isti PID 8360, Infrastructure SHA-256 `5AF6EE8A…`, svih
šest zabrana naloga, konfiguracije i N5 rezervacije ostaju isti. U 11:28:58 feed
i recovery su Healthy, baza i dalje ima nula naloga/izvršenja/tradeova/modela.
Journal je dubine **2.556**, s istim checkpointom; puni 4.096 checkpoint još nije
opažen. Mjerenje i dalje počinje u **11:05**:

| Uzorak | Tick izvještaji / događaji | Flush max | Durable max | Pipeline max | Red max |
| --- | --- | ---: | ---: | ---: | ---: |
| Prije offline build/proba, do 11:21:02 | 16 / 52.571 | 149,60 ms | 5.252,08 ms | 10,91 ms | 5,93 ms |
| Do 11:28:58, uključujući razvojno opterećenje | 24 / 72.869 | 394,27 ms | 5.463,78 ms | 10,91 ms | 64,95 ms |

U oba izvještaja ostaje 1.013 source-age >2 s događaja iz ranijeg incidenta.
Nema processing/storage grešaka, ali to nije prihvat potpunosti feeda. Buildovi,
ograničene probe i testovi od **11:21:02 do 11:28:04** dijele računalo s kolektorom;
njihovi prozori/outlieri nisu obrisani niti proglašeni reprezentativnom čistom
sesijom. Izvještaji su po vremenu objave minute; rubne minute mogu prelaziti
granice. Za puni N3 još trebaju dovoljan aktivni uzorak, prirodni checkpoint,
objašnjenje incidenata i hladni restart. Nova ispravka ostaje offline dok se
postojeće mjerenje ne pregleda i ne napravi zasebna kontrolirana objava.
[Strukturirani dokaz](evidence/n3-empty-label-queue-2026-12-11.json) veže query
planove, VM limit, kod/binarne hashove, testove i nepromijenjen runtime.

## Odobreno čišćenje diska — 11.12.2026.

Na izričito korisnikovo odobrenje uklonjen je prethodno popisan paket: sedam starih
operativnih DB kopija i 42 mape sintetičkih benchmark podataka, ukupno **21,524 GiB**.
Nakon čišćenja slobodno je **30,77 GiB**. Starije kopije `20261210-223934/trading.db`,
`pause-20261125/trading-backup.db`, `n4-20261123/pre-migration.db` i četiri `before-*.db`
više nisu dostupne za povratak na ta točna povijesna stanja; prethodni dokazi o
njihovu nastanku ostaju povijesni zapisi. Stare aplikacije/manifeste iz tih mapa
nismo brisali. Sintetički podaci mogu se ponovno generirati postojećim benchmark
alatom; izvještaji i oznake da nisu replay dataset sačuvani su.

Zadržana je najnovija kompletna kopija
`C:\PrivateGit\aiTradingBot\data\eurusd-collection\deployment-backups\20261211-105833`,
s bazom od 14.418.550.784 bajta. Baza se otvara read-only; veličina i vrijeme izmjene
ostaju isti. Nije ponovljen puni integrity/hash scan velike baze. Svih **39
zaštićenih hashova** ostaje jednako, uključujući šest N5 rezervacija, 12 benchmark
izvještaja i njihove oznake te runtime konfiguraciju, biblioteke i recovery skripte.
Aktivna baza, stvarni Parquet podaci, N5 snapshoti, logovi, izvorni kod i Git ostaju
sačuvani. PID **8360** i feed **Healthy** potvrđeni su bez restarta ili naloga.

Pregled metapodataka i čišćenje oko **12:39–12:50 Zagreb** bilježiti kao operativnu
aktivnost na istom disku pri tumačenju N3 mjerenja; ne izostavljati njegove outliere.
[Dokaz čišćenja](evidence/disk-cleanup-2026-12-11.json) sadrži točan popis uklonjenih
putanja, očuvane hashove i završnu provjeru. N3/N5/FX-12 ovime nisu zatvoreni.

## Dnevni prihvat i prvi puni checkpoint — 11.12.2026.

Analiziran je cijeli unaprijed započeti raspon **11:05–14:15 Zagreb** na PID-u
**8360**: 188 aktivnih tick prozora (svi traju 50–70 s), **377.787 događaja** i
180 storage izvještaja. Početak nije pomaknut nakon opažanja rezultata. Uključeni
su razvoj 11:21:02–11:28:04, pregled/čišćenje diska 12:39–12:50 i svi outlieri;
brojevi minutnih izvještaja nisu točan broj kotacija unutar granica.

| Metrika | Opaženo | Izvorni prag | Rezultat |
| --- | ---: | ---: | --- |
| Najviši minutni pipeline p99, gornja granica | 0,882 ms | 50 ms | prolazi |
| Pipeline maksimum | 28,046 ms | 250 ms | prolazi |
| Najviši minutni monotoni queue p99 | 64,946 ms | 100 ms | prolazi |
| Monotoni queue maksimum | 64,946 ms | 500 ms | prolazi |
| Flush maksimum | **51.120,783 ms** | 2.000 ms | **ne prolazi** |
| Enqueue-to-durable maksimum | **56.128,968 ms** | 7.500 ms | **ne prolazi** |

Nula processing/storage grešaka, nula prijavljenih dropova i negativnih monotonic
delta. To nije neovisni dokaz potpunosti brokerskog feeda ili otpornosti na nestanak
napajanja. Sam broj prozora ili većina brzih zapisa ne zatvaraju N3.

### Potvrđeno mjesto zastoja

Pri prirodnom prijelazu dubine **4.095 → 0** u **13:52:02** checkpoint obuhvaća
**249.360 unosa**. `CommitJournalAsync` prije objave ponovno učitava i provjerava
cijelu prethodnu generaciju; taj je poziv unutar faze `ManifestWrite`.
`LoadJournalAsync` prijavljuje **50.264,584 ms** za 4.096 metadata datoteka /
132.233.057 bajtova. Od toga je čitanje 4.095 delta datoteka **49.290,939 ms**;
checkpoint read 115,364 ms, SHA-256 94,528 ms, checkpoint JSON 254,300 ms,
delta JSON 92,488 ms i indeks/putanje 384,208 ms. Serijalizacija i završna objava
nisu glavni dio ovog konkretnog zastoja.

Ta mjera obuhvaća čekanje `File.ReadAllBytesAsync`, uključujući otvaranje datoteka,
OS/filter/scheduler čekanja. **Nije novo ETW mjerenje fizičkog diska niti dokaz
antivirusa ili SSD kvara.** Minutni CPU računala oko 0,68% i uzorak thread-pool reda
0 nisu potpuni trag raspoređivanja. Ponavljanje čitanja u zagrijanom cacheu ne može
dokazati popravak hladnog starta. Ranija probna sinkrona izmjena nije potvrđena i
ostaje povučena.

Writer nakon checkpointa bilježi **2.044 događaja u redu**. Sljedeći izvještaj u
13:53:06 ima red **0**, 4.360 spremljenih redaka i nula grešaka; durable rep od
50,996 s u njemu još pripada događajima koji su čekali prethodni zastoj. Tick
obrada kroz checkpoint ostaje brza: susjedne minute imaju max pipeline 0,694 /
0,213 / 0,319 ms i max queue 4,629 / 4,061 / 3,263 ms. To potvrđuje odvajanje
obrade od sporog writera, ne prihvat kašnjenja spremanja.

Postoji i **ne-checkpoint flush 2.004,364 ms u 11:31:03**, koji zasebno prelazi
2.000 ms. Četiri imenovane faze pokrivaju samo 76,489 ms; **1.927,875 ms ostaje
izvan njih**. Istodobno se preklapaju SQL INSERT 1.409 ms i Begin 1.399 ms.
Store otvara datoteku prije faze serijalizacije te nakon nje radi move/hash;
bez dodatnog mjerenja tih granica ne pripisujemo sav ostatak jednoj operaciji.
Drugi flush 1.893 ms u 11:46 preklapa se s commitom 1.494 ms. To je korelacija,
ne dokaz da SQL uzrokuje Parquet čekanje.

U cijelom rasponu SQLite Commit doseže **1.982,668 ms**, Begin **2.028,267 ms**.
Startup SELECT **153.922,897 ms** završio je nakon početne granice i ostaje u
izvještaju, iako je započeo prije nje. Nova provjera praznog reda labela iz
`9ed8e73` još nije objavljena. Ovi nalazi ne smiju se proglasiti riješenima samo
zato što quality hot path ne čeka svaki SQL commit.

### Novi podaci i očuvanje N5

Neovisna read-only provjera pina novu generaciju do **14:19:47 Zagreb**:
**250.008 unosa**, od kojih svih **245.541 ranijih** odgovara zatvorenoj kopiji
od 10:57:31. Provjereni su hashovi **2.583 metadata datoteke** preko stare i nove
generacije te svih **4.467 novih Parqueta / 34.635.704 bajta**. Raniji Parqueti nisu
ponovno fizički hashirani. To potvrđuje integritet spremljenog skupa, ne jednakost
broja brokerovih događaja i redaka niti potpuno odsustvo izgubljenih izvornih tickova.

Prvi pokušaj lokalnog pomoćnog izvještaja završio je nakon provjera s pogrešnim
nazivom timestamp polja; ispravljen je i sve provjere ponovno su uspješno izvršene.
Aktivni podaci nisu mijenjani. Današnji datum pripada starom **v5 holdoutu**:
čitani su operativni brojači, metapodaci i neprozirni hashovi, bez strategy/label/PnL
analize, replaysa ili korištenja ishoda za izbor modela. **V6 i svih šest povijesnih
rezervacija ostaju bajtno identični.** Nije stvaran novi istraživački skup.

U punom rasponu ostaje **1.021 source-age >2 s događaj**: ranijih 1.013 i još po
četiri u 12:36 i 14:11. Najstariji novi primjeri već su pri primitku stari
2.662 / 2.373 ms, uz lokalni red 0,078 / 0,376 ms i obradu 0,017 / 0,009 ms.
Ne pripisujemo ih checkpointu. Coverage čuva tri faze incidenta 11:07:10–11:07:43,
bez prijavljenih dropova. Live quality prozori bilježe 1.020 stale rejectiona;
neovisne rubne minute objašnjavaju zašto to nije identična populacija kao tick
izvještaj. Ukupno je prijavljeno 2.259 dovršenih 5s barova i 10 potisnutih intervala,
751 dovršen 15s bar i 8 potisnutih. To nisu fiksni N5 acceptance postoci.

Windows Time ima Leap 0 / Stratum 5. Pet stripchart uzoraka u 14:16 daje
**+67,6 do +69,0 ms** prema tom NTP endpointu; to nije korekcija spremljenih vremena
niti objašnjenje višesekundnog writer zastoja. Feed i recovery su pri završnoj
kontroli **Healthy**, isti PID, identičan runtime DLL/profil i svih šest guardova.
Nula naloga, izvršenja, tradeova, modela i approval odluka. Slobodno je oko
**27,9 GiB** u trenutku operativne kontrole.

### Zaključak i sljedeći korak

**N3 ostaje otvoren.** Sada imamo dovoljno aktivnih prozora i stvarni puni
checkpoint, ali checkpoint ne prolazi; hladni startup i dodatni storage/SQLite
repovi još nisu zatvoreni. Sljedeće je izolirano istražiti/optimizirati čitanje i
provjeru checkpointa uz očuvane SHA-256 provjere, odbijanje korupcije, atomske
granice i prethodne generacije. Ne preskakati revalidaciju i ne mijenjati interval
ili pragove kako bi se sakrio zastoj. Zasebno razlučiti nemjerene I/O faze i
kontrolirano objaviti već testiranu provjeru praznog reda labela. Nakon testiranog
popravka treba ponoviti isti prihvat, uključujući prirodni checkpoint i hladni start.

**275/275 Strategy provjera** (`verify-review-checks.ps1 -Scope Strategy -SkipBuild`)
i **3/3 testova izvještaja** prolaze. Korišten je provjereni Release build istog
koda; nakon njega mijenjana je samo dokumentacija. Puni solution nije ponovno
pokretan. Offline testovi nisu runtime prihvat ni stvarno paper izvršavanje.
Pregled/hashiranje/testovi od **14:15 do 14:22 Zagreb** dodatno opterećuju isto
računalo i treba ih označiti u sljedećem mjerenju. Nema restarta, publisha, naloga,
promjene runtime postavki ili N5 rezervacije. [Strukturirani dokaz](evidence/n3-afternoon-checkpoint-2026-12-11.json)
veže rezultate, faze, hashove, testove i ograničenja.

## Optimizacija provjere checkpointa

Writer pamti reference iz već provjerenog lanca za istu generaciju. Prije objave ponovo otvara svaku datoteku i računa SHA-256, uz najviše 16 istodobnih čitanja. Ponovno koristi inventar tek nakon uspješne provjere svih referenci i identiteta generacije. Promjena formata ili postavki nije potrebna. Hladno učitavanje i javno čitanje i dalje prolaze cijeli lanac. Testovi uključuju oštećenje i nedostajanje datoteke unutar lanca, očuvanje starog heada, sigurno ponavljanje te završetak svih čitanja pri otkazivanju.

Na sintetičkom inventaru s 250.000 početnih unosa i dubinom 4.095 medijani dvaju pokretanja stare verzije bili su 2,23 s i 3,07 s. Tri završna mjerenja nove verzije dala su 1,31 / 1,67 / 1,14 s uz jednake izlazne hashove za odgovarajuće uzorke. Zagrijani OS cache i dijeljeno računalo ograničavaju usporedbu. Release build nema upozorenja ni grešaka. Prošlo je 941/941 testova, 284/284 Strategy provjere i IBKR publish guard. Lokalni paket je provjeren i pripremljen za objavu.

Aktivni kolektor do ove provjere nije mijenjan. Oko 19:12–19:13 Zagreb postojeća je verzija više puta izgubila referentnu pretplatu nakon kratkotrajnog oporavka. Taj interval nije stabilan N3 uzorak. Prihvat traži novo mjerenje nakon kontrolirane objave, s prirodnim checkpointom i zasebnim hladnim startom. Svih šest N5 rezervacija zadržava izvorne hashove. [Dokaz](evidence/n3-checkpoint-optimization-2026-12-11.json).

## Objava checkpoint optimizacije i početak mjerenja 11.12.2026.

Verzija `c085d41` pokrenuta je u 20:02:34 Zagreb, PID 23000. Proces je učitao testirani Infrastructure DLL i službeni CSharpAPI iz runtime direktorija. Prije zamjene uredno je ugašen PID 8360, provjerena je kopija zatvorene baze od 14.695.112.704 bajta te svih 846 datoteka referenciranih iz spremljenog manifesta. Direktorij za povratak je `deployment-backups/20261211-200013`. Nakon objave na disku je ostalo približno 8,7 GiB. Aktivni profil koristi read-only IBKR API, AnalysisOnly način i šest zabrana izvršavanja. Provjereni su hashovi svih šest N5 rezervacija.

SQLite bilježi prekid od 20:00:12 do 20:02:36 i provjeru L1/tick suglasnosti do 20:02:39. Tada feed prelazi u Healthy. Nove bid/ask datoteke nastavljaju isti checkpoint i prethodni lanac. Pri prvom zapisu puni reader na dubini 845 traje 3,305 s, od čega 2,470 s otpada na indeks i provjeru putanja. Kopiranje i provjera prije objave zagrijali su predmemoriju sustava. Za zaključak o hladnom startu treba zasebno opažanje.

Redovno mjerenje počinje u **20:04:34 Zagreb** prema pravilu zabilježenom prije zaustavljanja. Svi izvještaji od tog trenutka ostaju u uzorku, uključujući prekide i rubne minute. Mjeri se najmanje 60 aktivnih minutnih prozora na istom PID-u i prvi prirodni checkpoint na 4.096 batcheva. Usporediti event 7302, ukupni flush i čekanje do zapisa s izvornim pragovima te pregledati greške, dropove, coverage i SQLite outliere. Početne brojke i hashovi nalaze se u [dokazu objave](evidence/n3-checkpoint-rollout-2026-12-11.json).

U 20:14 Zagreb, tijekom N3 mjerenja, obrisana je starija kopija baze iz direktorija 20261211-105833 (13,43 GiB). Slobodni prostor nakon brisanja iznosio je 22,14 GiB. Najnovija kopija 20261211-200013 prošla je provjeru veličine i otvaranje sheme u read-only načinu. Kolektor je nastavio rad na PID-u 23000. Aktivnost čišćenja uključiti pri tumačenju tog mjernog prozora.

### Kontrola u 21:19 Zagreb

Cijeli redovni raspon od 20:04:34 do 21:19 uključuje čišćenje diska i svih 74 tick izvještaja s 82.915 događaja. Od njih su 73 aktivna prozora trajala 50–70 s, a jedan 72,88 s. Svih 71 storage izvještaja prolazi zadane pragove. Najviši minutni pipeline p99 iznosi 0,31 ms, maksimum 11,17 ms. Za monotoni red oba su pokazatelja 30,15 ms. Najdulji flush je 1,823 s, čekanje do zapisa 6,827 s. Zabilježeno je nula processing/storage grešaka i prijavljenih dropova.

Uzorak uključuje prekid koji prelazi početnu granicu i pet novih odbijanja budućeg vremena kotacije. Zadnji oporavak je u 20:18:19. Do 21:19 SQLite i prijelazi stanja ne bilježe nove prekide. U naknadnoj provjeri u 21:20:09 tick pretplata i feed su aktivni i Healthy. Tri NTP uzorka prema time.windows.com daju +111 do +113 ms, u odnosu na ranijih približno +386 ms. Mjerenje prema jednom NTP izvoru ne utvrđuje uzrok svakog odbijanja.

Posljednji zapis do granice izvještaja ima dubinu 1.644. Sljedeća provjera heada nalazi dubinu 1.657 i identičnu referencu checkpointa kao u kopiji prije restarta. Od pokretanja novog procesa nema zapisa o punom checkpointu ni o novoj fazi revalidacije. Prvi flush nakon restarta trajao je 3,686 s uz čekanje do zapisa 8,693 s. Taj zagrijani restart i raniji hladni zastoj ostaju u evidenciji.

Zasebni spor SQL SELECT nad ResearchCandidateRecords, faza Execute, završio je u 20:06:12 i trajao 207,99 s, s početkom u startupu. Commit je dosegnuo 1,96 s. Podrijetlo SELECT-a treba dodatno identificirati jer log navodi tablicu i fazu, ali ne i pozivnu metodu. U ovoj kontroli svi hashovi N5 rezervacija odgovaraju prethodnoj objavi. [Izvještaj](evidence/n3-checkpoint-progress-2026-12-11.json).

### Obnova zadnjeg obrađenog FX bara pri pokretanju

SELECT je počeo u 20:02:44, oko deset sekundi nakon pokretanja kolektora. Aktivni EUR/USD profil obrađuje petosekundne barove. Prvi novi zapis kandidata nakon pokretanja nastao je u 20:06:22. Vrijeme i plan upita upućuju na obnovu zadnjeg obrađenog bara u `ForexSignalTriggerService`. Stari log sadrži tablicu i trajanje do prvog retka, a izostavlja naziv metode. Točna atribucija povijesnog događaja stoga ostaje procjena.

Na zatvorenoj kopiji `20261211-200013` (najveći ID kandidata 1.576.460), otvorenoj read-only/immutable, SQLite za taj upit koristi četiri početna ključa indeksa `IX_ResearchCandidate_FxCooldown`. Za provjeru verzija obrasca i featurea mora čitati retke te za `ORDER BY SourceEventId DESC LIMIT 1` izrađuje privremeni B-tree. Ograničena proba zaustavljena je nakon 156 ms bez prvog rezultata. Zasebna provjera cooldowna koristi cijeli svoj pokrivajući indeks i trajala je 0,065 ms. Red generičkih labela na kopiji bio je prazan.

Migracija `20261211210000_AddForexWatermarkIndex` dodaje jedan pokrivajući indeks za šest uvjeta jednakosti i završni ključ `SourceEventId`. SQLite ga može čitati unatrag i stati na prvom rezultatu. Redoslijed, verzije i izolacija replaya ostaju dio istog EF upita. Novi info zapis `FX watermark lookup` daje trajanje poziva i je li pronađen prethodni bar. Na 60.000 sintetičkih redaka u memoriji medijan sedam toplih čitanja smanjio se s 19,467 na 0,0036 ms uz isti rezultat. Novi indeks tog uzorka zauzeo je 35.123.200 bajtova. Stvarno trajanje izgradnje indeksa, njegov utjecaj na upis i trajanje hladnog upita na disku tek treba izmjeriti.

Regresijski test `ForexWatermarkIndexTests` generira SQL iz produkcijskog upita, provjerava plan prije i nakon migracije za live i replay, izolaciju profila i verzija te povratak na staru shemu. Provjera i build izvedeni su na istom računalu tijekom N3 mjerenja oko 21:25–21:28 Zagreb. Kolektor nastavlja raditi na prethodnoj verziji. Pri idućoj kontroliranoj objavi osigurati prostor za trajni indeks, privremeno sortiranje i WAL, izmjeriti jednokratnu migraciju odvojeno od idućeg pokretanja i usporediti redovna vremena upisa. N3 kriteriji ostaju isti.

### Petkovo zatvaranje 11.12.2026.

Od unaprijed određene granice 20:04:34 do 23:18 Zagreb PID 23000 prijavio je 174 tick prozora i 146.488 događaja. Uključeni su zakašnjeli izvještaji nakon zatvaranja, 172 aktivna prozora trajala su 50–70 s. Maksimalna obrada iznosi 11,17 ms, a monotono čekanje u redu 30,15 ms. U 167 izvještaja o pohrani maksimalni flush iznosi 1,823 s (prag 2 s), a čekanje do trajnog zapisa 6,827 s (prag 7,5 s). Obrada i pohrana prijavile su nula grešaka. Svi redovni pragovi prolaze, uključujući prozore tijekom lokalnog builda i testova. [Sažetak iz logova](evidence/n3-friday-close-2026-12-11.json).

Nakon ranih prekida posljednji povratak u Healthy bio je u 20:18:19. Sljedeća evidentirana praznina počela je u 22:59:59,167 i završila u 23:00:00 zbog nevaljane L1 cijene `-1`. Ukupno je 18 zapisa o prazninama koji se preklapaju s mjerenjem i nula prijavljenih odbačenih događaja. Zadnji tick nosi vrijeme 22:59:59. Poslije petkovog zatvaranja API prikazuje uspostavljenu brokersku vezu, neaktivnu tick pretplatu i blokirane cijene. Prema kalendaru kolektora sljedeće se otvaranje očekuje u nedjelju 13.12. u 23:15 Zagreb.

U 23:00:01 zadnji je zapis završio na dubini 2.614. Od pokretanja ima 1.769 potvrđenih zapisa, svaki s oznakom `checkpoint False`. Lanac od heada do dubine 845 prije objave i svih 3.705 novih Parquet datoteka prošli su provjeru SHA-256. Sadrže 73.606 bid, 73.599 ask i 179 bar redaka od pokretanja. Svih šest N5 rezervacija odgovara izvornim hashovima. Do prvog punog checkpointa nedostaju 1.482 batcha. Raniji zastoj od 51,12 s pripada prethodnoj verziji. N3 ostaje otvoren do mjerenja prirodnog checkpointa i zasebne provjere hladnog starta. Tri testa analizatora logova prolaze.
