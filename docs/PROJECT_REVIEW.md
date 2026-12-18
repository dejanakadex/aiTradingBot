# Detaljni pregled projekta

**18.12.2026.** Prije nastavka otvoriti [primopredaju](PROJECT_HANDOFF.md) i [zadnji status](IMPLEMENTATION_STATUS.md). [Završni presjek FX-a](FX_PAUSE_2026-12.md) evidentira pauzu, neuspjelu validaciju i ograničenja gašenja. Raniji PID-ovi, statusi veze i rezervacije u nastavku povijesni su podaci.

**N3 dnevni prihvat, 11.12.2026. 14:15 Zagreb: NE PROLAZI.** Isti PID 8360 je Healthy, 188 aktivnih prozora / 377.787 događaja. Pipeline max **28,05 ms** i red **64,95 ms** prolaze, ali prirodni checkpoint u 13:52 ima flush **51,12 s** i durable **56,13 s**; **49,29 s** je čekanje čitanja 4.095 delta datoteka. Red se oporavio bez prijavljenih dropova/grešaka. **4.467 novih Parqueta** prolazi hash provjeru; svih **245.541** ranijih unosa ostalo je isto. SQLite commit do **1,98 s**, hladni startup i dodatni flush **2,004 s** ostaju otvoreni. **275/275 Strategy i 3/3 testova izvještaja** prolaze. Nema publisha/restarta/naloga ni promjene N5 rezervacija; današnji stari v5 holdout nije korišten za strategije. [Detalji](N3_COLLECTION_LATENCY.md#dnevni-prihvat-i-prvi-puni-checkpoint--11122026), [dokaz](evidence/n3-afternoon-checkpoint-2026-12-11.json).

**N3 prazni red labela, 11.12.2026.:** read-only kopija ima **1.548.020 kandidata i 0 generičkih labela**, a stvarni EF plan ipak prolazi povijest kandidata. Dodana je provjera dospjelih Pending labela preko postojećeg indeksa prije nepromijenjenog scoped upita; nova proba završava ispod 1.000 VM instrukcija, stara je ograničeno prekinuta na 100.000. **932/932 Release testova, 275/275 Strategy provjera, build bez upozorenja/grešaka. Nije objavljeno**: aktivni PID 8360, konfiguracija, šest zabrana naloga i N5 rezervacije nepromijenjeni. Feed Healthy, 24 kratka izvještaja i dubina journala 2.556; 60 aktivnih prozora/puni checkpoint još nedostaju. Sanitizirani SELECT od 153,92 s još nije jednoznačno pripisan ovoj metodi; hladni startup/SQLite commit/source-age problemi nisu proglašeni riješenima. **N3/N5/FX-12 otvoreni.** [Detalji](N3_COLLECTION_LATENCY.md#prazan-red-labela--11122026), [dokaz](evidence/n3-empty-label-queue-2026-12-11.json).

**N3 dijagnostika aktivirana, 11.12.2026. u 11:02 Zagreb:** testirani `03aefa0` radi na kolektoru PID **8360**, uz identičnu konfiguraciju, N5 rezervacije i svih šest zabrana naloga. Sačuvani app/baza/manifest, recovery ponovno Healthy. Prvi zagrijani load **1,14 s**, flush **1,44 s**; redovno mjerenje unaprijed počinje **11:05**. Kratki uzorak ima lokalne storage/pipeline metrike unutar pragova, ali **1.013 source-age >2 s događaja i retry 11:07**; sačuvane su praznine. Otkriven zaseban startup SQLite SELECT **153,92 s**, uz commit **1,35 s**: uzrok/upit još nije potvrđen. Nema još 60 aktivnih prozora, punog checkpointa ni novog hladnog OS starta. **N3/N5/FX-12 ostaju otvoreni.** Objavljen je isti DLL s **928/928 testova i 268/268 Strategy provjera**; bez ponavljanja testova ili izmjena koda u ovom rollout-u. [Detalji](N3_COLLECTION_LATENCY.md#aktivacija-fazne-dijagnostike--11122026), [dokaz](evidence/n3-diagnostics-rollout-2026-12-11.json).

**N3 dijagnostika hladnog učitavanja, 11.12.2026.:** dodana fazna mjerenja checkpoint/delta čitanja, SHA-256, JSON-a i indeksiranja te `journal-load` način postojećeg sintetičkog alata. Na kopiji **2.025 delta zapisa / 245.027 unosa** stari reader i probna sinkrona varijanta daju identičan sadržaj, ali ubrzanje nije potvrđeno; **probna I/O izmjena povučena**, postojeći async reader ostaje. **928/928 Release testova i 268/268 Strategy provjera** prolaze, kao i oba CLI smoke testa. **Nije objavljeno na kolektor**; PID 10372 i N5 rezervacije nepromijenjeni. Stvarni zastoj 25,29 s nije reproduciran u zagrijanom OS cacheu niti proglašen riješenim. **N3/N5/FX-12 otvoreni.** [Detalji](N3_COLLECTION_LATENCY.md#izolirana-dijagnostika-hladnog-učitavanja--11122026), [dokaz](evidence/n3-coldload-diagnostics-2026-12-11.json).

**N3 jutarnja provjera 11.12.2026.: OPORAVAK RADI, N3 NE PROLAZI nakon restarta.** Windows Update ponovno je pokrenuo računalo u **02:33**; recovery je sam pokrenuo kolektor PID **10372** u 02:33:59. TWS/feed vraćen u **10:01**, uz sačuvanu tick prazninu. Noć prije restarta ima 127 izvještaja i prolazi lokalne pragove (flush max **1,60 s**, durable **6,61 s**), ali prvi jutarnji zapis traje **25,29 s**, od čega **23,92 s učitavanje journal manifesta**, durable **30,29 s**. SQLite outlieri ostaju odvojeni; puni checkpoint još nije opažen. Pravila obnovljena do **12.12. 10:03 Zagreb**, bez retroaktivnog popravka; svih šest N5 rezervacija i runtime build/profil nepromijenjeni, nula naloga/modela. **N3/N5/FX-12 ostaju otvoreni.** [Analiza](N3_COLLECTION_LATENCY.md#jutarnji-reboot-i-hladno-učitavanje--11122026), [dokaz](evidence/n3-morning-reboot-2026-12-11.json).

**N3 provjera 11.12.2026. u 00:25 Zagreb:** isti kolektor PID **25628**, feed **Healthy** nakon TWS prekida 23:45–00:23; sve zabrane naloga i N5 v6 sačuvane. Kratki uzorak ima **31 tick izvještaj / 6.090 događaja**, bez processing/storage grešaka; max flush **101,83 ms**, durable **5.130,46 ms**, pipeline **1,66 ms**, queue **10,76 ms**. Dva izvještaja prelaze prekide (16/38 minuta), zato nisu uredne aktivne minute; **60 aktivnih prozora i periodični checkpoint još nedostaju**. Prethodni CI prošao. Runtime nije mijenjan; **N3/N5/FX-12 ostaju otvoreni**. [Detalji](N3_COLLECTION_LATENCY.md#provjera-oporavka-i-prvog-uzorka--11122026), [dokaz](evidence/n3-journal-followup-2026-12-11.json).

**N3 kontrolirana aktivacija, 10.12.2026. navečer:** provjereni `9f10862` objavljen je na kolektor u **22:42 Zagreb**, PID **25628**, uz svih šest zabrana izvršavanja. Sačuvani su aplikacija, manifest i zatvorena SQLite baza; svih **240.923 datoteke** provjerene generacije prolazi SHA-256, svih 240.789 prethodnih unosa ostalo je identično. Recovery je vraćen, svih šest N5 rezervacija nepromijenjeno. **Mjerenje pokrenuto od 22:59**, startup/diskovna provjera odvojeni; u 23:03 kolektor radi, ali dnevna pauza ima nevaljanu L1 referencu `-1`, koju bot odbija. Nema još 60 aktivnih prozora ni periodičnog checkpointa. **N3/N5/FX-12 ostaju otvoreni; nema naloga/modela.** [Aktivacija i mjerenje](N3_COLLECTION_LATENCY.md#kontrolirano-uključivanje--10122026), [dokaz](evidence/n3-journal-deployment-2026-12-10.json).

**N3 opt-in optimizacija manifesta, 10.12.2026.:** implementiran je journal s malim atomskim headom, nepromjenjivim delta zapisima, checkpointom i sigurnim ponavljanjem batcha. Ispravljene su i Windows utrke pri zamjeni/čitanju head-a; nedostajući journal head ne može se prikazati kao valjan prazan skup. **924/924 Release testova (39 ciljanih), 264/264 Strategy provjera i IBKR publish/guards prolaze**. Na 250.000 sintetičkih unosa medijan običnog zapisa pada s **1.303,88 na 39,49 ms**; puni checkpoint i dalje traje **1,68 s** i alocira oko **782 MB**. Stock feature/FX replay paritet potvrđen je offline. **Nije uključeno niti objavljeno na aktivni kolektor**; isti PID 16096, feed Healthy, bez promjene N5 v6/trading načina. **N3/N5/FX-12 ostaju otvoreni** do zasebne aktivacije, reprezentativnog prihvata i preostalih provjera. [Protokol i ograničenja](MANIFEST_JOURNAL.md), [mjerenje](N3_COLLECTION_LATENCY.md#opt-in-journal-optimizacija--10122026-navečer), [dokaz](evidence/n3-manifest-journal-2026-12-10.json).

**N3 dijagnostika rasta manifesta, 10.12.2026.:** aktivni manifest doseže **125 MB / 237 tisuća datoteka**. Read/write manifesta čini **80,13% vremena najsporijeg flusha po svakom od 1.077 log prozora** (nije globalni udio/p99). Novi izolirani alat koristi postojeći writer bez SQLitea: isti batch od 100 sintetičkih događaja ima medijan **35,95 ms na 1.000 unosa / 1.497,81 ms na 250.000**. Potvrđen je rast troška, ali ne i uklanjanje fizičkih SQL outliera (do 2,02 s). **3/3 testa izvještaja, 4/4 Parquet testa i devet sintetičkih zapisa/hashova prolaze**. Produkcijski writer/kolektor/N5 v6 nisu mijenjani; N3 ostaje otvoren do optimizacije i novog prihvata. [Detalji](N3_COLLECTION_LATENCY.md#rast-manifesta-i-odvojena-sqlite-kašnjenja--10122026), [dokaz](evidence/n3-manifest-growth-2026-12-10.json).

**N5 oporavak i rezervacija v6, 9.12.2026.:** kolektor pokrenut u **17:25** bez publisha; instaliran Windows startup/logon/jednominutni recovery zadatak, stvarne periodične provjere vraćaju 0/Healthy bez duplikata. Puni reboot test još nije opažen, TWS prijava ostaje ručna. Kratki audit daje 3.574 para i 59/59 zdravih 5s barova. **V6: trening 14./15.12., validacija 16.12., holdout 17.12.**, uz nepromijenjene kriterije i sačuvane v5/ranije rezervacije. Prije v6 treba novo opažanje pravila. **5/5 novih skriptnih i 414/414 postojećih offline testova**, build bez upozorenja. Nema naloga/modela; N3/N5/FX-12 ostaju otvoreni. [Oporavak](FOREX_COLLECTION_RECOVERY.md), [plan](N5_DATASET_READINESS.md#oporavak-i-nova-rezervacija-v6--9122026), [dokaz](evidence/n5-recovery-2026-12-09.json).

**N5 v5, 9.12. jutarnja provjera: DRUGI TRENING DAN NE PROLAZI.** Kolektor nije ponovno pokrenut nakon noćnih Windows restarta (nadogradnja potvrđena System događajem); posljednja kotacija je **01:17:09**, a **09:00–11:10 nema podataka**. TWS API 7497 sada je dostupan, kolektor/5098 nije. Korisnik traži samo provjeru pa nije pokrenut. Noćni audit daje 17.788 parova i 1.358/7.619 zdravih 5s barova (17,82%); jutarnji audit opravdano odbija prazan ulaz. Pravila vrijede do 22:12. Drugi dan više ne može dosegnuti šest sati/95% u fiksnom prozoru; prvi dan i rezervacija v5 ostaju sačuvani. N3 durable max 20,44 s, N5 i FX-12 ostaju otvoreni. Nema naloga/modela, promjene runtimea ili nove rezervacije. [Detalji](N5_DATASET_READINESS.md#noćni-prekid-windowsa-i-neprihvatljiv-drugi-dan-v5--9122026), [dokaz](evidence/n5-morning-2026-12-09.json).

**N5 v5, prvi trening dan 8.12.2026.: PRIHVAĆEN za kriterije prikupljanja.** Cijeli fiksni prozor **09–17 Zagreb** ima **480 uporabljivih quote minuta, 5.732/5.759 zdravih 5s barova (99,53%) i 5.557 zagrijanih frameova**. Provjereno je 502.412 potpunih parova; sva pravila dostupna. Četiri kraća prekida čuvaju se kroz 14 coverage faza. Izvedeni skup eksplicitno izuzima jedan odbijeni dijagnostički zapis, uz isti feature hash/barove i obvezno vezane prekide; izvor ostaje nepromijenjen. **N5 ostaje otvoren:** slijede drugi trening dan, validacija/holdout i stvarne labele. N3 durable max 16,66 s i SQLite commit max 2,03 s ostaju otvoreni. Nema naloga/modela ili promjene runtimea. Pravila vrijede do 9.12. u 10:16 Zagreb. [Detalji](N5_DATASET_READINESS.md#prvi-prihvaćeni-trening-dan-v5--8122026), [dokaz](evidence/n5-day-session-2026-12-08.json).

**Codex razvojni review alati, 8.12.2026.:** dodani repo skillovi `strategy-validation` i `order-execution-review`, sažeti `AGENTS.md` te zajednički offline postupak `scripts/verify-review-checks.ps1`. Koriste postojeći ModelOps/replay i testove; nema novog simulatora. **414/414 odabranih testova**, pet provjera ponašanja skripte i validacija oba skilla prolaze. Projektni OpenAI Docs MCP potvrđen je kroz Codex konfiguraciju i HTTP initialize/list/search/fetch. Trenutačni chat još ne izlaže nove MCP alate; možda treba nova sesija. Aktivni kolektor PID 16000, rezervacije N5, odobrenja modela i trading način nisu mijenjani. Ovo ne zatvara N3/N5/FX-12 niti potvrđuje brokersko izvršenje ili profit. [Postupak](CODEX_REVIEWS.md), [dokaz](evidence/codex-review-skills-2026-12-08.json).

**N5 v5 jutarnja provjera, 8.12.2026.:** kolektor radi bez restarta. Fiksni početak **09:00–10:15 Zagreb** ima **78.401 potpuni par, 891/899 zdravih 5s barova (99,11%) i 841 zagrijani frame**. Jedan zakašnjeli dijagnostički zapis i kratki prekid oko 09:58 ostaju u dokazima. Noćni audit ima 254.932 potpuna para i 6.531/7.019 barova (93,05%); noć ne zamjenjuje dnevni prihvat. Pravila obnovljena prije isteka do **9.12. u 10:16 Zagreb**, bez promjene povijesti ili rezervacije v5. Nema naloga/modela. N3 durable max 10,96 s noću / 9,73 s ujutro ostaje otvoren. **Cijeli dnevni prihvat tek nakon 17:00; N5 i FX-12 nisu završeni.** [Detalji](N5_DATASET_READINESS.md#noćni-audit-i-početak-v5--8122026), [dokaz](evidence/n5-morning-2026-12-08.json).

**N5 početak v4, 7.12.2026.: ODBIJEN.** Pri provjeri u 11:30 kolektor nije radio, a današnjih tick datoteka nije bilo. Sigurno je ponovno pokrenut u 11:31; sva izvršavanja ostaju isključena. Kontrola 11:32–11:35 ima **2.668 potpunih parova, 35/35 finalnih 5s barova i 10 zagrijanih frameova**, bez stale/nepotpunih parova ili novih evidentiranih prekida. Pravila obnovljena do **8.12. u 11:31 Zagreb**. Originalna v4 rezervacija ostaje nepromijenjena; novi **v5: trening 8./9.12., validacija 10.12., holdout 11.12.** rezerviran je unaprijed. N3 durable max 8,87 s; N3, N5 i FX-12 ostaju otvoreni. [Detalji](N5_DATASET_READINESS.md#oporavak-prikupljanja-i-rezervacija-v5--7122026), [dokaz](evidence/n5-start-2026-12-07.json).

**N5 dnevna provjera zaštite, 3.12.2026.:** 496.087 potpunih parova, cijene 1,08065–1,08412, bez mismatch upozorenja ili odbijenih parova. Zaštita je blokirala nedostupnu L1 referencu i zastarjelu referencu pri brokerskim prekidima. TWS oporavak u 10:28 ostavlja samo **4.692/5.759 zdravih 5s prozora (81,47%)**; dan ne prolazi prihvat. Poslije oporavka 4.667 zagrijanih frameova, sva pravila dostupna. Pravila obnovljena do 4.12. u 19:24 Zagreb. Rezerviran novi **v4: trening 7./8.12., validacija 9.12., holdout 10.12.**, bez snižavanja kriterija. Runtime nije mijenjan; nula naloga/modela. N3 durable max 9,994 s, N5 i FX-12 ostaju otvoreni. [Detalji](N5_DATASET_READINESS.md#dnevna-provjera-zaštite-i-rezervacija-v4--3122026), [dokaz](evidence/n5-day-session-2026-12-03.json).

**Automatska FX provjera cijena, 3.12.2026.:** zasebni real-time L1 i tick BidAsk istog ugovora uspoređuju se prije pohrane. Neslaganje blokira cijeli par i nove FX BUY naloge, bilježi upozorenje/coverage gap i zahtijeva ponovno potvrđivanje nakon obnove. UI prikazuje blokadu i posljednji incident. **893/893 Release testova** i IBKR publish/guards prolaze. Runtime `29c1457` provjeren je na stvarnom read-only feedu: do 00:15:46 Zagreb prihvaćeno 176 parova, 30 obnova reference, bez tick reconnecta. Obnova L1 ispravlja početne prekide zbog mirovanja cijena. Zamrznuta minuta ima 42 potpuna para po 1,08383–1,08388, ali samo 9/11 kratkih barova; to nije reprezentativna sesija. Baza i dalje ima nula naloga/modela. Uzrok incidenta 2.12. nije dokazan, krug v3 ostaje odbijen, N5/FX-12 ostaju otvoreni. [Pravila](FX_FEED_CONSISTENCY.md), [dokaz](evidence/fx-feed-consistency-2026-12-03.json).

**N5 incident, 2.12.2026.: drugi trening dan ODBIJEN.** Svi spremljeni dnevni tickovi imaju cijene **0,00001–0,00073**, dok 480 odvojenih minutnih barova ima 1,08422–1,087065. Zabilježeno je 1.389 intervala neispravnog FX callbacka i ukupno 2.801 coverage zapis; 150 uporabljivih minuta i 1.411/5.759 strukturno zdravih 5s barova ne prolaze kriterije. Neispravne vrijednosti pojavljuju se već na SDK callbacku prije pohrane; točan uzrok TWS/SDK/prijenos nije potvrđen. Nakon 18:52 normalne cijene potvrđene su kontrolnim satom i izravnom protobuf/L1/tick probom. Dodan je samostalan read-only [FxFeedProbe](../scripts/FxFeedProbe/README.md). **Krug v3 ne prolazi; nema novog rezerviranog kruga, modela ili naloga.** [Detalji](N5_DATASET_READINESS.md#odbijeni-drugi-trening-dan--2122026), [dokaz](evidence/n5-rejected-day-2026-12-02.json).

**N5 prvi trening dan v3, 1.12.2026.:** cijeli fiksni prozor 09–17 Zagreb prolazi kriterije pokrivenosti: **480 opaženih minuta, 5.755/5.759 zdravih 5s barova (99,93%), 5.630 zagrijanih frameova**. Provjereno je 495.759 potpunih parova, bez duplikata/nepotpunih parova ili evidentiranih coverage prekida; sedam stale parova ostaje u izvorniku, sva pravila dostupna. Pravila obnovljena navečer do 2.12. oko 20:02. **N5 ostaje otvoren**, slijede drugi trening dan, validacija/holdout i provjera stvarnih labela. N3 nije zatvoren: durable max 10,42 s i SQLite commit max 1,98 s. Nema izmjene runtimea, novih strateških rezultata ili naloga. [Detalji](N5_DATASET_READINESS.md#prvi-cijeli-trening-dan-v3--1122026), [dokaz](evidence/n5-day-session-2026-12-01.json).

**N5 jutarnja sesija, 1.12.2026.:** read-only kolektor radi bez restarta. Fiksni početak 09:00–09:20 Zagreb: **22.955 potpunih parova, 239/239 zdravih 5s barova, 214 zagrijanih frameova**, bez odbijenih parova ili coverage prekida; sva pravila dostupna. Pravila obnovljena u 09:21 prije isteka prethodnih. Noćni audit čuva 13 zapisa prekida i jedan odbijeni stale dijagnostički zapis; oporavak nakon IBKR 1100/1102 potvrđen je oko 06:30. Spremanje i dalje prelazi pragove: jutarnji durable max 9,71 s, noćni 10,54 s; N3 nije zatvoren. **N5 ostaje otvoren**, rezervacija v3 nije mijenjana; cijeli dnevni prihvat nakon 17:00. Nema izmjene produkcijskog koda, treninga ili naloga. [Detalji](N5_DATASET_READINESS.md#jutarnja-sesija--1122026), [dokaz](evidence/n5-morning-2026-12-01.json).

**N5 oporavak, 30.11.2026.:** isti read-only kolektor ponovno prima stvarne EUR/USD tickove nakon korisnikove paper prijave. Kontrola 10:13–10:18 Zagreb ima **6.325 potpunih parova, 59/59 zdravih 5s barova i 34 zagrijana framea**. Osvježena su pravila i unaprijed rezerviran krug: trening 1./2.12., validacija 3.12., holdout 4.12. Ispravljena je Local/UTC usporedba dostupnosti pravila u offline pregledu; isti uzorak nakon ispravka ima 0 umjesto 6.325 parova bez dostupnih pravila. **859/859 testova** i IBKR guardovi prolaze. N5 ostaje otvoren; durable čekanje 8,51 s i kratko trajanje ne zatvaraju N3. [Detalji](N5_DATASET_READINESS.md#ponovno-aktivno-prikupljanje-i-rezervacija-v3--30112026), [dokaz](evidence/n5-resume-2026-11-30.json).

**N5 provjera i zaštite, 26.11.2026.:** dnevni prozor 09–17 Zagreb ima **0 tick datoteka** nakon TWS greške 1100 od 06:27. Noćna kopija ima 146.745 potpunih parova, cijene 1,09572–1,09787 i 5.152/5.699 zdravih 5s barova (90,4%). Ispravljeno je lažno prijavljivanje oporavka na osnovi otvorenog socketa, blokirana zakašnjela handshake spremnost tijekom prekida i uvedena provjera cijelog neispravnog FX para. **855/855 testova** i IBKR guardovi prolaze; read-only kolektor ponovno je pokrenut s izmjenama, ali svježe kotacije još nisu potvrđene. Pravila se nisu uspjela osvježiti. **N5 ostaje otvoren; rezervacija v2 ne prolazi prvi trening dan.** [Detalji](N5_DATASET_READINESS.md#provjera-i-zaštite-povezivanja--26112026), [dokaz](evidence/n5-collection-recovery-2026-11-26.json).

**N5 nastavak, 25.11.2026.:** implementiran je offline `fx-derive`: izvor ostaje nepromijenjen, izvedeni skup nosi potpuni popis izuzetih dijagnostičkih zapisa i obvezno vezane prekide. Stvarni skup 24.11. daje isti hash značajki i isti broj finalnih barova; **842/842 testa** i IBKR publish/guards prolaze. Prekinuti 25.11. nije prihvaćen: 120 heartbeat timeout faza, planirana pauza i nepotpun par označen Healthy; neobične spremljene cijene zahtijevaju dodatnu provjeru. Nova buduća rezervacija predviđa trening 26./27.11., validaciju 30.11. i holdout 1.12., uz nepromijenjene kriterije i uvjet stvarnog prihvata podataka. Kolektor je ponovno pokrenut bez naloga. **N5 ostaje otvoren.** [Detalji](N5_DATASET_READINESS.md#nastavak-i-izvedeni-skup--25112026), [dokaz](evidence/n5-resume-2026-11-25.json).

**N5 dnevna provjera, 24.11.2026.:** [prvi fiksni trening prozor 09–17 Zagreb](N5_DATASET_READINESS.md#cijela-prva-dnevna-sesija--24112026) zadovoljava kriterij pokrivenosti: **5.745/5.759 zdravih 5s barova (99,76%)**, 480 opaženih minuta i 5.520 zagrijanih frameova. Novi kontinuirani offline audit čuva prekide i izričito evidentira odbijene dijagnostičke zapise; sirovi skup time nije odobren za izvršni replay. **828/828 testova**, jutarnji paritet i IBKR guardovi prolaze. N5 ostaje otvoren. Dnevni dataset flush doseže 12,11 s, durable čekanje 23,50 s; spora faza je zapis punog manifesta, ne dokaz SQLite zastoja. Pravila osvježena do 25.11. 17:03 Zagreb. Kolektor nastavlja bez naloga i bez promjene runtimea. [Dokazi](evidence/n5-day-session-2026-11-24.json).

**N4, 23.11.2026.: završeno implementacijom i simulacijom.** [Signal → execution → automatski post-trade](N4_TRADE_LIFECYCLE.md) sada daje jedan rezultat po zatvorenom tradeu, ponderirane fillove i ažuriranje kasnih provizija bez duplikata. Sačuvan je izvorni feature/model/risk kontekst; stock history/snapshot dobio je strogu `asOf` granicu. **810/810 Release testova**, IBKR publish/guards i offline feature/decision parity prolaze. Migracija i read-only kolektor provjereni su nakon restarta u 14:45 Zagreb, bez naloga. N5 je sljedeća planirana točka. Stvarni paper ciklus, model shadow, FX-12 i puni 25/30/31 ostaju otvoreni. [Strukturirani dokaz](evidence/n4-trade-lifecycle-2026-11-23.json). Stariji checkpointi niže su povijesni.

N4 dopuna ima prednost pred starom tvrdnjom da nema automatskog produkcijskog post-trade pozivatelja: registrirani pozadinski worker sada rekonstruira zatvorene lifecycleove. Pregled R09/R13/R14 i ograničenja kalibracije dokumentirani su u N4; povijesni nalazi ostaju radi sljedivosti.

**N2, 20.11.2026.:** [kontinuirani streaming research i dokazi](N2_STREAMING_RESEARCH.md) implementirani su i offline provjereni: 773/773 testa, isti rezultat pri različitim blokovima i oporavku u novi pokušaj. Stvarni dvosatni replay ima 223.922 događaja bez resetiranja portfelja; provjeren je i prelazak ponoći. Aktualne FX labele su v3. Reprezentativni višednevni podaci/evaluacija ostaju N5/N7; N3 je sljedeća planirana točka. FX-12 i puni opseg 25/30/31 ostaju otvoreni. Nema approvala ili naloga.

Datum: 2026-09-21. Pregledana osnova: [`9f80683`](https://github.com/dejanakadex/aiTradingBot/tree/9f806833713d4b77f70275570e60dce2f8160aac).
Radni branch za nastavak: `trading-bot-v2`. Prijedlog nastavka: [V2_PLAN.md](V2_PLAN.md).

**Aktualizacija 20.11.2026.:** [pregled dovršenosti i sljedeći koraci](NEXT_STEPS_2026-11-20.md) povezuje novije dokaze, 741 prolazni lokalni test i preostale blokade. Nalazi i opis koda niže povijesni su, osim izričitih dopuna; ne predstavljaju ponovljenu potvrdu svake stare greške. DLL je danas obvezan, EUR/USD feed radi, a `MarketDataValidator` uvažava trajanje 1m/5m/15m barova. Produkcijski poziv post-trade analize i dalje nije pronađen; jedan-replay/200k limit bio je potvrđen prije N2, koji uklanja 200k blokadu za FX trade replay. Stari history put bez `asOf` ostaje zaseban nalaz. Stvarni paper E2E ostaje otvoren.

## Sažetak

Dopuna 26.10.2026.: stvarni FX kolektor ima valjan spremljeni quote uzorak, ali nije radio cijelu noć: TWS socket zatvoren je u 22:45 UTC, a kasniji reconnect odbijen. Nedovoljan 26-bar warmup pretežno dolazi iz praznih 5s intervala, dodatno iz stroge vremenske provjere. Windows Time servis je zaustavljen; uzrok negativne receive/event razlike treba potvrditi nakon sinkronizacije. Novi offline audit reproducira samo tri zagrijana 5s framea; dva bara razlike prema live auditu ostaju navedena u [operativnom izvještaju](FOREX_COLLECTION.md#provjera-26-listopada-2026). FX-12 nije zatvoren.

Operativna dopuna 25.10.2026.: EUR/USD kolektor sada ima aktivan zaseban profil, trajnu bazu i Parquet. Stvarno pokretanje otkrilo je nedostatak rollout i post-trade tablica koji ranije testiranje djelomične sheme nije uhvatilo; forward migracija i provjera svih mapiranih stupaca to popravljaju uz očuvanje podataka. TWS veza i 1.425 spremljenih barova potvrđeni su, s jednom povijesnom prazninom. [Dokaz i granice kolektora](FOREX_COLLECTION.md). Prikupljanje čeka sesiju, a nalozi su blokirani u adapteru; nema potvrde model shadowa ili stvarnog izvršenja.

Naknadna dopuna 25.10.2026., FX-12 priprema: read-only inventar postojeće konfiguracije/SQLite dokaza i protokol stvarnog paper testa otkrivaju nedostajuće FX profile, bazu na zadanoj lokaciji i zatvorenu sesiju. Offline provjera ne daje dopuštenje naloga; stvarni model shadow, brokerova pravila i entry/fill/zaštita/exit još moraju biti potvrđeni. Ispravljen je UTC binding datuma pregledanih izvršnih pravila. [FX-12 opseg i blokade](FX12_PAPER_PROTOCOL.md). Nema stvarnog naloga ni promjene live enablementa.

Naknadna dopuna 25.10.2026., FX-11: uklonjena je stock-only pretpostavka onboardinga za FX. Model shadow ima zasebne trajne dokaze i gateove po strategiji, a UI prikazuje valutne jedinice i razloge blokade. Operativni startup i cijela regresija prolaze (680/680). TWS veza i 60 MIDPOINT barova ponovno su potvrđeni; nema živog shadow uzorka u zatvorenoj sesiji ni odobrenog produkcijskog modela. [Opseg i granice FX-11](FX11_ONBOARDING.md). Nije omogućen live trading ni proveden stvarni paper nalog.

Naknadna dopuna 25.10.2026., FX-10: dodan je ograničeni bid/ask replay s istim FX agregatima/featureima/signalima, FX izvršnim labelama, vremenskom evaluacijom i zasebnim lokalnim klasifikatorom/regresorom. Model ima ručni approval/rollback i opt-in spoj s FX-9. Dokazi su sintetski Parquet/SQLite, LightGBM i fake broker; nema stvarnog odobrenog modela ni IBKR filla. Hipotetska likvidnost, broker race/disconnect paritet i zajednički portfolio replay ostaju ograničenja; točke 25/30/31 ostaju otvorene. [FX-10 ugovor i operativni postupak](FX10_RESEARCH.md).

Naknadna dopuna 25.10.2026., FX-9: eksplicitno pripremljeni FX plan dobiva zajedničku trajnu rezervaciju, zapis FX risk ulaza i završnu provjeru prije postojećeg order/exit lifecyclea. CASH callbackovi razlikuju cijele parove; podržani su legacy i protobuf fill/provizija callbackovi. FixedBracket, AtrTrailing, partial/cancel/timer i restart pokriveni su simulatorom; ukupno 638/638 testova. Izvršavanje je opt-in, long, paper, USD-kotirani par i potvrđen USD račun. Automatski odobreni FX modeli, cross-currency izvršavanje, stvarno prihvaćanje naloga i izlaz ispod brokerskog minimuma nisu potvrđeni. Time se ne zatvaraju točke 25/30/31. [Operativne granice FX-9](EURUSD_READINESS.md#fx-9--nalozi-i-pozicije).

Naknadna dopuna 25.10.2026., FX-8: uveden je zaseban deterministički FX sizing/risk/cost servis. Primjenjuje postojeće monetarne limite u USD i pregledana brokerska pravila, uz minimalne provizije i oba valutna kraka. To ne zatvara izvorni nalaz o povezivanju komponenti: automatsko sastavljanje reconciled portfelja, FX-aware atomske rezervacije i order lifecycle integracija pripadaju FX-9; nema nove potvrde stvarnog izvršavanja. Detalji i dokazi vode se u [FX planu](EURUSD_READINESS.md#fx-8--veličina-risk-i-troškovi) i [statusu](IMPLEMENTATION_STATUS.md).

Projekt već ima povezanu aplikacijsku arhitekturu: prikupljanje barova, feature/pattern obradu, AI analyzer i critic, strategiju, risk engine, naloge, upravljanje izlazom, SQLite i Blazor dashboard. Nije potreban novi projekt od nule.

Glavni problem su prijelazi između tih komponenti. Postoje provjere u pojedinačnim servisima koje produkcijski tok ne hrani potrebnim podacima ili koje ne pokrivaju stvarni redoslijed broker callbackova. Prioritet su ispravno izvršavanje, pouzdana evidencija i ponovljiv replay prije dodavanja modela.

Ovo je izvorno bio statički pregled izvornog koda, konfiguracije, migracija i testova. Nalazi ispod čuvaju početno obrazloženje, a naknadno dodani status uz pojedini nalaz bilježi što je implementirano. Provjera sa službenim IBKR DLL-om i stvarnom TWS paper sesijom i dalje nije zamijenjena unit/integration testovima.

## Obuhvat i arhitektura

Pregledani su README, solution i svih šest projekata, DI registracije, konfiguracija, hosted servisi, broker/AI granice, persistence, UI kontrole te postojeća testna pokrivenost. Prije čišćenja bilo je 1.077 praćenih datoteka: 271 datoteka projekta, 803 generirane datoteke i tri datoteke runtime baze. U izvornom kodu testova pronađeno je 180 metoda označenih s `[Fact]` ili `[Theory]`; to nije broj izvršenih testnih slučajeva.

| Projekt | Uloga i stanje |
| --- | --- |
| `TradingBot.Domain` | Modeli, enumovi i osnovne invarijante cijena, pozicija i naloga. |
| `TradingBot.Application` | Ugovori servisa, konfiguracija i DTO modeli. |
| `TradingBot.Infrastructure` | Glavna logika, kanali, background servisi, OpenAI i uvjetno kompilirani IBKR adapter. |
| `TradingBot.Persistence` | EF Core 10, SQLite, migracije, audit tablice i popravak poznatih odstupanja sheme. |
| `TradingBot.Web` | Blazor Server dashboard, analytics, health endpointi i razvojna dijagnostika. |
| `TradingBot.Tests` | xUnit, in-memory SQLite i fake broker; postoje testovi mnogih zaštita, ali nedostaju ključni scenariji između servisa. |

Glavni tok:

```mermaid
flowchart TD
    A[IBKR barovi] --> B[SQLite i candle kanal]
    B --> C[Pattern i quality gate]
    C --> D[Snapshot i AI analyzer]
    D --> E[AI critic i strategija]
    E --> F[Risk i veličina pozicije]
    F --> G[Order manager i broker]
    G --> H[Fillovi i upravljanje izlazom]
    H --> I[Trade evidencija i dashboard]
```

Pozitivne postojeće osnove:

- Zadana konfiguracija koristi `AnalysisOnly`; live trading ima dodatnu eksplicitnu zastavicu i provjeru broker okruženja.
- AI nema pristup brokeru: strukturirani rezultat prolazi validator, strategiju i deterministički risk engine.
- Analyzer i critic odbijaju trgovanje kod nevaljanog izlaza i neuspjelog spremanja rezultata.
- Postoje početni reconciliation, provjera zaštitnog stopa, ATR trailing i audit promjena stopa.
- Podaci se spremaju prije objave candle događaja; povijesni seed ne pokreće automatski stare trade signale.
- `IDbContextFactory`, bounded channels, cancellation i jedinstveni indeks candle identiteta predstavljaju korisnu osnovu za nastavak.

## Prioriteti nalaza

**P1**: riješiti prije oslanjanja na automatsko broker izvršavanje. **P2**: riješiti prije pouzdanog istraživanja, ML evaluacije ili operativnog proširenja. Nema tvrdnje da su svi mogući runtime problemi pronađeni.

### R01 — P1: dnevne risk zaštite nemaju stvarnu povijest tradeova

Status: **riješeno u točki 13** — produkcijski pipeline bira račun prema operating modu, potvrđuje ID broker sesije i učitava zatvorene tradeove aktualne New York sesije prije risk odluke.

Izvor: [PatternDecisionBackgroundService.cs](../TradingBot.Infrastructure/Background/PatternDecisionBackgroundService.cs#L282), `ProcessPatternAsync`; [RiskEngine.cs](../TradingBot.Infrastructure/Services/RiskEngine.cs).

Poziv `EvaluateAsync` uvijek dobiva `Array.Empty<Trade>()`. Zato provjere dnevnog gubitka, broja tradeova, uzastopnih gubitaka i cooldowna ne vide stvarne zatvorene tradeove, iako ih sam `RiskEngine` zna provjeravati. Postojeći unit testovi daju povijest izravno engineu i ne dokazuju ispravnost ovog pozivatelja. Uz to ovaj poziv koristi `IbkrSettings.AccountId`, dok se za paper način drugdje bira `PaperAccountId`.

Popravak: jedinstveno odabrani broker račun i dohvat provjerene povijesti za definiranu trading sesiju. Test: nakon stvarno evidentiranih gubitaka kandidat kroz cijeli pipeline mora biti odbijen prije slanja naloga.

### R02 — P1: iscrpljen leverage limit može se zanemariti

Status: **riješeno u točki 13** — svi obvezni kapaciteti sudjeluju u minimumu; nulti ili negativni buying-power/leverage/portfolio kapacitet odbija nalog, uz testove točne granice i prekoračenja.

Izvor: [PositionSizer.cs](../TradingBot.Infrastructure/Services/PositionSizer.cs#L51), linije 51–63.

`Where(q => q > 0m)` uklanja nulti limit prije izračuna minimuma. Ako je `leverageRemaining = 0`, a ostali limiti pozitivni, sizer ipak vraća pozitivnu količinu. Primjer: limiti količine `[10, 10, 100, 0]` daju 10 umjesto 0. Trenutni limit broja pozicija može blokirati dio takvih situacija, ali sizer sam ne provodi obećanu granicu.

Popravak: nula u bilo kojem obveznom kapacitetu mora odbiti ulaz. U istom koraku definirati dopuštenu količinu i korak cijene instrumenta te vrednovanje postojeće izloženosti. Test: leverage točno na granici i preko granice, uz pozitivnu buying power.

### R03 — P1: maximum-holding izlaz može više puta prodati istu poziciju

Status: **riješeno u točkama 15, 23 i 24** — time/operator izlaz ima trajni intent i stanje, čeka potvrdu otkaza entry ostatka i oba zaštitna naloga, serijalizira konkurentne događaje te provjerava trajni rok od prvog filla neovisno o svijeći. Stvarni IBKR paper slijed ostaje za točku 31.

Izvor: [ExitManagementService.cs](../TradingBot.Infrastructure/Services/ExitManagementService.cs#L371), `SubmitMaximumHoldingExitAsync` i `HandleOrderUpdateAsync`.

Nakon isteka vremena šalje se market SELL za cijeli `FilledQuantity`. Ne sprema se identitet tog izlaza u lifecycle zapis, ne prelazi se u `ExitPending` i nema koordinacije sa starim zaštitnim stopom. Obrada callbackova traži samo entry ID ili stop ID, pa fill tog market izlaza ne zatvara lifecycle zapis. Sljedeći candle može poslati još jedan SELL; postojeći stop također može ostati aktivan.

Popravak: idempotentan izlaz s trajnim ID-em i stanjem, usklađivanje preostale neto količine i koordinacija izlaznih naloga uz broker potvrde. Test: više candle događaja nakon timeouta, dupli callbackovi, djelomični fill i utrka market izlaza sa stopom; ukupno prodana količina ne smije prijeći kupljenu.

### R04 — P1: stvarni execution callback svako izvršenje označava kao potpuno

Status: **riješeno u točki 15** — pojedinačna execution količina odvojena je od kumulativnog order statusa; ponovljeni i različito poredani callbackovi obrađuju se idempotentno. Stvarni TWS adapter još treba zaseban build/test sa službenim DLL-om.

Izvor: [IbkrBrokerService.cs](../TradingBot.Infrastructure/Services/IbkrBrokerService.cs#L620), `execDetails`; [ExitManagementService.cs](../TradingBot.Infrastructure/Services/ExitManagementService.cs#L232).

`execDetails` bez obzira na ostatak naloga postavlja `Status = "Filled"` i `RemainingQuantity = 0`, a količinu uzima iz `execution.CumQty`. Kod djelomičnog izvršenja stopa exit servis stoga može zatvoriti cijeli lokalni trade dok broker još drži ostatak pozicije. Fake broker testovi proizvode pravilne djelomične statuse i ne provjeravaju ovu transformaciju stvarnog adaptera.

Popravak: odvojiti pojedinačni execution od kumulativnog order statusa i uskladiti ih bez pretpostavljanja krajnjeg stanja. Testirati točne adapter callbackove u oba redoslijeda (`execDetails` prije/poslije `orderStatus`) i ponovljene događaje.

### R05 — P1: fill može stići prije registracije zaštite ulaza

Status: **riješeno u točki 15** — intent se sprema prije submitanja, callback-first zapis se spaja s intentom, a exit registracija učitava već spremljeni rani fill.

Izvor: [ApprovedOrderExecutionBackgroundService.cs](../TradingBot.Infrastructure/Background/ApprovedOrderExecutionBackgroundService.cs), `ExecuteAsync`; [ExitManagementService.cs](../TradingBot.Infrastructure/Services/ExitManagementService.cs#L91), `RegisterApprovedEntryAsync` i `HandleOrderUpdateAsync`.

Prvo se šalje entry, a tek nakon rezultata upisuje exit-management zapis. Callback koji stigne u tom intervalu nema zapis i ne čeka njegov nastanak. Registracija ponavlja samo fill količinu iz prvotnog rezultata submit poziva, koji je mogao biti samo potvrda slanja. Taj mogući redoslijed može ostaviti poziciju bez registriranog tradea i zaštite; monitor koji kreće od lokalnih tradeova ne može otkriti trade koji nije upisan.

Popravak: trajni intent prije slanja i obrada ranih fillova/reconciliation nad broker stanjem. Test: fill tijekom submit poziva, prije DB upisa, zatim restart između svakog koraka.

### R06 — P1: stop stanje i provjera zaštite nisu dovoljno pouzdani

Status: **riješeno u točki 15** — order metadata su strukturirana, stop tranzicija se potvrđuje broker callbackom, monitor provjerava stranu/tip/količinu/cijenu, a svi događaji iste pozicije koriste isti lock.

Izvor: [ExitManagementService.cs](../TradingBot.Infrastructure/Services/ExitManagementService.cs#L388), `TryRaiseStopAsync`; [OrderManager.cs](../TradingBot.Infrastructure/Services/OrderManager.cs#L311), `UpsertOrderStatusAsync`; [ProtectiveStopMonitor.cs](../TradingBot.Infrastructure/Services/ProtectiveStopMonitor.cs).

- Nakon `TryRaiseStopAsync` postavljaju se BE/trailing zastavice iako metoda može preskočiti promjenu ili odbiti nalog. Trailing grana bezuvjetno postavlja `State = Trailing` i može prepisati prethodno postavljen `Faulted`.
- Order status update zamjenjuje cijeli `RawJson` i uklanja role/request metapodatke. Monitor upravo u tom JSON-u traži oznaku zaštitnog stopa, pa ga kasniji status može učiniti neprepoznatljivim.
- Monitor provjerava postoji li odgovarajući ID po simbolu, ali ne potvrđuje odgovaraju li strana, broker količina i stop cijena cijeloj preostaloj poziciji.
- Candle obrada zaključava po simbolu, a fill obrada po broker ID-u; isti lifecycle zapis time nije zaštićen jednim zaključavanjem.

Popravak: strukturirana order polja, potvrđene state tranzicije i jedna serijalizacija događaja po poziciji. Testovi trebaju odbijenu modifikaciju, premali stop, izgubljene metapodatke i istovremeni fill/candle.

### R07 — P1: cancel, nepoznati submit i idempotencija traže trajniji lifecycle

Status: **riješeno u točki 15** — uvedeni su trajni business intent, stabilni ključevi, potvrđeni cancel, jedinstveni broker/intent indeksi i fail-closed reconciliation svakog nerazriješenog intenta.

Izvor: [IbkrBrokerService.cs](../TradingBot.Infrastructure/Services/IbkrBrokerService.cs), `CancelOrderAsync`; [OrderManager.cs](../TradingBot.Infrastructure/Services/OrderManager.cs), `SubmitOrderToBrokerAsync`, `PersistOrderAsync`, `BuildOrderIdempotencyKey`; [BrokerStateReconciliationService.cs](../TradingBot.Infrastructure/Services/BrokerStateReconciliationService.cs); [ServiceCollectionExtensions.cs](../TradingBot.Infrastructure/ServiceCollectionExtensions.cs).

Adapter nakon `cancelOrder` odmah vraća `true`; manager to sprema kao `Cancelled` bez čekanja broker potvrde. Submit se šalje prije trajnog zapisa intenta. Callback može upisati order s praznim simbolom, nakon čega submit dodaje drugi zapis za isti broker ID. Indeks broker ID-a nije jedinstven; `ClientOrderKey` jest jedinstven samo za neprazne vrijednosti. Lockovi su po instanci, a manager je transient. Ključ uključuje vrijeme zahtjeva, pa novi zahtjev nakon restarta može imati drugi ključ za istu poslovnu namjeru.

Zapis `PendingBrokerConfirmation` s praznim broker ID-em izostavlja se iz usporedbe otvorenih lokalnih naloga. U situaciji bez drugih mismatcha time reconciliation može propustiti nerazriješenu namjeru. Postojeći test ponavljanja istog zahtjeva ne pokriva crash prije persistencea niti novi zahtjev s novim timestampom.

Popravak: trajni business ID, pending intent, potvrđeni cancellation, deduplikacija događaja i obvezno razrješenje svih nepoznatih stanja prije readinessa. Bracket već koristi parent/transmit polja; dodatno treba provjeriti dosljednost djece i oporavak nakon odbijenog child naloga.

### R08 — P1: UI zatvaranje ne šalje izlaz, a reconnect može poništiti pauzu

Status: **riješeno u sigurnosnom opsegu točke 15** — Pause/Kill su trajna korisnička dozvola odvojena od readinessa, Close šalje koordinirani izlaz, Kill otkazuje otvorene naloge, a reconnect ne vraća trgovanje mimo te dozvole. Potpuna runtime promjena broker account contexta nije time automatski odobrena.

Izvor: [TradingControlService.cs](../TradingBot.Infrastructure/Services/TradingControlService.cs#L63), [RuntimeBrokerReconciliationHostedService.cs](../TradingBot.Infrastructure/Background/RuntimeBrokerReconciliationHostedService.cs), [Index.razor](../TradingBot.Web/Pages/Index.razor).

`CloseCurrentPositionAsync` samo postavlja pauzu i audit zapis; nema naloga koji zatvara poziciju. Kill switch mijenja engine state, ali ne otkazuje broker naloge. Nakon reconnecta reconciliation može postaviti `Ready`/enabled bez očuvanja prethodne ručne pauze ili kill switch odluke. Runtime promjena operating modea također nije potpuna promjena connection/account lifecyclea: neki servisi koriste početne options vrijednosti.

Popravak: odvojiti broker readiness od trajne korisničke dozvole za trgovanje, definirati točne semantike Pause/Close/Kill i jedinstveni account context. Test: pauza i kill moraju preživjeti reconnect/restart; Close mora pratiti stvarno zatvaranje preostale količine.

### R09 — P1: bar freshness ne uvažava trajanje timeframea

Izvor: [MarketDataValidator.cs](../TradingBot.Infrastructure/Services/MarketDataValidator.cs#L53), [StreamingBarCompletionBuffer.cs](../TradingBot.Infrastructure/Services/StreamingBarCompletionBuffer.cs), `IbkrBrokerService.ToMarketBar`.

Isti `MaximumCandleAgeSeconds = 300` uspoređuje se s timestampom svih barova. Buffer isporučuje prethodni bar tek kad stigne novi timestamp. Za barove označene vremenom početka, zatvoreni 15m bar tada već ima starost oko 900 sekundi i bit će odbačen; 5m bar dolazi na granicu ili preko nje. Seed dopušta stare podatke, a kasniji quality gate provjerava broj/trend viših timeframeova bez njihove posebne freshness provjere. Zato početna povijest može prikriti izostanak novih viših barova.

Popravak: eksplicitni početak/kraj bara, vrijeme primitka i freshness u odnosu na zatvaranje svake serije. Test: realistični timestampovi za 1m/5m/15m uz kašnjenje, zadnji bar sesije, out-of-order i prazninu u podacima. Potvrditi timestamp konvenciju na stvarnom TWS feedu.

### R10 — P1: spread i quote freshness nisu povezani s feedom

Status: **riješeno u točki 16 za execution put** — finalni gate neposredno prije submitanja zahtijeva potpuni svježi bid/ask, ograničava timestamp skew i spread, provjerava dob plana/risk odluke te ponovno čita aktualno broker risk stanje u paper/live načinu. Stvarnu kvalitetu i latenciju IBKR paper fillova još treba izmjeriti u točki 17.

Izvor: [MarketSnapshotService.cs](../TradingBot.Infrastructure/Services/MarketSnapshotService.cs#L33), [StrategyEngine.cs](../TradingBot.Infrastructure/Services/StrategyEngine.cs#L147), `PatternDecisionBackgroundService` i `ApprovedOrderExecutionBackgroundService`.

Izvorni snapshot put i dalje može koristiti candle close kao analitičku referencu, ali više nije autoritet za submit: nalog ne prolazi bez zasebnog canonical bid/ask događaja i finalne provjere. Trajna portfolio rezervacija uvedena je u točki 13, a execution claim i konfliktna koordinacija u točki 14.

Verifikacija uključuje nedostajući/stari quote, istekli plan, edge koji ne pokriva troškove te audit svih order-policy procjena. Paper rollout treba još potvrditi promjenu stvarne pozicije/naloga i broker latenciju na TWS-u.

### R11 — P2: audit i post-trade tok nisu zatvorena cjelina

Izvor: [PostTradeAnalysisService.cs](../TradingBot.Infrastructure/Services/PostTradeAnalysisService.cs), [PatternDecisionBackgroundService.cs](../TradingBot.Infrastructure/Background/PatternDecisionBackgroundService.cs#L411), `ExitManagementService.CloseRecordAsync`.

Pretraga poziva `StoreCompletedTradeAnalysisAsync` nalazi implementaciju, ugovor i test, ali nema produkcijskog pozivatelja. Stoga post-trade analytics ne treba tumačiti kao automatski popunjenu evidenciju kompletnog toka. Fixed-bracket put nema isti trade lifecycle kao ATR put. Pipeline audit helper hvata grešku upisa i samo logira da je kandidat fail-closed, a ne vraća neuspjeh koji bi zaustavio daljnju obradu.

Popravak: zajednički correlation ID od candle/snapshota do executiona i zatvorenog tradea; automatski idempotentan post-trade zapis za sve exit načine; audit koji je obvezan mora moći blokirati odobrenje. Test: cijeli ciklus entry → partial fills → exit → točno jedan post-trade zapis te kvar DB-a prije odobrenja.

### R12 — P2: provizije i execution količine nisu potpuna knjiga izvršenja

Status: **riješeno u točki 15** — svaki broker execution ima vlastitu količinu/cijenu i jedinstveni ID, kumulativni status ostaje odvojen, a kasna provizija ažurira isti execution i total naloga bez dupliciranja filla.

Izvor: [IbkrBrokerService.cs](../TradingBot.Infrastructure/Services/IbkrBrokerService.cs#L620), `commissionAndFeesReport`; [OrderManager.cs](../TradingBot.Infrastructure/Services/OrderManager.cs#L341).

Naknadna provizija ostaje u memorijskom dictionaryju i ne pokreće ažuriranje već spremljenog executiona. Execution zapis po jedinstvenom ID-u sadrži kumulativni `FilledQuantity`, uz cijenu zadnjeg fill-a; to se ne smije zbrajati kao količina pojedinačnih fillova. Status događaj bez execution ID-a dobiva sintetski ID pa je potrebno uskladiti status i stvarne executions prije P/L i trening labela.

Popravak: nepromjenjiv fill s pojedinačnom količinom, odvojeni kumulativni status i naknadno povezivanje provizije po execution ID-u. Test: provizija nakon fill-a, reconnect replay, dupli fill i djelomično zatvaranje.

### R13 — P2: vremenska konzistentnost podataka i featurea

Izvor: [MarketDataPipeline.cs](../TradingBot.Infrastructure/Services/MarketDataPipeline.cs), [CandleHistoryService.cs](../TradingBot.Infrastructure/Services/CandleHistoryService.cs), [FeatureEngine.cs](../TradingBot.Infrastructure/Services/FeatureEngine.cs), [MarketSnapshotService.cs](../TradingBot.Infrastructure/Services/MarketSnapshotService.cs).

- Postojeći candle timestamp u bazi ne ažurira OHLCV, iako dolazni candle može dalje biti objavljen. Ako seed sadrži još otvoreni bar, kasniji finalni bar može ostati različit u bazi i događaju.
- Povijest nema `asOf` granicu: queued događaj ili budući replay može dobiti candleove novije od vremena odluke. Tri timeframea čitaju se zasebno.
- VWAP se računa preko dostavljenog prozora bez resetiranja na početku sesije. Detector koristi drugačiji prozor od snapshota; isto ime indikatora ne znači isti izračun.
- Ravni niz bez dobitaka/gubitaka u RSI izračunu završava na 100. Jedinice volatilnosti treba eksplicitno imenovati: standardna devijacija povrata je omjer, dok konfiguracija koristi naziv `Percent`.

Popravak: canonical closed-bar dataset, event-time snapshot, zajedničke definicije featurea i session VWAP. Testirati look-ahead zabranu, idempotentne korekcije bara, session granice, flat RSI i jedinice.

### R14 — P2: quality score nije kalibrirana vjerojatnost

Izvor: [PatternDetector.cs](../TradingBot.Infrastructure/Services/PatternDetector.cs), [PatternQualityGate.cs](../TradingBot.Infrastructure/Services/PatternQualityGate.cs), [PatternDetectorOptions.cs](../TradingBot.Infrastructure/Options/PatternDetectorOptions.cs).

Weighted quality i contextual gate već postoje. Potrebni su precizniji negativni slučajevi: neke komponente engulfing/breakout scorea dosežu maksimum već samim prolaskom osnovnog uvjeta, hammer koristi meke scoreove i za geometriju, a double-bottom potvrda može ostati vezana uz raniji neckline break. Deduplikacija je po simbolu i patternu, bez timeframea. Nedostajuća geometrija/volume/context vrijednost može preskočiti odgovarajuću provjeru.

Popravak: dokumentirati hard uvjete, scoreove i njihovu domenu; odvojiti score od statističke vjerojatnosti ishoda; dedupe uključuje timeframe. Ocjenjivati na svim kandidatima i odbijenim slučajevima, uz troškove i neovisni vremenski test.

### R15 — P2: AI retry i usage evidencija ne predstavljaju svaki HTTP pokušaj

Izvor: [OpenAiMarketAnalyzer.cs](../TradingBot.Infrastructure/Services/OpenAiMarketAnalyzer.cs), [OpenAiTradeCritic.cs](../TradingBot.Infrastructure/Services/OpenAiTradeCritic.cs), [AiUsageLimiter.cs](../TradingBot.Infrastructure/Services/AiUsageLimiter.cs).

Usage provjera i upis su po završenom analyzer/critic pozivu, izvan retry petlje. Više HTTP pokušaja zato daje jedan usage zapis. Provjera nije atomska rezervacija i paralelni zahtjevi mogu proći istu preostalu kvotu. Catch za `HttpRequestException` ponavlja i iznimku nastalu zbog netransient statusa kad preostaje pokušaja. Greška upisa usage zapisa se logira bez zaustavljanja rezultata.

Popravak: dijeljen HTTP klijent/policy, odvojene metrike poslovnog poziva i pojedinog pokušaja, rezervacija budžeta te retry samo za izričito odabrane slučajeve. Prompt/model verzije već postoje; dodati verziju featurea i odluke. LLM confidence se ne smije prikazivati kao potvrđena vjerojatnost profita.

### R16 — P2: operativna pouzdanost i deploy nisu završeni

Status: **djelomično riješeno kroz točke 6, 15, 17, 19 i 20** — collection ima per-stream health/reconnect i zasebne tick pretplate, broker lifecycle i reconciliation su trajni, a rollout monitor automatski suspendira instrument na feed/order/reconciliation mismatchu. Službeni IBKR DLL build lokalno prolazi. Autentikacija operativnih endpointova, market calendar, stvarni TWS paper callback test, mjerenje tick throughputa i produkcijski backup/restore postupak ostaju otvoreni.

Izvor: [MarketDataSubscriptionHostedService.cs](../TradingBot.Infrastructure/Background/MarketDataSubscriptionHostedService.cs), [Program.cs](../TradingBot.Web/Program.cs), [MigrationHostedService.cs](../TradingBot.Persistence/MigrationHostedService.cs), [TradingBot.Infrastructure.csproj](../TradingBot.Infrastructure/TradingBot.Infrastructure.csproj).

- Jedan neuspjeli market stream može ostati neprimijećen dok `Task.WhenAll` čeka ostale aktivne streamove; prikupljanje je vezano uz trading readiness. Za dataset treba samostalna collection readiness i heartbeat po streamu.
- Dedupe dictionaryji u background/exit servisima nemaju ograničen rok zadržavanja. Potreban je bounded retention za dug rad.
- Reconciliation koristi cache otvorenih naloga; stvarni adapter ga ne gradi kao izolirani svježi snapshot pri svakom zahtjevu. Testirati nestale naloge nakon reconnecta i snapshot granice.
- Trading raspored pokriva sate/dane, ali nema kalendar blagdana i ranih zatvaranja tržišta.
- Web nema ugrađenu autentikaciju/autorizaciju za dashboard kontrole. Ako se izlaže mreži, pristup treba ograničiti i autentificirati; lokalni launch profil sam po sebi nije dokaz javne izloženosti.
- Startup mijenja DB shemu i radi dodatni schema repair. Postoje testovi poznatih repair slučajeva; treba dodati backup/restore i upgrade iz stvarnih prethodnih shema. SQLite je prihvatljiv početak za trenutni opseg, ali tick/L2 volumen treba odvojeno izmjeriti.
- Realni broker kod kompajlira se samo kad postoji `CSharpAPI.dll` na konfiguriranoj putanji. Točke 19 i 20 lokalno su izgrađene sa službenim DLL-om, ali taj build ne potvrđuje stvarno TWS paper ponašanje ni feed prava. .NET 10 `global.json`, usklađeni Microsoft paketi i CI već su u branchu.

## Testna strategija nakon potvrde plana

Postojeći testovi pokrivaju mnogo happy-path i negativnih scenarija: risk engine, strategy gating, API fallback, fake partial fills, reconciliation mismatch, exit trailing, schema repair i UI analytics. Nedostajući najvažniji sloj je puni lifecycle s realističnim callbackovima i prekidima između koraka.

Minimalni redoslijed:

1. Risk kroz produkcijski pozivatelj: dnevni gubitak i iscrpljena izloženost.
2. Entry/fill/stop race, djelomični izlaz, cancel potvrda, timeout izlaz i duplikati.
3. Restart na svakoj trajnoj granici; očuvanje pause/kill i razrješenje unknown naloga.
4. Stvarni 1m/5m/15m timestampovi, bid/ask freshness, seed/final update i deterministički replay.
5. Trade ledger, naknadne provizije i post-trade zapis kroz cijeli tok.
6. Build bez IBKR DLL-a i build/test s odobrenom verzijom službenog DLL-a; zatim nadzirani TWS paper scenariji.

## Izvršene provjere i ograničenja

- Pregled izvornog koda i call-site pretrage; provjera da uklonjeni sadržaj pripada generiranim mapama ili runtime bazi.
- `dotnet test TradingBot.sln --no-restore` nije pokrenuo testove: `dotnet: command not found` (exit 127). SDK nije dostupan; pokušaj dohvata službenog instalacijskog programa istekao je na proxy vezi. Build, test prolaznost i runtime ponašanje nisu potvrđeni.
- Naknadno je solution prebačen na .NET 10 LTS i provjeren kroz GitHub Actions. Nakon točke 15 Release build prolazi svih 290 testova bez preskočenih testova. Ta provjera koristi fallback kompilaciju bez službenog IBKR DLL-a.
- Nisu slani OpenAI zahtjevi niti broker nalozi; nisu mijenjani trading kod, postavke ili migracije.
- Ograničena pretraga credential obrazaca u izvornim tekstualnim datotekama nije našla podudaranja. To nije potpuni pregled Git povijesti, baze ili binarnih datoteka.
- Prošli su `git diff --check` i `git diff --cached --check`, XML/JSON provjera praćenih project/config datoteka, provjera lokalnih dokumentacijskih poveznica i ignore pravila. Sve prethodno praćene datoteke izvan dogovorenog čišćenja, README-a i `.gitignore` uspoređene su s osnovnim commitom i ostale su identične bajt po bajt. Nakon dodavanja dvaju dokumenata branch ima 273 praćene datoteke.

## Čišćenje u ovom branchu

- Uklonjeno 803 praćenih generiranih datoteka: `.verify-bin` 268, `.vs` 16, `bin` 366, `obj` 153.
- Tri datoteke `TradingBot.Web/Data/trading.db*` uklonjene su iz Git praćenja; lokalne kopije sačuvane su i provjerene hashom prije/poslije.
- `.gitignore` sada pokriva navedene build/IDE mape, test/coverage rezultate, runtime SQLite baze i sidecare, logove i lokalne settings datoteke.
- Migrations, izvorni kod, UI assets i zajednička konfiguracija ostaju praćeni. Placeholder servisi nisu brisani jer su neki namjerno dio fallback registracije.
- README je usklađen s utvrđenim stanjem i povezan s ovim pregledom i planom. Povijest repozitorija nije prepisivana: stare verzije generiranih datoteka i baze ostaju u ranijim commitovima.
- Kod prelaska na ovaj branch iz starog checkouta napraviti vlastitu sigurnosnu kopiju runtime baze prije switcha: Git može ukloniti prethodno praćene datoteke. Sačuvana kopija iz ove revizije nalazi se samo u radnom checkoutu ove sesije.
