# N5 — zamrznuti podaci i unaprijed rezervirane vremenske podjele

## N5 v6 zatvoren bez prolaza 18.12.2026.

[Završni presjek](FX_PAUSE_2026-12.md) i [mjerenja](evidence/fx-pause-final-2026-12-18.json) odnose se na izvornu [rezervaciju v6](evidence/n5-reserved-splits-v6-2026-12-09.json). Sati su za Zagreb. Za dnevni prag trebaju barem 360 upotrebljivih minuta i 5.472 od 5.759 zdravih finalnih barova od 5 s (95 %).

| Dan, 09–17 | Bid/ask parovi | Minute | Barovi od 5 s | Pokrivenost | Dnevni prag |
| --- | ---: | ---: | ---: | ---: | --- |
| Trening 14.12. | 472.006 | 480 | 5.742 | 99,70 % | prolazi |
| Trening 15.12. | 371.705 | 480 | 5.728 | 99,46 % | prolazi |
| Validacija 16.12. | 456.337 | 449 | 5.369 | 93,23 % | ne prolazi |

U validaciji nedostaju 103 zdrava bara do praga. SQLite bilježi neprekinutu prazninu od 09:00 do 09:31:30,476, a dnevni audit ukupno 377 prozora bez kotacija i 13 sa zastarjelim kotacijama. Devetnaesto opažanje pravila vrijedilo je do 16.12. u 18:01:07. Nema dokaza o nastavku valjanosti kroz ostatak rezervacije. Nisu naknadno dodavana opažanja, popunjavane rupe ili pomicane granice.

Za 16.12. ModelOps je nad zasebnom snimkom izveo `fx-collection-stream-audit` sa serijama od 4.096 događaja, `fx-derive`, drugi audit s 2.048 događaja i `fx-dataset-review`. U oba prolaza isti su sažeci značajki i 912.674 događaja unutar intervala, bez duplikata ili izuzeća. Provjera `scripts/check_n5_session.py` vratila je 3 za validaciju jer prag nije dosegnut. Ponovljena provjera već spremljenih izvještaja treninga vratila je 0 za oba dana. To provjerava dosljednost ovih ulaza, bez zaključka o profitabilnosti.

Za 17.12. do 18.12. u 09:00 pregledani su samo operativni podaci o prekidima i radu spremišta. Završni uzorak nije evaluiran. Nisu potvrđeni minimalni brojevi labela, stvarni završeci labela i razmaci za cijelu podjelu. Nema odabira ili odobrenja modela, nove rezervacije ni nastavka N5 po automatizmu.

## Oporavak prikupljanja 16.12.2026. u 09:31 Zagreb

Novi paper TWS pokrenut je u 09:30:11. Isti kolektor (PID 13672) automatski je obnovio pretplatu. Log bilježi WarmingUp u 09:31:28,241 i Healthy u 09:31:30,475 nakon provjere L1. U SQLiteu 411 povezanih zapisa pokriva jedan prekid od 06:02:19,500 do 09:31:30,476 (3 h 29 min 11 s). U 09:31:49 API je prihvatio 427 parova. Provjera SHA-256 osam novih Parquet datoteka prema manifestu potvrdila je 427 bid i 427 ask redaka. Novi istraživački zapisi vidljivi su u SQLiteu. Nema naloga ni izvršenja.

Oporavak nakon ponovnog pokretanja TWS-a ostavlja uzrok pogrešnih cijena otvorenim. Izgubljeni interval ostaje u evidenciji. Odluka o dnevnoj validaciji v6 ostaje ista.

## N5 v6, prekid na početku validacije 16.12.2026.

**Dnevna validacija ne može dosegnuti 95 %.** Od 09:00 do 09:28:11 Zagreb 56 uzastopnih zapisa u SQLiteu pokriva jedan neprekinuti gubitak tickova. [Dokaz i granica pokrivenosti](evidence/n5-v6-validation-gap-2026-12-16.json) obuhvaćaju 338 cijelih izgubljenih intervala od 5 s. Čak i uz savršen nastavak do 17:00 ostaje najviše 5.421/5.759 (94,13 %), a funkcija `thresholds` u `scripts/check_n5_session.py` zahtijeva 5.472. To je gornja granica. Vrijeme presjeka nije vrijeme oporavka.

Isti TWS proces radi od 15.12. u 23:54:42. Posljednji prihvaćeni tick bio je u 06:02:18. Oko 06:02:20 zabilježeni su 2105, 10182 i 2106, zatim nedostupna L1 cijena i neispravni BidAsk parovi. Poruke 1100 i 1102 oko 06:28 nisu vratile valjane tickove. U 09:28:11 tick je −0,00128/−0,00127 uz L1 1,07278/1,07280. Zaštita odbija parove. Mjesto nastanka pogrešne cijene nije utvrđeno.

Zaseban noćni `fx-snapshot` i `fx-collection-stream-audit` od 00 do 09 Zagreb uz SQLite prekide u `TestResults/n5-v6-night-20261216` potvrđuju 117.877 potpunih parova, bez duplikata, jedan potisnut zbog prekida. Prekid je kontinuiran od 06:02:19,500. Oba dnevna trening prozora zadržavaju prethodne ocjene. N5 ostaje otvoren. Rezervacija v6 i završni skup ostaju netaknuti, bez odabira zamjenskog dana, treninga ili naloga.

## Oporavak nakon večernje prijave, 15.12.2026.

Isti kolektor (c085d41, PID 13672) ponovno se pretplatio na EUR/USD nakon prijave u paper TWS. Nepokriveni interval započeo je u 23:44:56,145 Zagreb, veza se vratila oko 23:55:52, a usporedba s L1 potvrdila je cijene u 23:56:04,163. Ukupno 11 min 8 s. Sva tri dijela prekida ostaju u SQLiteu i u [večernjem izvještaju](evidence/n5-v6-postlogin-2026-12-15.json). U 23:59:24 lokalni API je Healthy i upisi napreduju. Nadzor je u pojedinim ranijim provjerama zabilježio Stale zbog razmaka između osvježenja. Takve cijene nisu odobrene za uporabu.

Provjeren je zaseban prozor 23:15–23:58 Zagreb prije i poslije ponovne prijave. Release ModelOps `fx-snapshot`, `fx-collection-stream-audit` s prekidima iz SQLitea te `fx-dataset-review` nad istim skupom iz `TestResults/n5-v6-postlogin-20261215` daju isti kanonski hash. U 260 datoteka ima 919 parova, bez duplikata ili nedostupnih pravila. Tri para potisnuta su zbog prekida. Kotacije su upotrebljive u 29 minuta, uz 154/515 finalnih barova od 5 s i najviše devet uzastopnih barova. Ovaj prozor pripada noćnom dijelu treninga. Rezultati dnevnih prozora ostaju isti.

Korišteni su `TestResults/n5-validation-prep-20261215/research-v6-100.json` i izvorni plan v6 za 22:15–22:58 UTC. Potvrđena je podudarnost konfiguracije, 19. opažanja i svih šest rezervacija. Dnevna validacija je 16.12. 09–17 Zagreb. Obnova pravila i dalje je predviđena oko 17:00, prije isteka u 18:01:07.

## Drugi trening dan v6 i priprema validacije, 15.12.2026. navečer

**Oba dnevna trening prozora prolaze kriterije prikupljanja.** [Dokaz za 15.12.](evidence/n5-v6-day2-2026-12-15.json) obuhvaća cijelih 09:00–17:00 Zagreb. N5 ostaje otvoren. Ova provjera ne trenira model, ne procjenjuje prinos i ne čita završni skup.

| Kriterij | 14.12. | 15.12. |
| --- | ---: | ---: |
| Najmanje 360 upotrebljivih minuta | 480 | 480 |
| Najmanje 95 % zdravih finalnih barova od 5 s | 5.742/5.759 (99,70 %) | 5.728/5.759 (99,46 %) |
| Parovi bez tada dostupnih pravila | 0/472.006 | 0/371.705 |
| Isti hash značajki na izvornom i izvedenom ulazu | da | da |

ModelOps je izdvojio 10.352 datoteke sa 743.726 redaka. Nakon primjene vremenskih granica ostalo je 743.410 događaja bez duplikata. Sva tri zapisa prekida iz SQLitea ostaju u dokazima. Zastarjela L1 referenca, nepoznata pokrivenost i ponovna provjera feeda čine jedan prekid od 13:58:41,362 do 13:59:00,981 Zagreb (19,619 s). Jedan je par potisnut zbog prekida. Ukupno 333 razmaka preko tri sekunde ne znače 333 prekida veze.

Agregator je odbio 76 zastarjelih događaja (38 parova). Ostali su u izvornom i izvedenom skupu. Nije bilo dijagnostičkih parova za izuzimanje. Od 31 nedostajućeg bara od 5 s, u 14 prozora nije bilo kotacije, a u 17 nije bilo finalnog bara unatoč kotacijama. Od tih 17 prozora 15 je sadržavalo zastarjele kotacije. Najmanje 26 uzastopnih barova imalo je 5.197 prozora od 5 s i 1.610 prozora od 15 s. Rezultat za 15 s je 1.903/1.919 barova. Prosječan spread bio je 0,133 pipa, najveći 0,8.

### Ponovljivost i pravila za 16.12.

Release ModelOps iz checkouta `e320a8b` odgovara provjerenom binarnom izdanju N6. Za drugi dan korištena je prethodna konfiguracija s 18 opažanja. Lokalni izlaz je `TestResults/n5-v6-day2-20261215`. Postupak prvog dana ponovljen je za 15.12. 08:00–16:00 UTC uz izvorni `fx-collection-stream-audit` u blokovima od 4.096 i ponovljeni na izvedenom skupu u blokovima od 2.048. `fx-derive` i `fx-dataset-review` potvrdili su integritet, vremenske granice i pravila. Za završnu provjeru postojećih izvještaja koristiti novi izlaz.

```powershell
python scripts/check_n5_session.py --folder TestResults/n5-v6-day2-20261215 --config TestResults/n5-evening-20261214/research-v6-100.json --plan docs/evidence/n5-reserved-splits-v6-2026-12-09.json --output TestResults/day2-check-new.json
```

Nakon pregleda [IBKR tablice veličina za EUR](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php) proveden je [read-only upit na paper TWS](evidence/n5-rules-2026-12-15-evening.json) za ugovor 12087792, IDEALPRO, pravilo 3188 i korak 0,00005. Opažanje je dostupno od 15.12. u 18:01:08,217 Zagreb i vrijedi najdulje do 16.12. u **18:01:07,283** prema roku od 24 sata od pregleda. Nije primijenjeno na ranije odluke.

**Validacija 16.12. 09–17 Zagreb** ima pokrivenost pravilima. Koristiti [pripremljenu konfiguraciju](evidence/n5-v6-validation-prep-2026-12-15.json) iz `TestResults/n5-validation-prep-20261215/research-v6-100.json`. To je osnovni profil provjere kvalitete. Iznos u nazivu ne mijenja zaseban scenarij izvedivosti od 500 simuliranih USD. Dodano je samo 19. opažanje, ostali parametri i šest rezervacija ostaju isti. Provjera `fx-prepare` i ponavljanje oba pregleda na 30.008 događaja s početka treninga daju iste rezultate kao prije obnove. Nova pravila ne pokrivaju cijelu noć do 17.12. u 09:00. Za kontinuitet obnoviti ih 16.12. oko 17:00, prije dulje obrade dnevnog skupa.

## N5 v6 — provjera izvještaja 15.12.2026.

Rezervacija završava **18.12. u 09:00 Zagreb**. Prvi trening dan prolazi. Drugi dnevni prozor završava 15.12. u 17:00, validacijski je 16.12., a završni odvojeni dan 17.12. N5 ostaje otvoren do provjere svih sesija, povijesti pravila, prekida, zamrznutog kontinuiranog ulaza i stvarnih vremenskih granica labela. Sam prolazak datuma nije prihvat. Izbor strategije i modela mora prethoditi otkrivanju završnih ishoda.

```powershell
python scripts/check_n5_session.py --folder TestResults/n5-v6-day1-20261214 --config TestResults/n5-opening-20261214/research-v6-100.json --plan docs/evidence/n5-reserved-splits-v6-2026-12-09.json --output TestResults/day1-check-new.json
python -m unittest discover -s scripts/tests -p test_n5_session.py
```

Alat uspoređuje postojeće ModelOps izvještaje `audit.json`, `derived-audit.json`, `derivation.json`, `review.json`, `coverage.json` te manifeste i evidenciju izuzeća iz `quotes` i `quotes-derived`. Zahtijeva konfiguraciju korištenu za izradu izvještaja, ne naknadno proširenu povijest. Radi samo na punim zimskim dnevnim prozorima treninga i validacije. Ne čita kotacije, ne ponavlja fizičku provjeru svakog Parqueta i ne otvara završni skup. Izlaz 3 traži pregled pragova ili razlike značajki. Neispravni ulazi i postojeći izlaz prekidaju naredbu. Prolaz nije odobrenje N5. Na prvom danu ponovno potvrđeno 480 minuta, 5.742/5.759 barova, 472.006 parova s pravilima i iste značajke. Oba testa prolaze.

Otvoreno ostaje vezivanje cijelog replaya, vremenske evaluacije i treninga uz istu rezervaciju. Minimumi od 100/30/50 primjera ne smiju se nadomjestiti brojem svijeća. Odbijanje zbog veličine naloga nije dovršena profitna labela. Odvojeno evidentirati funkcionalni test i ekonomsku izvedivost.

## Priprema drugog trening dana v6, 14.12.2026. navečer

Nakon provjere [IBKR tablice standardnih veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php) za EUR (20.000–6.000.000), [read-only proba paper TWS-a](evidence/n5-rules-2026-12-14-evening.json) potvrdila je ugovor 12087792, IDEALPRO, pravilo 3188 i korak 0,00005. Opažanje je dostupno od 14.12. u 23:19:04,563 Zagreb. Vrijedi najdulje do 15.12. u 23:19:04,012, što pokriva drugi trening dan od 09 do 17. Za neprekinutu povijest sljedeće opažanje treba zabilježiti prije tog isteka. Ovo ne potvrđuje marginu, provizije ni izvršenje.

ShadowProbe `--forex-rules-config` pokrenut je samo za ugovor i pravila na paper portu 7497. ModelOps `fx-prepare` s novim dokazom i postojećim simuliranim scenarijem od 100 USD provjerio je novi unos. Lokalna konfiguracija `TestResults/n5-evening-20261214/research-v6-100.json` zadržava svih 17 prethodnih opažanja i dodaje osamnaesto. Svi drugi parametri jednaki su izvornoj konfiguraciji prvog dana. `fx-collection-stream-audit` i `fx-dataset-review` s planom v6 na zamrznutom uzorku 09:00–09:09 (14.12.) daju sadržajno identične rezultate kao prije obnove. Nema retroaktivnog proširenja valjanosti. Svih šest hashova rezervacija je očuvano. [Večernje provjere i prekidi](evidence/n5-v6-evening-2026-12-14.json).

**Feed je nakon pauze povremen.** Prvi potvrđeni tick nakon 23:15 stigao je u 23:18:06. Nakon 60 s bez ticka pretplata je stala u 23:21:50, automatski se obnovila u 23:22:05 i ponovno potvrdila cijene u 23:22:35. U šest minutnih izvještaja od 23:15 do 23:21 zabilježeno je sedam završenih barova od 5 s. Na sedam prethodnih usporedivih radnih dana s dostupnim logovima bilo ih je 9–46. U 62 od 86 očitanja status je Stale i obje strane L1 su mlađe od 5 s. U tim slučajevima prema ForexFeedConsistencyGuard nedostaje dovoljno svjež tick. Uzrok rijetkih tickova nije utvrđen. Provjera SHA-256 za 19 delta i 32 Parquet datoteke nakon pauze do 23:24:11 potvrđuje 17 bid i 17 ask zapisa te 10 bar redaka. Ne popunjavati praznine minutnim barovima.

Prije 09:00 provjeriti prijavu u TWS, nove tickove, L1, napredak Parqueta i SQLitea te stvarne noćne prekide. Konačnu ocjenu drugog dana napraviti nakon 17:00 uz iste kriterije i cijeli dnevni prozor. Večernji prekidi ulaze u kronologiju treninga, izvan dnevnog prozora prihvata.

## Prihvaćen prvi trening dan v6, 14.12.2026.

**Prikupljanje prolazi** za cijeli rezervirani prozor 09:00–17:00 Europe/Zagreb (08:00–16:00 UTC). [Mjerenja, hashovi i prekidi](evidence/n5-v6-day1-2026-12-14.json) odnose se na EUR/USD iz paper TWS-a u načinu prikupljanja. Izvršavanje naloga, rezultat strategije i odobrenje modela nisu provjeravani. N5 i FX-12 ostaju otvoreni.

| Unaprijed zadani kriterij | Izmjereno |
| --- | ---: |
| Najmanje 360 minuta s upotrebljivim kotacijama | 480 |
| Najmanje 95 % zdravih finalnih 5 s barova | 5.742 / 5.759 (99,70 %) |
| Parovi bez tada dostupnih pravila | 0 / 472.006 |
| Sljedivost izvora, prekida i izuzeća | potvrđena |

ModelOps je u 10.408 datoteka provjerio 944.200 redaka. Nakon primjene vremenskih granica ostalo je 944.012 događaja bez duplikata. U 09:18 tri uzastopne faze prekida od 28,976 s ostaju u pokrivenosti. Jedan par potisnut je zbog prekida. Od 263 razmaka dulja od tri sekunde najdulji je 28,976 s. Razmaci sami po sebi ne utvrđuju uzrok. Prijavljena su dva callback razdoblja i jedna promjena sesije. Prosječan spread po kotaciji bio je 0,140 pipa, najveći 0,4 pipa.

Zabilježena su 22 zastarjela para. Svih 44 događaja ostaju u podacima, a agregator ih je odbio pri izračunu. Od 17 nedostajućih barova od 5 s, za 12 nema kotacija, za pet su kotacije opažene bez finalnog bara, od kojih četiri prozora sadrže zastarjele kotacije. Zabilježeno je 5.417 prozora s najmanje 26 uzastopnih barova od 5 s. Za 15 s postoji 1.913 / 1.919 finalnih barova i 1.763 prozora s najmanje 26 barova. Brojači iz minutnih izvještaja imaju drukčije granice. Odluka koristi samo prozore koji su do 17:00 mogli biti finalizirani.

### Postupak i kontinuitet

Korišten je Release ModelOps s commita `054d067`, prije nove dijagnostike N3. Lokalni izlaz je `TestResults/n5-v6-day1-20261214`, konfiguracija `TestResults/n5-opening-20261214/research-v6-100.json`, a [rezervacija v6](evidence/n5-reserved-splits-v6-2026-12-09.json) ostala je ista. Za ponavljanje koristiti [ModelOps naredbe](CODEX_REVIEWS.md) s novim odredištima i istim UTC granicama:

1. `fx-snapshot` nad izvornikom za `FX-CASH-EUR-USD-IDEALPRO` u `quotes`. Iz SQLite tablice TickCoverageGapRecords pročitane su sve faze koje presijecaju prozor uz očuvanu preciznost UTC vremena.
2. `fx-collection-stream-audit` nad `quotes` s `--coverage coverage.json`, zatim `fx-derive` u `quotes-derived` s istom evidencijom. Nema dijagnostičkih redaka označenih za izdvajanje. Evidencija izuzeća je prazna, a hashovi izvora, izvedenih podataka, prekida i izuzeća provjereni su.
3. `fx-dataset-review` i ponovljeni `fx-collection-stream-audit` nad `quotes-derived` s ugrađenom evidencijom prekida. Kanonski hashovi, feature hash, finalni barovi i prozori s najmanje 26 barova podudaraju se. Isti se brojevi ne mogu koristiti kao dokaz profitabilnosti ili potpunog live/replay pariteta.

Pravila opažena u 01:11:15 vrijede do 15.12. u 01:11:08 Zagreb. Za kontinuitet treba novo opažanje prije isteka. Drugi trening dan je 15.12. od 09:00 do 17:00. Validacija i holdout ostaju netaknuti. [N3 i dalje ne prolazi](N3_COLLECTION_LATENCY.md).

U 11:00:58, odmah nakon dvosatnog presjeka, izvještaj bilježi dva odbijena zastarjela događaja te po jedan potisnut bar od 5 i 15 s. Najstariji događaj imao je prijavljenu dob 2,266 s već pri primitku, prije čekanja u redu od 6,1 ms. Vremenska oznaka izvora ima sekundnu rezoluciju. Tada su se na istom računalu izvodile lokalne provjere. Uzrok kašnjenja prije primitka nije utvrđen. Izuzimanja uključiti u dnevni audit.

**14.12.2026. oko 11:00 Zagreb.** Za prvi dan v6 120 minutnih izvještaja od 09:00:58 do 10:59:58 prijavljuje 1.432 dovršena bara od 5 s i 478 od 15 s. Promjene brojača počinju prethodnim izvještajem u 08:59:58. U 09:18 prijavljeno je šest barova od 5 s, a u 10:22 i 10:34 po jedanaest. Posljednji izvještaj sadrži niz od 302 uzastopna bara od 5 s. Nakon prekida u 09:18 nema novog evidentiranog prekida do 11:02. [Operativna procjena](evidence/n3-second-checkpoint-2026-12-14.json) od oko 99,4 % služi praćenju. Prihvat nakon 17:00 zahtijeva zaseban ModelOps audit točnog prozora, s prekidima i pravilima v6. Rezervacije su nepromijenjene.

**14.12.2026. u 09:20 Zagreb.** Za prihvat prvog dana v6 uključiti sva tri susjedna intervala iz TickCoverageGapRecords od 09:18:22,857 do 09:18:51,833. Zabilježeni su blokada obrade zbog stanja kvalitete, obnova pretplate i ponovna provjera izvora. Podaci se ponovno spremaju. Prekid se preklapa s lokalnim benchmarkom i ostaje u dnevnom nazivniku. Raniji devetominutni uzorak završava prije prekida. [Dijagnostika](N3_COLLECTION_LATENCY.md).

**14.12.2026. početak prvog trening dana v6.** Izolirani ModelOps uzorak od 09:00 do 09:09 Zagreb s konfiguracijom iz 01:11 daje 30.008 događaja i 15.004 zdrava para. Nema duplikata, zastarjelih parova, nedostupnih pravila ni evidentiranih prekida u tom intervalu. Jedan razmak između kotacija traje 3,277 s i ostaje u pregledu. Finalizirano je 107/107 očekivanih barova od 5 s i 35/35 od 15 s. Za 82 petosekundna prozora postoji najmanje 26 uzastopnih barova. Audit i pregled imaju isti kanonski hash. [Jutarnji uzorak](evidence/n3-morning-2026-12-14.json) pokriva devet minuta. Za odluku poslije 17:00 ponoviti provjeru cijelog prozora uz sve stvarne prekide i izvorna pravila v6. Ishodi strategije nisu analizirani.

**14.12.2026. prije prvog trening dana v6.** Nakon pregleda [službene IBKR tablice veličina za EUR](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php) read-only paper TWS potvrdio je ugovor 12087792 i pravilo 3188 s korakom 0,00005. [Opažanje](evidence/n5-rules-2026-12-14.json) je dostupno od 01:11:15 Zagreb i vrijedi do 15.12. u 01:11:08. Nova izolirana konfiguracija `TestResults/n5-opening-20261214/research-v6-100.json` dodaje 17. opažanje uz očuvanu povijest i sve parametre. Svih šest rezervacija ima izvorne hashove. Prije isteka ponovno provjeriti pravila za drugi dan.

Za interval 13.12. 23:15 – 14.12. 01:12 Zagreb izvršeni su ModelOps `fx-snapshot`, `fx-collection-stream-audit` s prekidima iz SQLitea i `fx-dataset-review` s planom v6. Prvi upotrebljivi par primljen je u 01:10:37. Od 798 potpunih parova nijedan nije duplikat ili zastario u tom uzorku, a 440 ih prethodi novom opažanju pravila. Praznina i ta ograničenja ostaju u [izvještaju](evidence/n3-opening-2026-12-14.json). Prvi rezervirani prozor 09:00–17:00 još se nije otvorio. Prihvat traži najmanje 360 opaženih minuta i 95 % zdravih finalnih petosekundnih prozora.

**Aktualno 11.12. ujutro:** automatski recovery nakon Windows Update restarta u 02:33 pokrenuo je PID 10372; TWS/feed vraćen u 10:01. Praznina prikupljanja ostaje sačuvana, N3 hladni zapis ne prolazi. Pravila ponovno opažena u 10:04 i vrijede do 12.12. u 10:03; praznina nakon starog isteka u 09:16 nije retroaktivno popravljena. Svih šest rezervacija nepromijenjeno, v6 ostaje 14.–17.12. Nema naloga/modela; N3/N5/FX-12 otvoreni.

**Obnova pravila 11.12.:** ponovno pregledana [službena tablica EUR veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php), zatim postojeći read-only paper contract/market-rule probe. [Novo opažanje](evidence/n5-rules-2026-12-11.json) dostupno je od **10:04:15 Zagreb**, vrijedi do **12.12. 10:03:45**. Izolirani `TestResults/n3-morning-20261211/research-v6-100.json` dodaje 16. povijesno opažanje; usporedba potvrđuje da prethodnih 15 i svi ostali parametri ostaju jednaki. Stari config/rezervacije nisu prepisani; praznina pravila **09:16:42–10:04:15** ostaje. Prvi lokalni probe ulaz s oznakom `+00:00` odbijen je prije spajanja; nakon promjene oznake u UTC `Z`, bez pomicanja vremena pregleda, proba je prošla. Nema novog replaya/treninga niti pregleda holdout ishoda. [N3 i reboot dokaz](evidence/n3-morning-reboot-2026-12-11.json).

2.12.2026. **N5 je u tijeku.** Najnoviji nastavak i otvoreni problemi opisani su na kraju dokumenta. Implementirana je dodatna offline provjera i priprema istraživačkog skupa. Buduće reprezentativne sesije i završni uzorak još ne postoje; prolaz tehničkih testova nije završetak N5. Kolektor ostaje AnalysisOnly/read-only, bez naloga i model approvala. SPY i postojeći FX put ostaju sačuvani.

## Razvojni podaci i dokazi

Inventura aktivnog manifesta našla je kotacije na datumima 25./26.10. i 19./20./23.11., s velikim prazninama. Broj datuma nije broj potpunih sesija. Listopadski podaci ostaju povijesni dijagnostički izvor zbog tadašnjih problema sata, prekida i drukčije provjerene konfiguracije; nisu dio novog razvojnog snapshot-a. Nisu obrisani niti popravljani pomicanjem timestampova.

Postojeći `fx-snapshot` zamrznuo je raspon **19.11. 22:58:10 UTC → 23.11. 13:40:00 UTC** u novoj lokalnoj mapi `TestResults/n5-20261123/quotes-november`. Kopija sadrži 13.280 datoteka i 2.053.027 manifest redaka. Datoteke se kopiraju cijele; reader dodatno filtrira rubove raspona. Paritet hashova svake datoteke i novi manifest potvrđuju integritet kopije, ne potpunost parova ili izvršivost tradeova. Izvorni collector nije zaustavljen.

Zasebno je zamrznuto **82 zapisa** iz `TickCoverageGapRecords`. To nisu nužno 82 različita brokerska incidenta: zapisi uključuju nepoznatu pokrivenost i različite faze istog prekida. Čuvaju se izvorni intervali/razlozi; ne zamjenjuju se minutnim backfillom. Praznine između quote callbackova također mogu uključivati zatvorenu sesiju, rijedak promet ili planirani restart. Ne proglašavaju se automatski gubitkom podataka.

Lokalna konfiguracija `research-100.json` zadržava 100 USD kao istraživački kapital, postojeće rizike, troškove i originalne minimume uzoraka 100/30/50. Ne znači da je standardni EUR/USD nalog izvediv sa 100 USD. Nije pokrenut novi replay rezultata, trening ili model odobrenje u N5. Ranije već analizirani podaci služe razvoju i ne predstavljaju neviđeni završni test.

## Pravila brokera

Ponovno je pregledana [službena IBKR tablica veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php), te read-only TWS probe snima novi ugovor i cjenovna pravila u [dokazu od 23.11.](evidence/n5-rules-2026-11-23.json). Dokaz od 19.11. ostaje nepromijenjen. Nova konfiguracija nosi oba opažanja s izvornim vremenima.

Konfigurirana valjanost pravila je 24 sata od `VerifiedAtUtc`; pravilo je dostupno tek od stvarnog `ObservedUtc`. Novo opažanje **ne popunjava prošlost**, niti ga smijemo produžiti promjenom datuma. Za buduće dane prije isteka treba ponovno pregledati veličine i snimiti contract/market rule kroz postojeći `--forex-rules-config` postupak. Nije uvedena automatska obnova ili tvrdnja da isti price rule dokazuje marginu, provizije, odd-lot ili stvarno izvršenje.

## Rezervacija budućeg uzorka

[Strojno čitljiva rezervacija](evidence/n5-reserved-splits-2026-11-23.json) zapisana je prije početka svih prozora. Granice su UTC u datoteci; tablica je **Europe/Zagreb**:

| Namjena | Početak | Završetak, isključivo |
| --- | --- | --- |
| Trening | 24.11.2026. 09:00 | 26.11.2026. 09:00 |
| Validacija | 26.11.2026. 09:00 | 27.11.2026. 09:00 |
| Završni holdout | 27.11.2026. 09:00 | 28.11.2026. 09:00 |

To je prvi kandidat prema postojećoj minimalnoj postavci 2/1/1 kalendarskih dana, **ne obećanje prihvata nakon četiri dana**. Uključuje noćne/zatvorene intervale; treba zasebno mjeriti stvarnu pokrivenost, različite uvjete i broj nezavisnih uzoraka. Ako sesije, pravila ili uzorci nisu dovoljni, N5 ostaje otvoren. Novi plan mora se verzionirati prije uvida u njegov završni rezultat; ne birati povoljne dane prema PnL-u. Sada nije analiziran holdout niti su na njegovoj osnovi mijenjani modeli ili pragovi.

Za prvi prihvat unaprijed tražimo četiri različita otvorena dana: dvije trening dnevne sesije, jednu validacijsku i jednu završnu. U svakom fiksnom dnevnom prozoru **09:00–17:00 Zagreb** treba barem šest sati promatranja i najmanje 95% očekivanih zdravih finalnih 5s prozora tijekom otvorene FX sesije. Nepotpuni/konfliktni parovi moraju biti eksplicitno izuzeti s izvornim dokazom, a pravila moraju biti dostupna i valjana za svaki kandidat koji ulazi u izvršnu simulaciju. Zabilježene prekide zadržati u coverage dokazu; ne birati samo povoljne kontinuirane odsječke. Ovi operativni kriteriji nisu statističko jamstvo i trenutno se provjeravaju zasebnim izvještajem prihvata, ne samim `fx-dataset-review` izlazom. Ne smanjivati ih nakon pregleda ishoda; nedostatak podataka znači novi budući krug. Originalni minimumi 100/30/50 labela ostaju donja granica za kasniju evaluaciju.

Na obje strane granice dodan je buffer od 120 sekundi, veći od trenutačnog simulatorova maksimalnog prozora od 69 sekundi (entry timeout + holding + quote gap + dvije latencije). `ContainsLabel` dodatno provjerava **stvarni završetak labele**, redoslijed vremena i pripadnost samo jednoj particiji. Nepoznat izlaz ili prozor koji prelazi granicu nije prihvatljiv. Promjena horizonta zahtijeva ponovno provjeren buffer. Warmup smije koristiti samo ranije dostupne feature podatke, bez budućih ishoda.

Rezervacija nije globalna zabrana pristupa na računalu: novi review CLI odbija raspon i snapshot koji zadiru u holdout, ali ostale postojeće generičke replay/evaluate naredbe ne učitavaju ovaj plan automatski. Prije N6/N7 treba vezati odabrani plan i stvarne label intervale uz točan replay/evaluation, provjeriti postojeći purging te spriječiti upotrebu holdouta pri izboru varijanti. Helper nije zamjena za tu operativnu provjeru.

## Ponovljiva provjera

```powershell
dotnet TradingBot.ModelOps/bin/Release/net10.0/TradingBot.ModelOps.dll fx-dataset-review --dataset ABSOLUTE_FROZEN_DIR --config ABSOLUTE_RESEARCH_JSON --plan ABSOLUTE_PLAN_JSON --from 2026-11-19T22:58:10Z --to 2026-11-23T13:40:00Z --output NEW_ABSOLUTE_REPORT_JSON
```

Naredba ne zahtijeva operativnu bazu, ne pokreće host/broker i ne šalje naloge. Koristi postojeći streaming reader i privremeni diskovni replay indeks: provjerava manifest prije/poslije, parove, duplikate, UTC/redoslijed, crossed/future/nepotpune ulaze. Zadržana su postojeća stroga pravila; neispravan ulaz prekida pregled, bez završenog pozitivnog izvještaja. Ne prepisuje postojeći izlaz. Raspon je ograničen na 31 dan, memorija cijena na blokove i minutne sažetke; diskovni indeks zahtijeva slobodan prostor. Samo provjereni podskup može dati izvještaj, ali i tada je `N5Complete=false`.

Izvještaj povezuje hash konfiguracije, plana, manifesta i kanonskog sadržaja. Po danu navodi potpune quote parove, stale kotacije, nedostupna/istekla pravila, broj/vrh razmaka, quote-weighted spread distribuciju i prosječni opaženi minutni raspon midpointa. To nisu potvrda kontinuiranosti, zagrijani feature barovi, nepristrana procjena volatilnosti ili brokerski execution dokaz. Te razlike ostaju eksplicitne.

## Što još treba za prihvat N5

### Kontinuirani audit agregata za cijelu sesiju

Od 24.11. dostupan je dodatni offline alat bez ograničenja starog audita na 200.000 događaja:

```powershell
dotnet TradingBot.ModelOps/bin/Release/net10.0/TradingBot.ModelOps.dll fx-collection-stream-audit --dataset ABSOLUTE_FROZEN_DIR --config ABSOLUTE_RESEARCH_JSON --plan ABSOLUTE_PLAN_JSON --from 2026-11-24T08:00:00Z --to 2026-11-24T16:00:00Z --coverage ABSOLUTE_COVERAGE_JSON --output NEW_ABSOLUTE_REPORT_JSON
```

Ulaz se čita u blokovima kroz privremeni diskovni indeks, uz isti agregator i izračun indikatora kao u botu. Stanje se ne resetira na granici datoteke, bloka ili ponoći. Namjerno se resetira kod promjene callback sesije, evidentiranog prekida ili poznatog odbijenog dijagnostičkog para. Coverage intervali potiskuju kotacije zaključno sa svojim krajem. Završni prekid bez sljedećeg ticka također se obrađuje. Izvještaj uključuje hash konfiguracije, rezervacije, manifesta, kanonskih događaja, izuzetih zapisa i featurea; provjera integriteta ponavlja se nakon obrade.

Sirovi `CanPersist=false` zapisi ostaju u izvorniku. Samo izričito prepoznata odbijanja s razlogom ulaze u brojčanu i hash evidenciju dijagnostike; prikazuje se najviše 1.000 primjera, uz oznaku skraćenja. Nepotpun zdrav par, konfliktni duplikat, nepoznata ocjena ili neispravna zdrava strana uz odbijenog para prekidaju audit. Ovo **ne stvara očišćen izvršni dataset** i ne slabi strogi trade replay: `CanUseAsExecutionDataset=false`, `CanSendOrders=false`, `N5Complete=false`.

Raspon je najviše sedam dana; memorija sadrži blok događaja i ograničene sažetke prozora, a ne cijeli niz kotacija. Broj uzastopnih feature barova ograničen je konfiguriranim retentionom (trenutačno 512), pa maksimum 512 nije mjerenje neograničenog trajanja niza. `UsableQuoteMinutes` broji minute s barem jednom potpunom, pravodobnom kotacijom izvan coverage prekida, ne dokazuje cijelu minutu neprekinute likvidnosti. Dnevni prihvat zasebno koristi pokrivenost finalnim barovima. CLI odbija raspon ili snapshot koji zadire u rezervirani holdout; nema novog treninga niti čitanja završnih ishoda.

### Preostali koraci

1. Prikupiti buduće prozore uz uključen kolektor/TWS i zabilježiti prekide i promjene verzije.
2. Pravodobno osvježavati stvarna pravila; razdoblja bez pravila ostaju neizvršiva u simulaciji.
3. Zamrznuti svaki skup s nepromjenjivim manifestom i provjeriti kvalitetu/pokrivenost, bez tihog brisanja problematičnih razdoblja.
4. Vezati konfiguraciju, proofove i rezervaciju uz kasnije labele/replay; potvrditi vremenske granice i purge stvarnih preklapanja.
5. Prije završnog uvida zaključati varijante/model. Dovoljan broj dana/tradeova, neto prednost i statistička pouzdanost ne proizlaze iz broja tickova.

N5 ne zatvara FX-12, model shadow, puni 25/30/31 ili stvarni paper ciklus. Nema naloga.

## Rezultati ove provjere

**816/816 Release testova prolazi**, uključujući N5 streaming/CLI, odbijanje holdouta i neispravnih planova, nepotpune parove, preklapanje/unknown labele i zabranu prepisivanja izvještaja. IBKR publish te missing/changed-DLL guardovi prolaze. [Hashovi, rasponi i izvještaji](evidence/n5-preparation-2026-11-23.json).

| Razvojni raspon, UTC | Nalaz |
| --- | --- |
| Cijeli 19.11. 22:58:10 → 23.11. 13:40 | Hashovi kopije prolaze, ali jedinstveni replay ulaz odbijen zbog nepotpunih parova; nije prihvaćen dataset |
| 23.11. 08:00 → 11:45 | 33 nepotpuna para, prvi primitak 08:17:59.6836452, posljednji 08:30:17.6264365; jutarnji dijagnostički raspon konzervativno izuzet iz prvog razvojnog pregleda, izvornik sačuvan |
| 23.11. 11:45:15 → 13:40 | 268.406 događaja / 134.203 potpuna para; bez duplikata/stale parova; 17 razmaka >3 s, max 5,674 s; prosječni quote-weighted spread 0,1493 pipa; 115 opaženih minuta; svi parovi bez tada važećih pravila |
| 20.11. 09:00 → 21:55 | 1.434.750 događaja / 717.375 potpunih parova; bez duplikata; 133 stale para, 449 razmaka >3 s, max 32,103 s; prosječni spread 0,1369 pipa; 775 opaženih minuta; postojeće opažanje pravila vremenski pokriva parove |

U jutarnjem problematičnom razdoblju log ima 33 `Future` upozorenja. Podudarnost broja i vremena podupire vezu s tadašnjim clock/quality problemom, ali nije dokaz točnog per-event mehanizma nedostajuće strane. Nisu dopisivane kotacije, slabljen validator niti popravljani timestampovi. To ostaje posebna povijesna integrity bilješka za prihvat N5.

Današnji dokaz pravila opažen je tek u **15:04:56 Zagreb** i vrijedi najdulje do **24.11. oko 15:04 Zagreb**, ovisno o konfiguriranoj provjeri. Zato ne može učiniti prihvatljivim raniji 23.11. razvojni raspon. Stale i praznine 20.11. nisu uklonjeni da bi rezultat bio ljepši; kasniji replay mora primijeniti postojeći coverage/risk režim. Nije izračunat novi PnL.

Operativna baza ima nula naloga, tradeova, executiona i numeričkih modela. Kolektor nije restartan zbog offline N5 izmjena; ostaje na provjerenom N4 runtimeu. Istraživačka opterećenja diska ne smatraju se novom N3 prihvatnom sesijom.

## Jutarnja provjera — 24.11.2026.

**N5 ostaje otvoren.** [Strukturirani dokaz](evidence/n5-overnight-2026-11-24.json) povezuje nove snapshotove, provjeru quote parova/barova, logove i read-only coverage zapis. Rezervacija treninga/validacije/holdouta od 23.11. ostaje nepromijenjena; nije pregledan budući holdout niti računat novi strateški PnL. Produkcijski kod, runtime i odobrenja nisu mijenjani.

### Veza i sat

Kolektor PID 14584 ostao je aktivan. U 09:37 Zagreb prima svježe kotacije, ima nula uzastopnih neuspjeha i nula failed quality streamova. Sve četiri provjerene zabrane naloga ostaju uključene; operativna baza nema tradeova, naloga, executiona ni numeričkih modela.

Noć ima šest reconnect događaja i 12 zapisa coverage faza. Važniji prekidi, **Zagreb**:

- 23.11. oko 18:51: IBKR 1100/1102, veza prema IBKR-u izgubljena pa obnovljena.
- 23.11. oko 23:42: timeout pa prestara kotacija i obnova pretplate.
- **23.11. 23:45:01 → 24.11. 01:03:50:** socket 10054, zatim 10061 na lokalnom 7497; TWS API nije slušao. Korisnik potvrđuje da se TWS ugasio te ga je kasnije ručno pokrenuo. Bot je sam obnovio vezu, bez restarta kolektora.
- 24.11. 06:27–06:33: potvrđeni IBKR prekid/oporavak 1100/1102.
- 24.11. oko 08:12: odbijena prestara kotacija i obnova pretplate.

Gašenje u 23:45 odgovara [IBKR-ovu dokumentiranom zadanom auto logoff vremenu](https://www.interactivebrokers.com/support/faq/content/29091366). Za provjeru na računalu: **Global Configuration → Lock and Exit → Auto restart** umjesto Auto logoff. Lokalna postavka nije očitana ni promijenjena ovim checkpointom, pa je auto logoff vjerojatno objašnjenje vremena, a ne potvrđena konfiguracijska činjenica. Ponovno pokretanje nije neprekidan feed i još zahtijeva bilježenje/reconciliation prekida; nije obećano trajno automatsko prijavljivanje.

Windows Time prijavljuje sinkronizirano stanje (`Leap Indicator=0`), posljednji uspjeh 08:50:10 Zagreb. Tri read-only uzorka oko 09:25 daju +55,46 do +56,12 ms prema time.windows.com. Nisu mijenjani sat, tolerancija ili napajanje. Ovo je trenutna provjera, ne dokaz buduće trajne sinkronizacije.

### Noćni sirovi uzorak

Snapshot 23.11. **14:05 UTC → 24.11. 08:00 UTC** sadrži **19.922 datoteke / 1.360.144 manifest retka**, s provjerenim hashovima. Strogi N5 pregled odbija ga zbog **dva nepotpuna para**. Pregled izvornih redaka precizira zašto:

| Event vrijeme UTC | Primitak UTC | Sačuvana strana | Izvorna ocjena |
| --- | --- | --- | --- |
| 23.11. 22:42:40 | 22:42:54.4925111 | bid | Stale, CanPersist=false |
| 24.11. 07:12:23 | 07:12:39.2444708 | bid | Stale, CanPersist=false |

`MarketDataPipeline.ProcessCanonicalEventAsync` šalje u dataset i odbijeni događaj s ocjenom radi dijagnostike. Nakon `CanPersist=false`, `TickMarketDataHostedService` prekida tu pretplatu i obnavlja je; odgovarajući ask nije obrađen. Ovo nisu dokazano izgubljene zdrave kotacije ili oštećene datoteke. Naziv `CanPersist=false` ne znači da dijagnostički redak fizički ne postoji u Parquetu. Sirovi dataset zato nije isto što i čisti izvršni input.

Nije dopisan ask, promijenjena ocjena ili tiho filtriran izvor. Prije replaya takvog raspona treba **eksplicitna derivacija kvalitetnog podskupa s popisom izuzetih događaja i očuvanim coverage intervalima**; nepotpun zdrav par mora i dalje biti greška. Praznine ostaju nepoznata izvršna pokrivenost, ne pozicije zatvorene izmišljenom cijenom. Ta priprema ostaje otvoren N5 ulaz. Današnja analiza ne tvrdi da je cijela noć prošla replay provjeru.

### Početak prvog trening dana

Zaseban snapshot **24.11. 09:00–09:20 Zagreb**: 428 datoteka / 46.002 manifest retka; nakon točnog filtriranja rubova **45.914 događaja / 22.957 potpunih parova**, bez duplikata ili nepotpunih parova, jedna callback sesija. Svi parovi imaju vremenski dostupno opažanje pravila. Prosječni quote-weighted spread je 0,1466 pipa; maksimum 0,4 pipa. To nije dokaz izvršivog spreada ili profita.

- 5s: **238/239 očekivanih zdravih finalnih barova (99,58%)**, 188 price-feature-ready frameova, najdulji niz 210 barova.
- 15s: **78/79 barova**, 45 price-feature-ready frameova.
- 104 stale događaja / 52 para odbijena su u FX agregaciji; jedan bar potisnut je na svakom intervalu. 44 događaja unutar dopuštenog budućeg odstupanja, najviše 33,37 ms; nema prekoračenja tolerancije.
- Nalet oko 09:17 ima najstariju kotaciju 08:17:29 UTC, primljenu u 08:17:33.0088891 UTC, uz samo **0,1213 ms** internog čekanja. Kašnjenje tog događaja postoji prije/pri broker callbacku; ovaj dokaz ne razlikuje brokerovu mrežu/poslužitelj od lokalnog SDK dispatcha i rezolucije timestampa.

Prvih 20 minuta ne zadovoljava uvjet šest sati promatranja dnevnog prozora niti zamjenjuje cijeli dan. Gubitak jednog bara i prekid warmupa ostaju u rezultatu. Nema novog treninga, evaluacije ishoda ili model approvala.

### Latencija i sljedeći prihvat

Logovi 23.11. 14:05 → 24.11. 08:20 UTC daju 1.001 minutni prozor i 1.408.570 obrađenih događaja (log prozori i snapshot rubovi nisu isti način brojanja). Nula processing/storage iznimaka i nula negativnih queue clock delta; odbijanja kvalitete broje se odvojeno.

| Mjera | Cijeli pregled logova | Prvih 20 trening minuta |
| --- | ---: | ---: |
| Pipeline max | 86,27 ms | 52,54 ms |
| Najgornji p99 pipeline prozora | 25,14 ms | 0,108 ms |
| Queue max | 759,35 ms | 53,41 ms |
| Najgornji p99 queue prozora | 137,81 ms | 53,02 ms |
| Dataset flush max | 3.613,18 ms | 1.895,02 ms |
| Enqueue → durable max | 8.859,21 ms | 7.654,11 ms |

Noć ne prolazi sve N3 pragove: queue i dataset storage imaju repove, a jutarnji durability max malo prelazi 7.500 ms. To nisu mjerenja SQLite commita: riječ je o zasebnim dataset/queue metrikama. Quality checkpoint maksimum od pokretanja doseže 2.006 ms, pending oko 3.003 ms, bez failed streamova. Ne pripisujemo sve repove SSD-u bez dodatnog dokaza i ne prenosimo prethodni ograničeni N3 prihvat na ovu noć ili paper izvršavanje.

### Pravila i nastavak

Ponovno pregledana [IBKR tablica veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php); [novi read-only TWS dokaz](evidence/n5-rules-2026-11-24.json) opažen je **24.11. u 09:25:48 Zagreb**, prije isteka prethodnog. Novi offline config zadržava sva tri opažanja 19./23./24.11., s izvornim vremenima. Novi prozor valjanosti završava najkasnije **25.11. oko 09:25:47 Zagreb**. Nema retroaktivnog pokrivanja praznina.

Ostaviti paper TWS i kolektor aktivne; sljedeći dnevni pregled ima smisla **24.11. nakon 17:00 Zagreb**, kada završava prvi planirani dnevni prozor. Tada ponovno provjeriti kvalitetu/barove, odvojiti dokumentirane odbijene dijagnostičke zapise i osvježiti pravila prije idućeg dana. N5 se ne zatvara nakon jednog dana. Lokalna puna regresija nije ponavljana jer nema izmjene koda; postojeći N5 commit ima 816 prolaznih testova i zeleni CI, a sada su stvarno izvršeni snapshot/review/audit/latency alati i read-only TWS probe.

## Cijela prva dnevna sesija — 24.11.2026.

**Dnevni kriterij pokrivenosti prolazi; N5 ostaje otvoren.** [Strukturirani dokaz](evidence/n5-day-session-2026-11-24.json) obuhvaća fiksni trening prozor **09:00–17:00 Zagreb**, bez odabira povoljnih odsječaka. Nema novih strateških ishoda, treninga, approvala ili naloga. Završni holdout nije otvoren.

Snapshot sadrži **10.289 datoteka / 1.025.341 manifest redak**. Hashovi su provjereni prije/poslije audita. Naknadna usporedba u 17:02 s aktivnim manifestom potvrđuje identičnih 10.289 datoteka za isti raspon: nema naknadno zapisane datoteke koja bi nedostajala kopiji. Točno filtrirani ulaz ima **1.025.267 događaja: 512.633 potpuna para označena Healthy i jedan izričito odbijeni dijagnostički bid**. Healthy oznaka prikupljanja nije automatski prihvat strožeg 2s agregacijskog praga.

| Interval | Zdravi finalni barovi / očekivani | Pokrivenost | Price-feature-ready frameovi |
| --- | ---: | ---: | ---: |
| 5s | 5.745 / 5.759 | 99,76% | 5.520 |
| 15s | 1.914 / 1.919 | 99,74% | 1.789 |

Kotacije upotrebljive prema vremenskom i coverage filtru opažene su u **480 različitih minuta**, prvi primitak 08:00:00.0379587 UTC, posljednji 15:59:59.5100513 UTC. Kriterij najmanje 360 opaženih minuta i 95% zdravih finalnih 5s prozora prolazi. To nije dokaz da u svakoj sekundi postoji izvršiva likvidnost. Zadnji prozor koji još nije dostupan do as-of granice ne ulazi u nazivnik; ne dodaje se umjetni završni bar. Od 14 nedostajućih 5s prozora, devet nema opažene kotacije, a pet nema prihvatljiv finalni bar. Najdulji potpuno prazni niz ima pet 5s prozora.

### Prekid, kvaliteta i sirovi ulaz

Zabilježene su dvije faze jednog incidenta **11:17:35–11:18:08 Zagreb**. Odbijeni bid nosi izvorno vrijeme **10:17:37 UTC**, primitak **10:17:53.1513568 UTC**, `Stale/CanPersist=false`; ask nije izmišljen. Jedan potpuni par na granici coverage prekida također je potisnut iz agregacije. Prekidi, originalni raw zapisi i hash izuzetog sadržaja ostaju sačuvani. Novi audit ne proizvodi izvršni dataset; potpuni derivacijski ledger i vezanje coveragea uz kasniji replay ostaju otvoreni.

FX agregator je odbio još **394 događaja / 197 parova** starijih od svojeg 2s praga. Nema događaja iznad dopuštenog budućeg odstupanja; 2.586 događaja tolerirano je unutar konfigurirane granice, najveće opaženo vodstvo 94,59 ms. Tri odvojena NTP uzorka u 16:48 daju +46,36 do +46,64 ms. Sat/tolerancija nisu mijenjani. Ovo ne dokazuje trajnu sinkronizaciju ni uzrok svakog kašnjenja.

Kontrolna noćna obrada istim novim alatom evidentira **1.359.228 događaja, 679.613 potpunih parova i dva poznata odbijena dijagnostička bida**, uz pet coverage-potisnutih parova. Ima 11.392/12.719 zdravih 5s barova i 8.934 zagrijana framea. Veliki noćni prekid ostaje u nazivniku; noć nije proglašena neprekinutom kvalitetnom sesijom. Sedam callback identiteta uključuje identitet koji je dao samo odbijeni zapis, zato nije isto što i šest identiteta s potpunim zdravim parovima iz ranijeg pregleda.

### Performanse: novi dokaz o manifestu

Cijeli dnevni log ima 477 mjernih prozora / 1.025.197 obrađenih događaja, nula processing/storage iznimaka i nula negativnih queue clock delta. Log prozori i točno filtrirani snapshot imaju različite rubove brojanja. Nema ERROR/FATAL poruka; quality odbijanja i WARN reconnect nisu time izbrisani.

- Pipeline maksimum **111,02 ms**, najviši p99 gornji rub pojedinog prozora **0,232 ms**.
- Queue maksimum i najviši p99 gornji rub **434,80 ms**: potonji prelazi N3 prag 100 ms.
- Dataset flush maksimum **12.110,25 ms**, enqueue → durable maksimum **23.502,03 ms**: oba prelaze postojeće pragove. To nisu mjere SQLite commita.
- Najsporiji flush u **15:23:08 Zagreb**: manifest read **2.496,94 ms**, manifest write **8.587,56 ms**, Parquet serialize **145,68 ms**, write-gate čekanje **0,0023 ms**. To locira sporu fazu, ne dokazuje samostalno SSD, antivirus ili scheduler kao uzrok.

Odvojeni raspon 09:00–16:35, prije ovog offline rada, ima iste vršne zastoje. Zato ih nije opravdano pripisati ovom auditu/testovima. Manifest u 16:57 ima **27.051.579 bajtova**. Kod pri promjeni ponovno čita cijeli manifest i zapisuje ga uz `WriteThrough`, izračun hasha i zamjenu datoteke. Sljedeći prioritet performansi je mjerena optimizacija rasta/zapisa manifesta uz očuvanje integriteta i oporavka; nema opravdanja za slabljenje trajnosti ili zamjenu praga većom brojkom. Runtime nije mijenjan tijekom sesije. Prethodni ograničeni N3 prihvat ne prenosi se na ovaj dan ili paper naloge.

### Pravila, provjere i nastavak

[Read-only dokaz u 16:46](evidence/n5-rules-afternoon-2026-11-24.json) zadržan je u konfiguraciji korištenoj za audit. Nakon završetka dnevnog prozora dodatno je snimljen [dokaz u 17:03](evidence/n5-rules-next-day-2026-11-24.json); nova offline konfiguracija zadržava svih pet izvornih opažanja 19./23./24.11. i njihove stvarne vremenske granice. Novo opažanje vrijedi najdulje do **25.11.2026. 17:03:22 Zagreb**, pokrivajući sutrašnji fiksni dnevni prozor. Potvrđuje ugovor/cjenovna pravila i zasebno pregledane standardne veličine, ne račun, marginu, provizije ili fill. Nema retroaktivnog popunjavanja pravila.

**828/828 Release testova prolazi**, bez preskočenih; obvezni IBKR DLL, publish sadržaj i missing/changed-DLL guardovi prolaze. Stvarni jutarnji kontrolni uzorak ima potpuno jednake intervalne statistike u starom i novom auditu (45.914 događaja, 238 zdravih 5s barova, 188 zagrijanih frameova). Testovi pokrivaju više od 200.000 događaja, različite blokove, ponoć, promjenu callback sesije, trailing coverage prekid, zatvorenu sesiju, odbijeni orphan, neispravni zdravi ulaz, konfliktne datoteke, holdout i zabranu prepisivanja izlaza.

Kolektor PID 14584 ostaje na postojećem N4 runtimeu; u 17:01 spojen je i prima svježe kotacije, reconnectCount=7, consecutiveFailures=0, failed quality streams=0. Četiri provjerene zabrane naloga ostaju aktivne; baza ima **0 tradeova, 0 naloga, 0 executiona i 0 numeričkih modela**. Promjene ove točke su offline alat i dokumentirani dokazi, bez deploya/restarta kolektora.

Ostaviti paper TWS i kolektor aktivne. Potvrda lokalne postavke Auto restart još je zatražena, nije pretpostavljena ili promijenjena. Sljedeći pregled **25.11. oko 16:30 Zagreb** omogućuje osvježavanje pravila prije isteka i završni pregled drugog trening dana nakon 17:00. Za N5 još trebaju validacija 26.11., rezervirani završni uzorak 27.11., eksplicitna izvršna derivacija te pravilno vezanje labela/podjela prije N6/N7. Jedan prolaz dnevne pokrivenosti nije prihvat cijelog N5, FX-12 ili paper spremnosti.

## Planirana pauza — 25.11.2026.

Na zahtjev korisnika radi promjene lokacije kolektor je **uredno zaustavljen u 13:29 Zagreb**. Završni dataset red je prazan, završni flush nema grešaka, napravljena je lokalna kontrolna kopija baze. Potpuna SQLite integrity analiza odgođena je radi zatraženog brzog gašenja. Izvorni SQLite, Parquet, manifest i logovi ostaju na svojoj lokaciji. [Dokaz zaustavljanja](evidence/n5-planned-pause-2026-11-25.json). Nema naloga niti promjene izvršnih odobrenja.

Ne pokretati kolektor automatski dok korisnik ne potvrdi spremnost nakon preseljenja. Pri nastavku provjeriti sat, paper TWS, brokerska pravila i coverage prekida. Današnji drugi trening prozor je prekinut; nije proglašen punom prihvaćenom sesijom. Ponovno izmjeriti fiksne kriterije i po potrebi unaprijed rezervirati novi budući plan, bez prepisivanja stare rezervacije ili biranja dana prema rezultatima. N5 ostaje otvoren.

## Nastavak i izvedeni skup — 25.11.2026.

**N5 ostaje otvoren.** Na zahtjev korisnika nastavljen je rad nakon preseljenja računala. [Strukturirani dokaz](evidence/n5-resume-2026-11-25.json) sadrži hashove lokalnih izvještaja, provjere i preostale uvjete. Kolektor je ponovno pokrenut oko **22:20 Zagreb**, PID 18164, na postojećem commitu `0a38bf4`; nove offline izmjene nisu deployane u aktivni proces. U 22:45 TWS je spojen, kotacije su svježe, reconnectCount=0, consecutiveFailures=0. ReadOnly API, isključeno trgovanje, isključeno FX izvršavanje i isključeni automatski paper signali potvrđeni su na procesu; operativna baza ima 0 tradeova/naloga/executiona/numeričkih modela.

Tri NTP uzorka u 22:19 pokazuju +6,10 do +7,44 ms, Leap Indicator=0; sat nije mijenjan. [Novo stvarno opažanje ugovora i pravila](evidence/n5-rules-2026-11-25.json) nastalo je u **22:22:34 Zagreb**, uz zaseban pregled standardnih veličina. Lokalna konfiguracija zadržava svih šest izvornih opažanja; novo vrijedi najdulje do **26.11. oko 22:22:33 Zagreb**. Ne popunjava prošlost i nije dokaz računa, margine ili filla.

### Eksplicitna derivacija i obvezni prekidi

Dovršen je offline alat:

```powershell
dotnet TradingBot.ModelOps/bin/Release/net10.0/TradingBot.ModelOps.dll fx-derive --dataset RAW_FROZEN_ABSOLUTE_DIR --derived-dataset NEW_ABSOLUTE_DIR --config RESEARCH_JSON --plan RESERVED_SPLITS_JSON --coverage FROZEN_COVERAGE_JSON --from 2026-11-24T08:00:00Z --to 2026-11-24T16:00:00Z --output NEW_ABSOLUTE_REPORT_JSON
```

Izvor se ne mijenja. Izlaz je nova nepromjenjiva mapa s Parquetom, kompletnim `exclusions.jsonl`, `coverage.json` i `derivation.json`. Izuzima samo parove s poznatim izričito odbijenim dijagnostičkim zapisima; zdravi nepotpuni par, nepoznata ocjena, konflikt ili duplikat prekidaju derivaciju. Zadržava zdravo označene stale kotacije kako ih isti agregacijski prag naknadno odbija. Ne popravlja cijene, ne dodaje ask/bid ni umjetni fill.

Uz originalne prekide dodaje konzervativni interval neizvjesnosti oko izuzetog zapisa, od ranijeg opažanja/izvornog vremena do sljedećeg potpunog para, odnosno do cutoffa. To nije tvrdnja o brokerskom prekidu. Manifest hashom veže metapodatke dokaza, konfiguraciju/plan, ledger i coverage. Replay i kontinuirani audit automatski preuzimaju vezane prekide; izmijenjen/nestao dokaz ili pokušaj njihove zamjene odbijaju se. Append i običan snapshot izvedenog skupa nisu dopušteni. Ovo je zaštita integriteta lokalnog artefakta, ne kriptografski potpis izdavatelja ni dovršeno vezanje stvarnih ML labela uz podjele.

Raspon derivacije ograničen je na sedam dana, najviše 10.000 izuzetih parova i 10.000 ulaznih intervala. Memorija koristi blokove i ograničen popis izuzeća. Izlaz se objavljuje tek nakon provjere nepromijenjenog izvora i točnog zadržanog sadržaja; neuspjela `.incomplete-*` mapa ostaje za dijagnostiku. Nema prepisivanja postojećeg izlaza.

Stvarni zamrznuti dan **24.11. 09–17 Zagreb** daje **1.025.267 → 1.025.266 događaja**, uz jedan izuzeti izričito odbijeni Stale bid. Strogi ulaz je provjeren. Naknadni kontinuirani audit pokrenut je **bez `--coverage`**, provjeravajući automatsko vezanje. Hash značajki ostaje `411CC96279E4D1080987659CD2CFE1818A297640A4F01071A700DB3A119F1A7F`; 5s ostaje 5.745/5.759 finalnih barova i 5.520 zagrijanih frameova, 15s 1.914/1.919 i 1.789, opaženih minuta 480. Pojedini dijagnostički brojači praznih/stale prozora razlikuju se zbog eksplicitnog izuzeća; ne tvrdi se jednakost cijelog izvještaja.

**842/842 Release testa**, bez preskočenih, te obvezni IBKR DLL/publish/missing-and-changed-DLL guardovi prolaze. Pokriveni su ledger, konzervativni/trailing prekidi, neispravan ulaz, očuvanje stale parova, nepromjenjivost izvora/izlaza, batch paritet, izmjena dokaza/coveragea/ledgera, replay automatsko vezanje i CLI holdout zaštita. Ovo je implementacija i lokalna provjera, ne stvarni paper order test.

### Zašto 25.11. nije prihvaćen

Dnevni snapshot ima **2.373 datoteke / 257.425 manifest redaka**. Coverage bilježi 241 fazu: 120 heartbeat timeout faza i 121 fazu nepoznate pokrivenosti. Unija pokriva **21.616,60 od 28.800 sekundi** fiksnog prozora, uključujući planiranu pauzu od 13:29. Broj faza nije broj zasebnih brokerskih prekida. Problemi su počeli prije preseljenja; nije opravdano sve pripisati planiranom gašenju ili Auto logoutu.

Strogi audit odbija par `IBKR:FXQ:1ab90870133843f1826a0fcbc4ad9449:12412`: postoji samo ask, primljen **09:46:14.814 Zagreb**, označen Healthy. Ne postoji dovršen pozitivan bar audit za taj dan. Adapter trenutačno filtrira neispravnu cijenu svake strane zasebno; obrazac identifikatora u okolini odgovara mogućem preskakanju jedne strane. Bez izvornog callback zapisa uzrok nije potvrđen. Nedostajući bid nije izmišljen niti je Healthy orphan prešutno uklonjen.

Dodatni pregled našao je da **svih 257.425 događaja dnevnog snapshot-a 25.11. ima cijenu 0,00001–0,00120**. Taj skup nije prihvatljiv kao tržišni EUR/USD istraživački uzorak bez razjašnjenja izvora. Na odabranoj datoteci kanonski hash spremljen prije Parquet serijalizacije potpuno odgovara pročitanim redcima; četiri kontrolne cijene također prolaze numerički roundtrip. To opovrgava promjenu cijene tijekom spremanja u toj datoteci, ali ne dokazuje podrijetlo svih callbackova niti ispravnost SDK-a/brokerskog feeda. Potrebno je usporediti izvorne callbackove i TWS prikaz pri ponavljanju anomalije, uz eksplicitnu kontrolu cijelog para i zabilježenu neizvjesnost.

Kontrolni 24.11. ima cijene **1,09047–1,09804**, a aktualni memorijski quote u 22:49 je **1,09752 / 1,09754**. Pregled cijena filtrira izvorno event vrijeme, pa 24.11. broji 1.025.301 događaj, uključujući primitke neposredno nakon cutoffa; as-of audit pravilno broji 1.025.267. Ti brojevi nisu kontradikcija. Normalan raspon nije nezavisna potvrda točnosti tržišne cijene.

### Novi budući krug i operativni nastavak

[Rezervacija v2](evidence/n5-reserved-splits-v2-2026-11-25.json) nastala je **25.11. u 22:27 Zagreb**, prije novih sesija. Stari plan ostaje nepromijenjen; stari završni uzorak još nije bio nastao niti je analiziran. Razlog novog kruga je neuspjela pokrivenost trening dana, ne strateški rezultat. Nova konfiguracija ima TrainingWindowDays=4 radi vikenda, uz nepromijenjene minimume 100/30/50 i buffer 120 s; konfiguracija/plan prošli su postojeću validaciju.

| Namjena | Fiksne dnevne sesije 09–17 Zagreb | Puni interval Zagreb |
| --- | --- | --- |
| Trening | 26. i 27.11. | 26.11. 09:00 → 30.11. 09:00 |
| Validacija | 30.11. | 30.11. 09:00 → 1.12. 09:00 |
| Završni holdout | 1.12. | 1.12. 09:00 → 2.12. 09:00 |

To je uvjetna rezervacija, ne obećanje završetka N5. U svakom dnevnom prozoru i dalje trebaju ≥360 opaženih minuta i ≥95% zdravih finalnih 5s prozora, pouzdane cijene/parovi te dostupna pravila. Novi podaci bez rješenja anomalija nisu automatski prihvaćeni. Prije N6/N7 ostaje povezati stvarne label intervale i replay/evaluation s planom. N3 repovi punog manifesta ostaju otvoreni; ova promjena nije optimizacija trajnog spremanja.

Korisnik je potvrdio **Auto logout uključen, Auto restart isključen**. Zatražena je zamjena s Auto restart u TWS → Global Configuration → Lock and Exit, izvan dnevne sesije; promjena još nije potvrđena. [IBKR opis](https://www.interactivebrokers.com/support/faq/content/29091366). Kolektor ne može obnoviti zatvoren/odjavljen TWS bez prijave. Sljedeći dnevni pregled ima smisla 26.11. oko 16:30 radi provjere novih cijena i osvježenja pravila, pa nakon 17:00 za prihvat cijelog dana. Nema naloga, nove evaluacije ishoda ili model approvala.

## Provjera i zaštite povezivanja — 26.11.2026.

**N5 ostaje otvoren.** [Strukturirani dokaz](evidence/n5-collection-recovery-2026-11-26.json) povezuje zamrznutu noćnu kopiju, izvorni manifest, logove povezivanja, audit, cijene, testove i runtime. Zajednički branch i radni checkout prije izmjena bili su čisti na `4afb370`.

### Stvarni prekid i dnevni rezultat

U provjeri nakon 18:00 Zagreb kolektor PID 18164 radio je, ali zadnji tick bio je od **06:27:42**, a zadnji minutni bar od 06:26. TWS proces 25800 nastao je prethodne večeri u 23:45:08 i port 7497 slušao je. Log prvi put u **06:27:41** bilježi `1100`, ponovljen kasnije tijekom jutra i u 18:03, bez zabilježenog oporavka u pregledanom nizu. Prema [IBKR dokumentaciji](https://www.interactivebrokers.com/docs/tws-api/doc/error/codes), to označava prekid TWS–IBKR, dok 1101/1102 potvrđuju povratak s izgubljenim/očuvanim pretplatama. Konkretan uzrok udaljenog prekida nije dokazan; nije opravdano sve pripisati Auto logoutu. Otvoren lokalni socket nije dokaz funkcionalnog feeda.

Izvorni manifest zamrznut nakon dnevnog cutoffa ima **0 bid/ask datoteka i 0 redaka za 26.11. 09–17 Zagreb**. Taj dan ne prolazi kriterij. Minutni backfill ne popunjava tick podatke. Rezervacija v2 ostaje sačuvana, ali više ne može zadovoljiti dva prihvaćena trening dana u svom planiranom krugu. Nema zamjene dana prema strateškim ishodima niti otvaranja završnog uzorka. Novi budući krug treba rezervirati prije njegovih podataka, nakon uspostave pouzdanog prikupljanja.

### Noćna kontrola

Snapshot **25.11. 22:20 → 26.11. 06:30 Zagreb** ima 8.645 datoteka / **293.491 događaj**, 146.745 potpunih Healthy parova i jedan izričito odbijeni dijagnostički zapis. Audit uključuje izvorne coverage faze i eksplicitni završni interval nepoznate pokrivenosti od zadnjeg ticka do cutoffa; taj interval označen je kao dokaz iz statusa/logova, nije izmišljen redak baze. Tri para potisnuta su coverage filtrom.

| Interval | Zdravi finalni barovi / očekivani | Price-feature-ready frameovi |
| --- | ---: | ---: |
| 5s | 5.152 / 5.699 (90,40%) | 2.978 |
| 15s | 1.829 / 1.899 (96,31%) | 1.546 |

Opaženo je 470 minuta. To nije zamjena za fiksni dnevni prozor, a 5s rezultat ni brojčano ne doseže dnevni prag 95%. Sve pregledane noćne cijene su **1,09572–1,09787**, bez događaja ispod dijagnostičke granice 0,5. Granica služi samo izvještaju; ništa nije izuzeto ili izmijenjeno. Anomalija od 25.11. nije ponovljena u ovoj kopiji, ali njezin izvor ostaje nepoznat. Normalan raspon nije nezavisna potvrda tržišne točnosti.

Logovi daju 478 mjernih prozora / 293.124 obrađena događaja, bez processing/storage iznimaka ili negativnih queue clock delta. Različiti log/snapshot rubovi objašnjavaju različit broj događaja. Pipeline max **456,33 ms**, queue max i najviši prozorski p99 gornji rub **570,33 ms**, quality-save max **330,22 ms**, dataset flush max **3.835,64 ms**, enqueue → durable max **10.818,91 ms**. Postojeći N3 pragovi ne prolaze; ne tvrdi se da su uklonjeni repovi trajnog spremanja. Windows prijavljuje Leap Indicator=0 i zadnju uspješnu sinkronizaciju u 16:39; novi stripchart offset nije mjeren niti je sat mijenjan.

### Izmjene i razina provjere

- Reconnect monitor više ne zaključuje da je veza oporavljena samo zato što `IsConnected` potvrđuje lokalni socket. Čeka stvarni status Connected, uz ograničeni backoff i jasnu poruku; ne šalje ponovne Start zahtjeve kroz isti otvoreni socket. Pravi pad SDK čitača (Failed) i dalje zatvara i ponovno pokreće adapter. Zaustavljanje prekida i čekanje oporavka.
- Adapter pamti prijavljenu nedostupnost prema IBKR-u. Zakašnjeli `nextValidId` ili završetak Start handshaka ne vraćaju spremnost tijekom prijavljenog prekida. 1101/1102 uklanjaju tu blokadu; read-only i dalje nikada ne dobiva order readiness. To nije nova dozvola za naloge niti zamjena za provjere svježine tržišnih podataka.
- FX BidAsk callback provjerava obje cijene prije objave ijedne strane. Nula, nebrojčana/nedopuštena cijena ili crossed par zatvaraju pretplatu s izvornim epoch/bid/ask/size vrijednostima u dijagnostičkom razlogu. Postojeći collector bilježi prekid i ponovno pretplaćuje. Prethodni valjani događaji ostaju u redu; ne nastaje jednostrani Healthy zapis zbog pojedinačnog filtriranja. Prelijevanje reda i dalje se zasebno detektira. Nije uveden proizvoljni EUR/USD cjenovni prag, pa problem pozitivnih anomalnih cijena nije proglašen riješenim.

**855/855 Release testova** prolazi bez preskočenih, uz obvezni IBKR DLL/publish i missing/changed-DLL guardove. Testirani su upstream prekid s otvorenim socketom, oporavak, kasniji socket pad, SDK reader failure, otkazivanje, zakašnjeli handshake, read-only ograničenje i pet varijanti neispravnog para. Prvi pokušaj builda pokrenut je dok je snapshot držao DLL datoteke otvorenima (MSB3021/MSB3027); nakon njegova dovršetka build i testovi uspješno su ponovljeni. To nije dokaz greške proizvoda ili potrebe za instalacijom ovisnosti.

Kolektor je uredno zaustavljen **18:16:59**, završni red QueueDepth=0, Failures=0. Nova verzija pokrenuta je **18:17:15**, PID 23540, na istoj bazi i datasetu. Hash runtime Infrastructure DLL-a jednak je testiranom buildu. Potvrđeni su ReadOnlyApi=true, TradingSettings.Enabled=false, ForexPaperExecutionEnabled=false i AutomaticPaperSignalsEnabled=false. Pri opažanju 18:17:58 socket/pretplate su aktivni, ali novih kotacija još nema. Stvarni oporavak prikupljanja i ponašanje nove zaštite na brokerskom neispravnom callbacku stoga nisu potvrđeni; provedene su lokalne simulacije i provjera pokretanja, bez naloga.

### Otvoreni ulazi

Read-only proba osvježenja pravila vratila je `Passed=false`, `InvalidOperationException`, bez snapshota. Službena tablica veličina ponovno je pregledana, ali to samo ne osvježava brokersko opažanje. Prethodna pravila vrijede najdulje do **26.11. 22:22:33 Zagreb**; vrijeme nije pomaknuto, pravila nisu retroaktivno obnovljena.

Od korisnika je zatražena provjera TWS statusa veze i po potrebi nova paper prijava te potvrda Auto restart postavke. Odgovor još nije zaprimljen pri spremanju ovog izvještaja. Slijede: potvrda svježih kotacija, uspješna nova read-only proba pravila, unaprijed rezerviran budući krug, dnevni prihvat po istim kriterijima i povezivanje stvarnih labela s podjelama prije N6/N7. Nema novih strateških ishoda, model approvala ili potvrde N5/FX-12/paper spremnosti.

## Ponovno aktivno prikupljanje i rezervacija v3 — 30.11.2026.

Nakon korisnikove paper prijave potvrđen je povratak stvarnih tickova. Isti kolektor **PID 23540**, pokrenut 26.11., bez našeg restarta ponovno je uspostavio vezu **30.11. u 10:10:57 Zagreb**. Log bilježi raniji neuspjeh SDK-a, čekanje 30 s i uspješan sljedeći pokušaj. U 10:11:46 prima se bid/ask **1,09221 / 1,09223**, a sva četiri runtime ograničenja naloga ostaju aktivna. To je stvarni dokaz oporavka postojeće instance nakon korisnikove prijave, ne dokaz autonomne TWS autentikacije ili izvršenja naloga.

Read-only proba ugovora i pravila uspješna je **10:12:31 Zagreb**. Novo opažanje dodano je kao sedmo u lokalnu konfiguraciju, bez izmjene prijašnjih vremena. Vrijedi najdulje do **1.12. oko 10:12:31 Zagreb**, pa prije sutrašnjeg dnevnog prozora treba ponovno osvježavanje. Standardne EUR veličine ponovno su pregledane u [IBKR tablici](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php). To ne potvrđuje marginu, odd-lot, provizije ili fill. Tri NTP uzorka u 10:12 daju **+6,57 / +4,53 / +2,71 ms**; Windows prijavljuje Leap Indicator=0. Sat nije mijenjan.

[Rezervacija v3](evidence/n5-reserved-splits-v3-2026-11-30.json) zapisana je **30.11. u 10:14 Zagreb**, prije svih novih podjela. Stari planovi v1/v2 ostaju nepromijenjeni; v2 je već odbijen zbog praznog trening dana 26.11., bez uvida u njegov budući završni rezultat. Današnji oporavak služi razvoju i provjeri kvalitete, ne zamjenjuje fiksni prihvatni dan. Nema strateških ishoda ili treniranja modela.

| Namjena | Fiksne dnevne sesije 09–17 Zagreb | Puni interval Zagreb |
| --- | --- | --- |
| Trening | 1. i 2.12. | 1.12. 09:00 → 3.12. 09:00 |
| Validacija | 3.12. | 3.12. 09:00 → 4.12. 09:00 |
| Završni holdout | 4.12. | 4.12. 09:00 → 5.12. 09:00 |

Konfiguracija se vraća na dva kalendarska trening dana jer novi prozor ne prelazi vikend; zahtjev za dva prihvaćena otvorena dnevna prozora nije smanjen. Ostaju ≥360 opaženih minuta i ≥95% finalnih zdravih 5s prozora po danu, minimumi labela 100/30/50, buffer 120 s i provjere stvarnog kraja labele. Postojeća validacija plana i konfiguracije prolazi. Ni ovaj raspored nije obećanje prihvata ili profitabilnosti.

Korisnik je odabrao **Auto logout u 23:45** i ručnu paper prijavu unutar nekoliko minuta. To je dogovoreni postupak, ne postavka koju je agent promijenio niti dokaz da je svaka buduća prijava uspješna. Prekid ostaje u coverage evidenciji; nakon prijave provjeravaju se novi tickovi. Noćni planirani prekid ne ometa unaprijed određeni dnevni prozor, ali ostaje relevantan svakom cjelodnevnom replayu. Sljedeći pregled **1.12. oko 08:30 Zagreb** omogućuje provjeru feeda i obnovu pravila prije 09:00; dnevni prihvat radi se tek nakon 17:00.

### Kontrolni uzorak i ispravak dostupnosti pravila

Pet punih minuta nakon novog opažanja pravila, **10:13–10:18 Zagreb**, zamrznuto je u 100 datoteka / 12.680 manifest redaka. Nakon event/receive cutoffa ostaje **12.650 događaja / 6.325 potpunih parova**, bez duplikata, odbijenih dijagnostičkih parova ili coverage prekida. Naknadna usporedba izvornog manifesta potvrđuje istih 100 datoteka i hashova; nema izostale naknadno zapisane datoteke za taj raspon.

- 5s: **59/59 finalnih zdravih barova**, 34 price-feature-ready framea, najdulji niz 59.
- 15s: **19/19 barova**; još nema 26-bar warmupa u tako kratkom offline uzorku.
- Cijene **1,09205–1,09255**, najveći razmak parova **2,5298 s**, srednji quote-weighted spread **0,1451 pipa**, maksimum **0,3 pipa**. Nema opažene anomalije blizu nule; izvor anomalije od 25.11. ostaje nerazjašnjen. Ovo nije dokaz izvršivog spreada ili profita.

Dodatni `fx-dataset-review` najprije je prijavio da pravila nisu dostupna za svih 6.325 parova. Reprodukcija je potvrdila **sedam učitanih opažanja**: znanstveni zapis decimalnog broja nije uzrok. `ConfigurationBinder` pretvara ISO vremena s offsetom u `DateTimeKind.Local`; pregled je izravno uspoređivao lokalne clock tickove s UTC kotacijama. Na ovom računalu novo opažanje 09:12 UTC postalo je 10:12 Local pa je pogrešno izgledalo kao buduće. I izračun isteka mogao je biti pomaknut za sat.

Pregled sada ponovno koristi istu UTC normalizaciju koju `ForexResearchContract` već primjenjuje u replayu; ponašanje tog contracta nije promijenjeno. Neodređena vremena bez UTC/offset oznake odbijaju se. CLI uključuje i strogo učitavanje research postavki, tako da neispravno opažanje ne može biti prešutno preskočeno. Dodani su testovi istog trenutka u Local/UTC obliku, dostupnosti i isteka, neodređenog vremena te neispravnog JSON opažanja.

Ponovljeni pregled **iste konfiguracije i istih kanonskih podataka** daje **0 parova bez dostupnih pravila**, umjesto 6.325. Izvorni neispravan izvještaj sačuvan je zasebno. Kotacije, datumi opažanja, pragovi i rezervacija nisu izmijenjeni. Povijesni brojači dostupnosti pravila iz starog pregleda ne smiju se koristiti za prihvat bez ponovnog izračuna; bar/feature statistike nisu ovisile o toj usporedbi. Raniji replay imao je UTC normalizaciju i nije ovim dokazano pogođen.

Četiri log prozora unutar kontrolnog raspona obuhvaćaju 9.988 događaja: bez processing/storage grešaka, negativnih queue clock delta ili source age >2 s. Pipeline max **32,24 ms**, queue max **33,79 ms**; dataset flush max **2.906,66 ms**, enqueue → durable max **8.513,09 ms**. Posljednja mjera prelazi raniji prag 7.500 ms, a uzorak je kraći od potrebnih 60 minuta. **N3 nije proglašen riješenim**, niti pet minuta zamjenjuje dnevni ili višednevni N5 prihvat. Aktivni kolektor nije restartan ili nadograđen tijekom ove offline izmjene; ostaje na testiranoj verziji `516abf1`.

**859/859 Release testova** i obvezni IBKR publish/guardovi prolaze. [Dokaz nastavka](evidence/n5-resume-2026-11-30.json) i [novo opažanje pravila](evidence/n5-rules-2026-11-30.json) sačuvani su uz hashove kontrolnih artefakata. Nema naloga ili model approvala; N5 ostaje otvoren do prihvata budućih sesija i preostalih uvjeta.


## Jutarnja sesija — 1.12.2026.

Isti kolektor PID 23540, runtime `516abf1`, prima EUR/USD bez restarta ili promjene postavki. U 09:26:02 Zagreb bid/ask je **1,09120 / 1,09122**; aktivne su sve četiri zabrane naloga, a Trades, OrderRecords, ExecutionRecords i NumericalModelRecords ostaju prazni. Offline alati koriste provjereni commit `9586297`; produkcijski kod nije mijenjan u ovoj provjeri.

Nova read-only proba uspjela je **09:21:17 Zagreb**, prije isteka jučerašnjih pravila u 10:12. Osmo opažanje dodano je u novu lokalnu konfiguraciju `TestResults/n5-morning-20261201/research-v3-100.json`; prethodnih sedam i sve ostale postavke uspoređene su i ostaju nepromijenjene. `VerifiedAtUtc=2026-12-01T08:21:07.6129837Z`, `ObservedUtc=2026-12-01T08:21:17.1207477Z`; valjanost najdulje do **2.12. u 09:21:07 Zagreb**. [Službena tablica veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php) ponovno je pregledana. Ovo ne potvrđuje marginu, provizije ili izvršenje. Sat u 09:20 daje **+34,72 / +42,31 / +34,40 ms**, Leap Indicator=0, posljednju uspješnu sinkronizaciju 08:48:39; postavke sata nisu mijenjane.

### Početak prvog trening dana

Zamrznut je cijeli fiksni početak **09:00–09:20 Zagreb**, bez odabiranja povoljnih pododsječaka: 376 datoteka / 46.074 manifest redaka; nakon oba vremenska cutoffa **45.910 događaja, 22.955 potpunih parova**. Naknadna usporedba potvrđuje iste datoteke i hashove u izvornom manifestu. Nema duplikata, odbijenih dijagnostičkih parova, coverage prekida ili potisnutih parova.

- 5s: **239/239** zdravih finalnih barova, **214** zagrijanih frameova i niz od 239 barova.
- 15s: **79/79** barova, 54 zagrijana framea.
- 20 opaženih minuta, cijene **1,09095–1,09155**, prosječan quote-weighted spread **0,1391 pipa**, maksimum 0,4 pipa.
- Svi parovi imaju tada dostupna pravila, nema stale parova. Četiri razmaka između callbackova prelaze prag razmaka pregleda (najveći 3,3502 s); to nije kašnjenje starosti kotacije niti nedostajući 5s bar.

Ovo još nije prihvat cijelog dana. Nakon 17:00 treba snimiti i provjeriti puni prozor 09–17 prema istim pragovima ≥360 opaženih minuta i ≥95% finalnih zdravih 5s barova. Rezervacija v3 i njezin hash ostaju nepromijenjeni: trening 1./2.12., validacija 3.12., holdout 4.12. Nema novih strateških ishoda, labela, treninga ili pregleda završnog holdouta.

### Noć i kašnjenja

Noćni razvojni raspon **30.11. 23:00 → 1.12. 09:00 Zagreb**, prije početka v3 treninga, zamrznut je u 9.819 datoteka / 408.821 manifest redaka. Audit obrađuje **408.493 događaja**, 204.246 potpunih parova i jedan odbijeni stale dijagnostički zapis bez druge strane; pet parova potiskuje coverage. Čuva svih **13 zapisa prekida** (faze, ne 13 neovisnih incidenata). Dobiveno je 6.337/7.019 finalnih 5s barova (**90,28%**) i 4.240 zagrijanih frameova. To nije prihvaćena dnevna sesija i sirovi ulaz nije odobren za izvršni replay. Ako se kasnije koristi razvojno, treba postojeći izričiti `fx-derive` s potpunom evidencijom izuzetaka i prekida.

IBKR log potvrđuje 1100→1102 u **23:25:41–23:29:32** i **06:27:49–06:30:34**. Kolektor je sam nastavio primanje nakon potvrđenog povratka veze. Prvi coverage interval počinje 23:15 zbog prethodne zatvorene FX sesije i traje do 23:29:33; nije dokaz da je brokerski incident započeo u 23:15. Evidentirani su i noćni heartbeat timeouti. Iz ovih zapisa nije potvrđena odjava/prijava točno u 23:45 niti samostalna TWS autentikacija.

Noćnih 559 log prozora bilježi **87 događaja starijih od 2 s pri primitku**. Najstariji je 13,425 s pri obnovi pretplate oko 23:53; čekanje u našem redu samo 0,079 ms, obrada 64,65 ms. Skup oko 06:02 ima 24 takva događaja, najstariji 5,100 s, red 0,112 ms i obradu 0,108 ms. Još 60 je neposredno prije prekida u 06:27, najviše 2,014 s. Razlika brokerovo vrijeme → primitak uključuje izvor, prijenos i SDK; ovi logovi ne određuju njihov pojedinačni doprinos. Nema zabilježenog dispatch batcha preko 250 ms u tom rasponu. Ne ispravljaju se izvorna vremena i ne slabe stale zaštite.

Jutarnjih 20 log prozora ima 46.566 događaja, bez processing/storage grešaka i bez source age >2 s; log prozori nisu isti cutoff kao sirovi audit pa se brojevi događaja razlikuju. Pipeline max **38,67 ms**, red max **41,59 ms**, dataset flush max **3,610 s**, enqueue → durable max **9,713 s**. Noću su flush/durable maksimumi **4,407 / 10,541 s**. Najsporiji noćni flush ima manifest read 517,76 ms, Parquet serialize 22,93 ms i manifest write 3.021,88 ms. Time je potvrđen zaseban trošak manifesta, ne objašnjenje svih SQLite čekanja.

SQLite istodobno ima 278 sporih operacija/faza: 207 commitova (max **2,049 s**), 18 SELECT-a (max **4,137 s**) i 53 ostale faze (max 1,409 s). Nisu mijenjani disk, napajanje, SQLite ili aktivni manifest tijekom ove provjere. **N3 ostaje otvoren**; nema zaključka da je kašnjenje uklonjeno ili da su svi incidenti istog uzroka.

Postojeći snapshot integritet, kontinuirani jutarnji/noćni audit, strogi jutarnji pregled i validacija plana/konfiguracije prolaze. Produkcijski kod nije mijenjan pa 859 testova nije nepotrebno ponovno pokretano; to je rezultat prethodnog commita, ne novog testa. [Strukturirani dokaz](evidence/n5-morning-2026-12-01.json) sadrži hashove lokalnih artefakata, a [nova pravila](evidence/n5-rules-2026-12-01.json) stvarna vremena opažanja. Slijedi puni dnevni prihvat nakon 17:00; sutra oko **08:30** obnova pravila prije nove dnevne sesije.


## Prvi cijeli trening dan v3 — 1.12.2026.

**Fiksni dnevni prozor 09–17 Zagreb prolazi unaprijed postavljene kriterije pokrivenosti. N5 kao cjelina još nije završen.** Pragovi ≥360 opaženih minuta i ≥95% finalnih zdravih 5s barova nisu mijenjani. Rezervacija v3 ostaje identična: drugi trening dan 2.12., validacija 3.12. i holdout 4.12. Nisu pregledani strateški ishodi niti završni uzorak.

Zamrznuto je svih **9.008 datoteka / 991.842 manifest redaka** za 08–16 UTC. Audit nakon event/receive cutoffa ima **991.518 događaja / 495.759 potpunih parova**, bez duplikata, nepotpunih parova, dijagnostičkih izuzetaka ili coverage prekida. Naknadna usporedba izvornog manifesta potvrđuje iste datoteke i hashove. Izvor nije prepisan, podaci nisu ručno čišćeni i nije potrebna izvedena kopija za uklanjanje dijagnostičkih orphan zapisa u ovom konkretnom dnevnom uzorku. Strogi pregled prolazi, ali time nisu potvrđeni izvršenje ili model.

| Mjera | Rezultat |
| --- | --- |
| Opažene minute | **480** |
| Zdravi finalni 5s barovi | **5.755 / 5.759 = 99,93%** |
| Zagrijani 5s frameovi | **5.630** |
| Finalni 15s barovi / zagrijani frameovi | 1.917 / 1.919; 1.842 |
| Parovi bez tada dostupnih pravila | **0** |
| Stale parovi | **7**, sačuvani u izvoru |
| Raspon cijena | 1,08522–1,09257 |
| Prosječni quote-weighted spread / maksimum | 0,1372 / 1,2 pipa |

Četiri nedostajuća 5s bara čine dva prozora bez kotacija i dva s potisnutim barom zbog stale događaja. Svih 14 stale događaja odgovara sedam parova; standardni agregator ih odbija bez promjene zaštita. Auditov naziv `completeHealthyPairs` opisuje strukturu/spremljeni status, ne jamči da je svaki par dovoljno svjež za svaki kasniji consumer. Pregled dodatno provjerava stvarnu starost i zato iskazuje sedam stale parova. Najveći opaženi razmak između parova je 6,319 s; razmak nije isto što i kašnjenje pri primitku. Maksimalni niz 512 ograničen je retentionom. Audit tolerira 466 pojedinačnih događaja najviše 50,24 ms ispred lokalnog vremena, unutar već postojeće granice 250 ms; ne pomiče njihove timestampove.

### Kašnjenja i otvoreni N3

476 log prozora s 990.748 događaja ima nula processing/storage grešaka i 14 događaja starijih od 2 s pri primitku. Logovi i Parquet imaju različite rubove agregacije pa brojevi događaja nisu izravno jednaki. Oko **16:10** dvanaest događaja doseže 2,434 s source age, uz red 0,223 ms i obradu 0,009 ms za najstariji; oko **16:41** dva dosežu 2,109 s, red 0,047 ms i obradu 0,101 ms. To ne podupire lokalnu pipeline obradu kao uzrok tih višesekundnih starosti, ali ne razdvaja broker, mrežu i SDK prije callbacka. Nema zabilježenog dispatch batcha preko 250 ms u rasponu.

Pipeline max **55,84 ms**, red max **91,09 ms**. Dataset flush max **4,144 s**, enqueue → durable max **10,415 s**. Najsporiji flush: čitanje manifesta 635,10 ms, Parquet serijalizacija 122,26 ms, zapis manifesta 2.938,15 ms; ostatak ukupnog vremena nije proizvoljno pripisan SQLiteu. Zasebna SQLite evidencija ima 321 sporiju operaciju/fazu: 232 commita (max **1,984 s**), 16 SELECT-a (max 842,00 ms), 73 ostale faze (max 1.252,83 ms). N3 ostaje otvoren; prihvat pokrivenosti dana ne zatvara zahtjev latencije.

### Nastavak prikupljanja

Read-only proba pravila ponovljena je **20:02:54 Zagreb**, uz ponovni pregled [službene IBKR tablice veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php). Deveto stvarno opažanje dodano je u `TestResults/n5-day-20261201/research-v3-100.json`; prethodnih osam i sve ostale postavke uspoređene su i ostaju nepromijenjene. `VerifiedAtUtc=2026-12-01T19:02:54.1340665Z`, `ObservedUtc=2026-12-01T19:02:54.4094416Z`; valjanost najdulje do **2.12. u 20:02:54 Zagreb**, dovoljno za sutrašnji fiksni dnevni prozor. Ovo večernje opažanje nije retroaktivno primijenjeno na današnje podatke: dnevni pregled koristi ranija tada dostupna pravila.

Sat u 20:03 zaostaje **63,60–66,25 ms**, Leap Indicator=0, posljednja uspješna sinkronizacija 17:55:04; postavke nisu mijenjane. Isti kolektor PID 23540 radi na `516abf1` bez našeg restarta; sva četiri ograničenja naloga ostaju aktivna. U 20:04 prima svjež EUR/USD bid/ask 1,08635 / 1,08637. Operativna baza ima nula tradeova, naloga, executiona i numeričkih modela.

Prolaze provjera hashova i potpunosti snapshota, kontinuirani audit cijelog dana, strogi quote/rules pregled te validacija plana i konfiguracije. Produkcijski kod nije mijenjan; lokalni puni paket od 859 testova pripada prethodno provjerenom kodu i nije ponovno pokretan samo zbog dokumentacije. [Dnevni dokaz](evidence/n5-day-session-2026-12-01.json) sadrži hashove artefakata, [večernja pravila](evidence/n5-rules-evening-2026-12-01.json) čuvaju stvarna vremena. Sljedeći puni pregled **2.12. nakon 17:00** i obnova pravila prije 20:02. Kolektor/TWS ostaju aktivni, uz dogovorenu ručnu prijavu nakon noćne odjave. Za završetak N5 i dalje trebaju preostale sesije te vezanje stvarnih labela, granica i purginga uz rezervaciju prije daljnje evaluacije.


## Odbijeni drugi trening dan — 2.12.2026.

**Fiksni prozor 09–17 Zagreb odbijen je i po pokrivenosti i po valjanosti cijena. Krug v3 ne može prijeći u prihvaćenu evaluaciju.** Dan 1.12. ostaje valjan razvojni dokaz; ne spaja se naknadno s odabranim povoljnim datumom. Izvorna rezervacija nije prepisana, sutrašnji prozor ne proglašava se valjanom validacijom neuspjelog trening kruga, niti je otvoren završni holdout. Novi budući krug još nije rezerviran.

Zamrznuto je **2.118 datoteka / 215.012 događaja / 107.506 potpunih parova**. Naknadni manifest ima iste datoteke i hashove. SVE spremljene dnevne cijene su **0,00001–0,00073**. Odvojeni IBKR.Midpoint put u operativnoj bazi ima svih 480 minutnih barova, raspona **1,08422–1,087065**; to nije zamjena za izgubljene tickove niti sinkrona referenca svakog para. Podaci se ne popravljaju dodavanjem pretpostavljene konstante.

Coverage sadrži **2.801 zapis**, od toga **1.389 intervala neispravnog FX BidAsk callbacka**. Broj zapisa nije broj neovisnih brokerskih incidenata. Nulte, negativne i crossed callbackove postojeća zaštita odbija prije objave obiju strana; zatim slijedi ponovna pretplata. Pozitivne cijene blizu nule prolaze postojeću strukturnu provjeru — to je otvoren nedostatak prepoznavanja cjenovne anomalije, ne dokaz ispravnog feeda. Audit zato može označiti par/bar strukturno zdravim iako nije tržišno valjan. Nije uvedena proizvoljna fiksna donja granica cijene.

Audit: **150** minuta s uporabljivim parovima, **1.411/5.759 (24,50%)** strukturno zdravih finalnih 5s barova, 1.046 zagrijanih frameova, 44 callback sesije, 44 coverage-potisnuta para. Čak i bez nevaljanih cijena ne prolazi ≥360 minuta i ≥95% barova. Budući da već svi spremljeni dnevni tickovi imaju pogrešnu razinu cijene, nema smisla čistiti pojedine redove i zvati ostatak prihvaćenim izvršnim skupom. Sirovi podaci i coverage ostaju netaknuti.

### Što je utvrđeno o uzroku

- Prvi evidentirani neispravni callback danas je oko **06:05:36 Zagreb**, posljednji **18:51:43**. Za posljednji SDK ulaz bid/ask je **−0,00238 / −0,00237**.
- Logger čuva izvorne `double` argumente `tickByTickBidAsk` prije SQLitea/Parqueta. Pregledani adapter ne oduzima referentnu cijenu. Pinned SDK tekstualno čita invariant double; protobuf dekoder izravno preslikava PriceBid/PriceAsk. Runtime DLL hash odgovara službenom spremljenom 10.49.02 artefaktu. To sužava problem, ali bez tadašnjeg raw/protobuf zapisa ne dokazuje točan kvar u TWS-u, SDK-u ili feedu.
- TWS proces 25436 pokrenut je **1.12. u 23:46:35**, kolektor PID 23540 ostao je isti od 26.11. Log danas ima 1100→1102 u **18:52:17–18:52:32**, nakon čega su potvrđene normalne kotacije. Korelacija s oporavkom nije dokaz uzroka. Korisnik je naknadno potvrdio: danas nije ništa mijenjao ili ponovno pokretao u TWS-u. Oporavak nije bio rezultat njegove intervencije; time još nije utvrđen uzrok prethodno neispravnih cijena.
- Prvi puni kontrolni sat nakon oporavka **18:53–19:53 Zagreb** ima **31.944 para**, cijene **1,08369–1,08439**, 60 minuta, **714/719** zdravih 5s barova i 565 zagrijanih frameova, bez coverage prekida. To je razvojna dijagnostika, ne zamjenski trening dan.

Dodana je [samostalna SDK proba](../scripts/FxFeedProbe/README.md), bez bota, baze ili naloga. Koristi papirni port 7497 i zaseban client 98, 30 sekundi istodobnog L1/BidAsk opažanja, izvorne protobuf cijene i njihov decoded callback. Čuva ograničen broj uzoraka i numeričke kodove grešaka, bez podataka računa. Ne prepisuje postojeći izvještaj; build koristi postojeću obveznu checksum-provjerenu IBKR ovisnost. CI je samo gradi, ne otvara brokersku vezu.

Stvarno pokretanje novog alata u **20:03:38–20:04:08 Zagreb** na server version 225 i SDK 10.49.2.0 primilo je **186 tickova, 186 protobuf poruka i 35 L1 cijena**. Sve zadržane protobuf cijene točno odgovaraju decoded callbackovima; oba feeda imaju raspon **1,08346–1,08353**. Prva lokalna proba neposredno prije toga dala je isti zaključak. **Normalan uzorak nakon oporavka ne objašnjava ranije neispravne poruke.** Pri ponavljanju treba probu pokrenuti prije restarta, usporediti isti EUR.USD ugovor u TWS Time & Sales i sačuvati dokaze za eventualni IBKR ticket. Službeni [IBKR opis tick-by-tick podataka](https://www.interactivebrokers.com/docs/tws-api/doc/md/live-ticks) upućuje na Time & Sales.

### Preostalo i operativni status

137 dnevnih log prozora nema processing/storage grešaka, ali dataset flush max je **5,867 s**, durable max **14,170 s**. SQLite commit max 1,554 s; N3 ostaje otvoren. Kontrolni sat nakon oporavka također ima durable max 10,984 s. Mala latencija obrade sama ne potvrđuje cijene.

Pravila su obnovljena **19:55:08 Zagreb**, prije isteka prethodnih: deseto opažanje, prethodnih devet i sve ostale postavke nepromijenjene. Nova lokalna konfiguracija je `TestResults/n5-day-20261202/research-v3-100.json`; valjanost najdulje do **3.12. u 19:55:08 Zagreb**. [Službena tablica veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php) ponovno je pregledana. Sat u 19:55 zaostaje 31,06–35,53 ms, Leap Indicator=0; postavke nisu mijenjane. Sve četiri zabrane naloga ostaju aktivne, operativna baza ima nula tradeova/naloga/executiona/modela. Kolektor nije restartan ili nadograđen.

Novi dijagnostički projekt gradi se bez upozorenja i provjeren je stvarnom read-only probom; produkcijski runtime nije mijenjan. Snapshot integritet, audit, usporedba s odvojenim minutnim putem i kontrolni sat provedeni su bez treniranja ili odobravanja modela. [Strukturirani dokaz](evidence/n5-rejected-day-2026-12-02.json) sadrži hashove lokalnih artefakata; [nova pravila](evidence/n5-rules-2026-12-02.json) čuvaju stvarna vremena.

**Sljedeći prioritet prije novog prihvatnog kruga:** ponovljiva dijagnostika pri anomaliji te per-instrument usporedba neovisnih feedova i jasno operativno upozorenje. Ta automatska usporedba/obavijest još NIJE implementirana ovim alatom. Tek nakon provjere zaštite rezervirati potpuno novi budući krug. Prikupljanje može nastaviti za dijagnostiku; ne proglašavati sutrašnji dan uspješnom validacijom v3 niti obećavati završetak N5 po starom kalendaru.


## Automatska zaštita od neslaganja — 3.12.2026.

**Automatska FX provjera cijena, 3.12.2026.:** zasebni real-time L1 i tick BidAsk istog ugovora uspoređuju se prije pohrane. Neslaganje blokira cijeli par i nove FX BUY naloge, bilježi upozorenje/coverage gap i zahtijeva ponovno potvrđivanje nakon obnove. UI prikazuje blokadu i posljednji incident. **893/893 Release testova** i IBKR publish/guards prolaze. Runtime `29c1457` provjeren je na stvarnom read-only feedu: do 00:15:46 Zagreb prihvaćeno 176 parova, 30 obnova reference, bez tick reconnecta. Obnova L1 ispravlja početne prekide zbog mirovanja cijena. Zamrznuta minuta ima 42 potpuna para po 1,08383–1,08388, ali samo 9/11 kratkih barova; to nije reprezentativna sesija. Baza i dalje ima nula naloga/modela. Uzrok incidenta 2.12. nije dokazan, krug v3 ostaje odbijen, N5/FX-12 ostaju otvoreni. [Pravila](FX_FEED_CONSISTENCY.md), [dokaz](evidence/fx-feed-consistency-2026-12-03.json).


## Dnevna provjera zaštite i rezervacija v4 — 3.12.2026.

Analiziran je cijeli fiksni raspon **09–17 Zagreb**, uz isti runtime `29c1457` i isti proces kolektora od 00:13. Nisu promijenjeni pragovi, konfiguracija, modeli ili dopuštenja naloga. [Strukturirani dokaz](evidence/n5-day-session-2026-12-03.json).

### Stvarne reakcije zaštite

U **06:02:32** i **06:02:48** L1 je vratio sentinel `-1`, odnosno nedostupnu cijenu. Zaštita je blokirala podatke, zapisala incident i ponovno potvrdila referencu u 06:03:08. To nije prihvaćena negativna tržišna cijena. Nema novog `Mismatch` upozorenja nalik incidentu s cijenama blizu nule od 2.12.

U **06:27:43** TWS je prijavio 1100, gubitak veze s IBKR-om. Lokalni API socket ostao je otvoren, ali bot ispravno nije tvrdio da je feed ponovno spreman. Veza je vraćena nakon pokretanja novog TWS procesa u **10:28:02**; kolektor se sam spojio i ponovno potvrdio kotacije u **10:28:55**. Nije utvrđeno zašto se prethodni TWS nije ranije oporavio. Vrijeme novog procesa ne dokazuje tko ga je pokrenuo.

U **18:52:03** referenca je bila stara **11,681 s**, pa je zaštita ponovno blokirala tok. TWS 1100 slijedi u 18:52:13, a 1102 u 18:52:16; nova provjera prolazi u 18:52:23. Vremenska povezanost podupire prekid feeda, ali nije dokaz njegova osnovnog uzroka. Posljednji incident ostaje vidljiv na `/instruments` nakon povratka stanja Healthy; HTTP prikaz i trajni coverage zapisi stvarno su provjereni.

### Cijeli dnevni uzorak

Zamrznute su **7.864 Parquet datoteke**, s **992.174 događaja / 496.087 potpunih parova**. Naknadna usporedba cijelog izvornog raspona potvrđuje iste file hashove. Streaming audit i odvojeni pregled kvalitete imaju isti canonical SHA, bez duplikata ili odbijenih parova. Cijene su **1,08065–1,08412**; odvojeni povijesni put ima 480 minutnih barova u rasponu 1,08066–1,08412. Minutni backfill nije zamjena za izgubljene tickove.

Prvi uporabljiv par je u 10:28:55 Zagreb, posljednji neposredno prije 17:00. Postoje **392 opažene minute**, **4.692/5.759 finalnih zdravih 5s prozora (81,47%)** i **4.667 zagrijanih feature frameova**, u jednoj callback sesiji. Sve preostale dnevne praznine nalaze se prije oporavka, ali cijeli unaprijed određeni raspon ostaje nazivnik. Dan **ne prolazi** obveznih 95%; ne preimenujemo kasniji dobar odsječak u zamjenski puni dan.

Nema stale parova ili prekoračenja future tolerancije; 198 događaja ima tolerirano brokerovo vrijeme ispred primitka, najviše 32,824 ms. U opaženom toku postoji 68 razmaka iznad konfigurirane quote-gap granice, najdulji 6,359 s. To samo po sebi nije dokaz gubitka feeda, a kratki barovi nisu dokaz potpunih izvršnih labela. Pravila su dostupna za sve parove; nisu generirani trade rezultati, labele ili modeli.

U 389 log prozora koji završavaju unutar dana nema processing/storage grešaka. Pipeline max **133,34 ms**, queue max **343,80 ms**, flush max **4,360 s**, enqueue-to-durable max **9,994 s**. N3 kriteriji nisu zadovoljeni. Log prozori i točne granice quote audita nisu isti skup događaja. N5 i FX-12 ostaju otvoreni.

### Pravila i sljedeći budući krug

Ponovno je pregledana [službena IBKR tablica veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php), a odvojena read-only proba potvrdila je ugovor i cjenovna pravila. Jedanaesto opažanje je u **19:25:28 Zagreb**, s veličinama pregledanim u 19:24:59; valjanost najdulje do **4.12. u 19:24:59**. [Novi dokaz](evidence/n5-rules-2026-12-03.json). Lokalna konfiguracija `TestResults/n5-day-20261203/research-100.json` čuva svih deset prethodnih opažanja i ne mijenja strategiju, troškove ili kapital. Prvi pokušaj konfiguracije imao je UTC offset zapis koji stroga proba nije prihvatila kao DateTimeKind.Utc; zapis je ispravljen u `Z` bez promjene stvarnog vremena pregleda. Nije bilo poziva naloga.

[Rezervacija v4](evidence/n5-reserved-splits-v4-2026-12-03.json) zapisana je **3.12. u 19:28:59 Zagreb**, prije svih budućih prozora. Četiri uzastopna radna dana izbjegavaju vikend:

| Particija | Početak Zagreb | Završetak Zagreb, isključivo | Dnevne prihvatne sesije |
| --- | --- | --- | --- |
| Trening | 7.12. 09:00 | 9.12. 09:00 | 7. i 8.12., 09–17 |
| Validacija | 9.12. 09:00 | 10.12. 09:00 | 9.12., 09–17 |
| Završni holdout | 10.12. 09:00 | 11.12. 09:00 | 10.12., 09–17 |

Sadašnji dijagnostički podaci nisu dio v4. Plan je prošao postojeći stvarni CLI validator uz nepromijenjene zahtjeve **2/1/1 dana**, buffer **120 s**, najmanje **šest opaženih sati i 95% zdravih 5s prozora po dnevnoj sesiji** te minimume labela **100/30/50**. Stari v3 ostaje odbijen; novi holdout nije pročitan niti je počela njegova sesija. Generičke replay/evaluate naredbe još zahtijevaju operativnu provjeru vezivanja plana uz stvarne završetke labela; rezervacija sama ne završava N6/N7.

**Prije početka:** 4.12. napraviti dodatnu operativnu provjeru dostupnosti feeda, bez biranja strategije prema tom danu; 7.12. prije 09:00 potvrditi TWS prijavu, zdravu referencu i nova pravila. Današnja pravila ne vrijede do ponedjeljka. Pravila treba obnavljati prije isteka i tijekom kruga; nije instalirana automatska obnova ni raspoređena provjera. Za konačni pregled cijele particije holdouta treba pričekati **11.12. nakon 09:00**, a uspjeh i tada ovisi o kvaliteti, labelama i evaluaciji. Ako jutarnja veza ponovno nedostaje, dan odbiti bez pomicanja granica nakon uvida u rezultate.

Provjere ovog checkpointa: snapshot/source hashovi, cijeli stream audit, zaseban pregled pravila i podataka, validacija budućeg plana, zadržano UI upozorenje te nula operativnih naloga, izvršenja, tradeova i modela. Produkcijski kod nije mijenjan; nije ponavljana puna regresija za dokumentacijski checkpoint. Posljednjih 893 testova i GitHub CI ostaju dokaz prethodne implementacije, ne današnjeg novog testa. Kolektor je ostavljen AnalysisOnly/read-only; svi lokalni artefakti su u `TestResults/n5-day-20261203`.


## Oporavak prikupljanja i rezervacija v5 — 7.12.2026.

**V4 ne prolazi prvi trening dan; N5 ostaje otvoren.** U 11:30 Zagreb TWS je slušao na 7497, ali kolektor nije bio pokrenut i HTTP 5098 nije odgovarao. Prije restarta nije postojala nijedna današnja tick datoteka; posljednji quote event bio je 4.12. u 09:36:10 Zagreb. Posljednji log završava u 09:36:24, a Windows Kernel-Power 42 bilježi ulazak u sleep u 09:36:34. To vremensko podudaranje ne dokazuje zašto proces kolektora nije postojao nakon povratka; u pregledanom intervalu nije nađen odgovarajući application crash ili uredno gašenje procesa.

Postojeći `start-forex-collection.ps1` objavio je aktualni kod i pokrenuo kolektor u 11:31:25, PID 16000, runtime `55a39a4`. IBKR SDK 10.49.02 i hash potvrđeni su. Svih šest zaštita ostalo je uključeno: read-only, trgovanje isključeno, AnalysisOnly, live isključen, FX paper execution isključen i automatski paper signali isključeni. Nisu mijenjani produkcijski kod ni Windows power postavke. U bazi su i dalje nula tradeova, naloga, izvršenja i numeričkih modela.

Baza čuva prekid preko otvorenog dijela vikenda/noći te novu provjeru reference do 11:31:35,730. Najviše preostalih 5,473 sati do 17:00 ne može zadovoljiti šest sati ni 95% fiksnog prozora 09–17. Stara pravila istekla su 4.12. Originalni v4 JSON ostaje nepromijenjen; naknadni backfill, nova pravila ili pomicanje početka ne mogu popraviti izvorna vremena primitka.

### Pravila i kontrolni uzorak

Ponovno je pregledana [službena IBKR tablica veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php), a read-only ugovor/market-rule probe je prošao. [Novo opažanje](evidence/n5-rules-2026-12-07.json) dostupno je od **11:31:48,692**, uz valjanost do **8.12. u 11:31:06 Zagreb**. U lokalnu `TestResults/n5-start-20261207/research-v5-100.json` dodan je dvanaesti snapshot; svih jedanaest prethodnih i ostali parametri ostali su identični. Pravila nisu retroaktivno dostupna; ne potvrđuju marginu, provizije ili izvršenje naloga.

Unaprijed odabran kontrolni raspon **11:32–11:35 Zagreb** zamrznut je poslije završetka. Snapshot ima 60 datoteka/5.470 manifest redaka; filtrirani raspon ima **5.336 događaja odnosno 2.668 potpunih parova**, bez nepotpunih, stale ili previše budućih događaja. Cijene su 1,08577–1,08590. Audit daje **35/35 očekivanih finalnih 5s barova i 10 frameova s barem 26 uzastopnih barova**; 15s ima 11/11 barova i još nije zagrijan. Sva pravila dostupna su tom uzorku. Dva razmaka među kotacijama prelaze konfigurirani limit, najduži 3,129 s; to nije isto što i evidentirani brokerski prekid. Hashovi zamrznutih datoteka ponovno odgovaraju izvorniku nakon smirivanja zapisa.

U 11:36:17 zaštita je Healthy, tick i real-time L1 se slažu, 4.132 para prihvaćena su od restarta, a osam je zadržano tijekom početnog potvrđivanja. Nema novog incidenta nakon warmupa. Tri log prozora daju pipeline max 74,95 ms, ali enqueue-to-durable max **8,87 s**: N3 ostaje otvoren, a kratki uzorak nije ni reprezentativan dan ni dokaz paper izvršenja.

### Sljedeći unaprijed rezervirani krug

[V5 rezervacija](evidence/n5-reserved-splits-v5-2026-12-07.json) zapisana je 7.12. u 11:33 prije svih novih prozora; postojeći validator i dataset review potvrđuju konfiguraciju. Vrijeme u tablici je Europe/Zagreb, završetak isključiv:

| Namjena | Početak | Završetak |
| --- | --- | --- |
| Trening | 8.12.2026. 09:00 | 10.12.2026. 09:00 |
| Validacija | 10.12.2026. 09:00 | 11.12.2026. 09:00 |
| Završni holdout | 11.12.2026. 09:00 | 12.12.2026. 09:00 |

Dnevni prihvat i dalje koristi fiksno 09–17, najmanje šest sati i 95% zdravih 5s prozora. Buffer 120 s, minimumi labela 100/30/50, kapital, rizici i troškovi nisu mijenjani. Današnji oporavak služi razvoju/dijagnostici, ne novom trening danu. Završni prozor nije čitan; konačni prihvat čeka njegovo zatvaranje i provjeru stvarnih labela.

**Prije 8.12. u 09:00** provjeriti da su računalo budno, TWS prijavljen i kolektor aktivan. Tijekom dnevnih prozora ne uspavljivati računalo. Pravila obnoviti prije isteka u 11:31, poželjno pri jutarnjoj provjeri, te ih redovito obnavljati prije isteka idućih dana. Nisu uvedeni automatsko pokretanje Windows procesa, buđenje, obnova pravila ili zakazane provjere. Pri noćnom TWS logoutu potreban je ponovni login; svaki prekid ostaje u dokazima.

Restore/publish postojećeg runtimea, SDK/izvršni guardovi, stvarni read-only probe, audit, dataset review i usporedba hashova prolaze. Izolirani plan checker nakon ponovnog restorea s dostupnim NuGetom ima build bez upozorenja/grešaka; početni NU1900 bio je ograničen mrežnim pristupom. Produkcijski kod nije mijenjan: ranijih 893/893 testova ostaje prethodni regresijski dokaz, ne nova lokalna testna serija. [Strukturirani dokaz](evidence/n5-start-2026-12-07.json) veže lokalne izvještaje, hashove, guardove i ograničenja.


## Noćni audit i početak v5 — 8.12.2026.

U 10:16 Zagreb isti read-only kolektor PID 16000 prima svježe EUR/USD kotacije, bez restarta ili izmjene produkcijskog koda. Potvrđeno je svih šest izvršnih zaštita na naredbenom retku procesa; operativna baza ima nula tradeova, naloga, izvršenja i numeričkih modela. Završna provjera u 10:20 pokazuje Healthy, 21.975 prihvaćenih parova od posljednje obnove pretplate i slaganje tick/L1 cijena unutar postojeće tolerancije. To nije neovisna potvrda cijena drugog pružatelja.

### Noćno prikupljanje

Fiksni raspon **7.12. 23:15 → 8.12. 09:00 Zagreb** ima **254.932 potpuna para**, 572 minute s uporabljivom kotacijom, **6.531/7.019 zdravih 5s prozora (93,05%)** i 4.469 zagrijanih frameova. Audit čuva 26 coverage intervala/faza, devet callback sesija i osam potisnutih parova. Agregator odbija 388 stale quote događaja; nema nepotpunih parova, duplikata ili future događaja izvan tolerancije. Broj minuta s kotacijom ne dokazuje neprekidnu pokrivenost.

Nakon logouta u 23:45 feed je potvrđen u 23:57:19. Oko 01:57, 02:57, 03:57, 04:57 i 05:57 ponavljaju se prekidi zbog nedovoljno svježe L1 reference, s automatskim oporavkom; periodičnost je opažena, uzrok nije dokazan. Neispravna referenca `-1` u 06:02 također je blokirana. IBKR 1100 u 06:27:44 završava porukom 1102 u 06:29:32 i potvrđenim kotacijama u 06:29:49. Podaci se ne popravljaju umetnutim tickovima ili pomicanjem vremena. Noćni postotak ne služi zamjeni dnevnog prozora N5.

### Početak prvog trening dana

Fiksni raspon **09:00–10:15 Zagreb** ima **78.401 potpuni par, 75 minuta s uporabljivim kotacijama, 891/899 zdravih 5s barova (99,11%) i 841 zagrijani frame**. Potpunost cijelog dana još nije potvrđena. Tri coverage zapisa čuvaju prekid 09:57:45,814–09:58:23,519, uz jedan potisnuti par. Jedan dijagnostički bid zapis označen `Stale/CanPersist=false` ostaje u izvorniku i audit ga eksplicitno izuzima; ne postoji tvrdnja da je cijeli sirovi dataset spreman za strogi trade replay.

Problematična kotacija primljena je s dobi **16,306 s**, dok su monotono čekanje u redu **0,062 ms** i pipeline **22,641 ms**. Kašnjenje je već prisutno pri primitku, a nije nastalo u tom internom redu; točan uzrok kod brokera/prijenosa nije dokazan. Zaštita je odbila događaj i pretplata se obnovila. Pragovi kvalitete nisu mijenjani.

Zajednički zamrznuti snapshot sadrži 11.735 datoteka/666.809 manifest redaka; filtriranje granica provodi stvarni audit. Raspon pregledanih cijena je 1,08488–1,08774. Hashovi datoteka ponovno odgovaraju izvornom manifestu nakon stabilizacije. Izvještaji odvojeno vežu konfiguraciju, rezervaciju, coverage, kanonske događaje, izuzeća i feature hashove.

### Pravila i sljedeći korak

Ponovno je pregledana [službena IBKR tablica](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php), a read-only ugovor/market-rule probe je prošao. [Novo opažanje](evidence/n5-rules-2026-12-08.json) dostupno je od **8.12. 10:16:38**, s valjanošću do **9.12. 10:16:37 Zagreb**. Današnje jutro pokrivaju prethodna valjana pravila; nema praznine između starog i novog opažanja. Lokalni `TestResults/n5-morning-20261208/research-v5-100.json` ima 13 snapshotova uz nepromijenjenih 12 prethodnih i sve ostale parametre. Ne potvrđuje marginu ili izvršivost naloga.

**V5 rezervacija ostaje nepromijenjena.** Nastaviti današnje prikupljanje do 17:00, zatim provjeriti cijeli fiksni dnevni prozor uz izvorne kriterije najmanje šest sati i 95% zdravih finalnih 5s barova. Nema novog treninga, pregleda holdouta ili pomicanja datuma. Sutra obnoviti pravila prije 10:16; preporučena je provjera prije 09:00. Nije uvedena automatska obnova ili raspored provjera.

N3 ostaje otvoren: enqueue-to-durable max **10,96 s noću / 9,73 s ujutro**, bez zabilježenih processing/storage failures u tim log prozorima. Mjerenje cijele sesije i stvarni paper ciklus još nedostaju. Oba postojeća stream audita, validacija plana/konfiguracije u CLI-ju, source hash provjera, read-only rules probe i izvršni guardovi prolaze. Produkcijski kod nije mijenjan pa nije ponavljana puna lokalna regresija; prethodni CI za `24b8ba1` uspješan je. [Strukturirani dokaz](evidence/n5-morning-2026-12-08.json) i lokalni artefakti čuvaju sve rezultate i ograničenja.


## Međuprovjera v5 — 8.12.2026. u 12:35

Isti kolektor PID 16000 radi bez restarta. Fiksni raspon **09:00–12:35 Zagreb** ima **192.030 potpunih parova, 215 uporabljivih quote minuta, 2.569/2.579 zdravih finalnih 5s barova (99,61%) i 2.469 zagrijanih frameova**. Za 15s ima 855/859 barova i 780 zagrijanih frameova. Uporabljiva minuta ne znači cijelu minutu neprekinute pokrivenosti; ovo još nije šest sati niti prihvat cijelog dana.

Coverage ostaje isti kao ujutro: tri faze prekida oko 09:58, bez novih brokerskih/consistency prekida do kraja provjere. Jedan spremljeni odbijeni stale dijagnostički događaj ostaje u sirovom izvoru, uz jedan coverage-potisnuti par; agregator dodatno odbija osam stale quote događaja. Nema duplikata/nepotpunih parova ni future događaja izvan tolerancije. Pregledani raspon cijena je 1,08461–1,08678. Snapshot sadrži 4.219 datoteka/384.287 manifest redaka; audit filtrira granice na 384.061 događaj, uz ponovno potvrđene source hashove.

U 12:38 feed je Healthy i L1/tick referenca se slaže. Svih šest izvršnih zaštita ostaje aktivno; baza ima nula tradeova/naloga/izvršenja/modela. Istraživačka konfiguracija identična je jutarnjoj, pravila vrijede do **9.12. u 10:16** pa nova obnova nije potrebna. Rezervacija v5 i kriteriji ostaju nepromijenjeni.

Od 10:15 do 12:35 nema processing/storage failures, pipeline max je 45,31 ms, monotoni red max 56,14 ms. Ipak, enqueue-to-durable doseže **16,66 s** u prozoru prijavljenom u 12:08; najsporiji flush iz tog prozora traje 6,11 s, od čega manifest write 4,90 s. Vrijeme se preklapa s lokalnim build/test radom, ali uzročnost nije dokazana. **N3 ostaje otvoren.** Zakašnjele quote događaje audit zadržava kao ograničenje kvalitete; uspješno spremanje nije jamstvo izvršivosti.

Postojeći stream audit, numerički pregled cijena, source hash provjera i provjera konfiguracije/guardova prolaze. Produkcijski kod nije mijenjan niti je ponavljana regresija za ovu provjeru podataka. Prethodni CI za razvojne skillove (`489293a`) sada je uspješan. **Nastaviti do 17:00 i tada pregledati cijeli fiksni dnevni prozor; N5/FX-12 ostaju otvoreni.** [Dokaz](evidence/n5-midday-2026-12-08.json); lokalni artefakti su u `TestResults/n5-midday-20261208`.


## Prvi prihvaćeni trening dan v5 — 8.12.2026.

**Prvi trening dan prolazi unaprijed zadane kriterije prikupljanja.** Odluka se odnosi na cijeli fiksni prozor 09:00–17:00 Europe/Zagreb (08:00–16:00 UTC), ne na naknadno odabran povoljan odsječak. Rezervacija v5, kriteriji, troškovi i istraživačka konfiguracija ostaju nepromijenjeni.

| Kriterij | Rezultat | Ocjena |
| --- | --- | --- |
| Najmanje 6 sati promatranja | 480 minuta s uporabljivim kotacijama | prolazi |
| Najmanje 95% zdravih finalnih 5s prozora | 5.732 / 5.759 = 99,53% | prolazi |
| Dostupna i neistekla pravila za pregledane parove | 0 / 502.412 parova bez pravila | prolazi |
| Izvor, prekidi i izuzeća sljedivi | snapshot/hashovi, vezani coverage i potpuni exclusion ledger | prolazi |

Minute s kotacijom same ne dokazuju neprekidnu likvidnost; pokrivenost finalnim barovima mjeri se zasebno. Audit daje **502.412 potpunih parova i 5.557 frameova s barem 26 uzastopnih 5s barova**. Za 15s ima 1.908/1.919 finalnih barova i 1.758 zagrijanih frameova. Maksimum niza 512 ograničen je retentionom. Pregledane cijene izvedenog skupa su **1,08355–1,08753**, prosječan quote-weighted spread **0,135 pipa**, maksimalan **0,4 pipa**; to nije procjena izvršive likvidnosti niti neovisna potvrda cijena drugog pružatelja.

Četiri kraća prekida oko 09:58, 13:28, 15:14 i 16:14 ostaju u **14 izvornih coverage faza**. Četiri para su potisnuta zbog coveragea. Jedan spremljeni odbijeni stale dijagnostički događaj ostaje u sirovom izvoru, a agregator dodatno odbija osam stale quote događaja (četiri para). Nema duplikata/nepotpunih zdravih parova ili future događaja izvan konfigurirane tolerancije; najveći tolerirani lead je 126,61 ms. Log ne sadrži mismatch cijena u dnevnom prozoru. Oporavak ne briše prekide.

### Ponovljiv skup i provjere

Snapshot `TestResults/n5-day-20261208/quotes` sadrži **8.497 datoteka / 1.006.020 manifest redaka**; filtriranje granica daje **1.004.825 događaja**. Hashovi odabranih datoteka ponovno odgovaraju izvorniku. Postojeći `fx-collection-stream-audit` čuva sve prekide i dijagnostiku.

Postojeći `fx-derive` zapisao je zasebni `quotes-derived`, uklonivši **samo jedan eksplicitno odbijeni dijagnostički događaj**, uz ledger i obvezno vezane prekide. Zadržano je 1.004.824 događaja; raw podaci nisu izmijenjeni. `fx-dataset-review` provjerava 502.412 parova: sva pravila dostupna, četiri stale para i 204 razmaka iznad konfiguriranog limita (najduži 37,705 s). Zadržani stale parovi i prekidi ostaju predmet postojećih izvršnih quality gateova.

Ponovni audit izvedenog skupa koristi njegov vezani coverage. Početni pokušaj s izvornim coverage overrideom ispravno je odbijen jer bi odbacio dodatni derivation zapis prekida; naredba je ponovljena bez overridea. **Feature hash, finalni barovi i zagrijani frameovi jednaki su sirovom auditu.** Dijagnostički `missingBarsWithStaleQuotes` pada s 2 na 1 za oba intervala jer je odbijeni događaj izdvojen; nije tvrdnja da su svi dijagnostički brojači identični. Derivacija potvrđuje strukturu ulaza, ne odobrenje modela, profitabilnost ili rezultate trgovanja.

### Otvoreno i nastavak

Kolektor PID 16000 nastavlja bez restarta, sa svih šest izvršnih zaštita; nula tradeova/naloga/izvršenja/numeričkih modela. Nisu pokrenuti novi replay rezultati strategije, generiranje labela, trening ili model approval. U ovoj provjeri nisu ponavljani regresijski testovi jer produkcijski kod nije mijenjan; korišteni su postojeći audit/derive/review CLI-ji, feature paritet i hash provjere.

**N3 nije zatvoren:** monotono čekanje u redu do 1,091 s, pipeline do 118 ms, enqueue-to-durable do **16,66 s**, SQLite commit do **2,026 s**, bez zabilježenih processing/storage failures u dnevnim log prozorima. To ostaje zasebno ograničenje spremnosti za izvršenje.

Sljedeći je **drugi trening dan 9.12. 09–17**, zatim validacija 10.12. i holdout 11.12.; cijela rezervirana holdout particija završava 12.12. u 09:00. Pravila iz jutarnje provjere vrijede do **9.12. u 10:16**, pa ih treba obnoviti prije isteka, poželjno pri provjeri prije 09:00. Noćni logout zahtijeva ponovni TWS login. Nisu postavljene automatske provjere/obnova pravila.

**N5 i FX-12 ostaju otvoreni.** Minimalnih 100/30/50 labela, pripadnost njihovih stvarnih završetaka particijama, preostali dani i konačna evaluacija tek trebaju biti provjereni. Prihvat prvog dana nije prihvat cijelog trening skupa ili strategije. [Strukturirani dokaz](evidence/n5-day-session-2026-12-08.json) povezuje izvještaje, hashove i točne granice.


## Večernja obnova i priprema drugog dana v5 — 8.12.2026.

Provjera je završena **8.12. oko 22:16 Zagreb**. Noć 8./9.12. još nije završila, a drugi trening dan **9.12. 09–17** tek slijedi; ovaj zapis nije njegov prihvat niti potvrda cijele noći. Prvi trening dan ostaje prihvaćen prema zasebnom dnevnom dokazu.

Postojeći ModelOps snapshot/stream audit/dataset review za **8.12. 17:00–22:10 Zagreb** potvrđuju **191.003 potpuna para, 310 uporabljivih quote minuta, 3.694/3.719 zdravih finalnih 5s barova (99,33%) i 3.229 frameova s barem 26 uzastopnih barova**. Za 15s ima 1.239/1.239 barova i 1.214 zagrijanih frameova. Nema odbijenih dijagnostičkih, stale ili nepotpunih parova, coverage prekida ni resetiranja callback sesije. Praznih 25 petosekundnih prozora ostaje prazno; 487 razmaka iznad istraživačkog limita (najviše 17,012 s) nije automatski dokaz gubitka feeda. Nema future događaja izvan tolerancije; najveći tolerirani lead je 127,34 ms. Prosječan spread je 0,142 pipa, najveći 0,4 pipa.

Zamrznuti snapshot sadrži 4.954 datoteke / 382.050 manifest redaka; filtriranje granica daje 382.006 događaja. Hashovi odabranih datoteka odgovaraju izvornom manifestu. Svi pregledani parovi imaju tada dostupna pravila. Isti kolektor PID 16000 radi bez restarta, feed je Healthy, svih šest izvršnih zaštita je aktivno, a broj tradeova/naloga/izvršenja/modela ostaje nula.

Ponovno je pregledana [službena IBKR tablica](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php), a read-only TWS probe potvrdio je ugovor i pravilo 3188 / 0,00005. [Večernje opažanje](evidence/n5-rules-2026-12-08-evening.json) dostupno je od **8.12. 22:12:56**, s valjanošću do **9.12. 22:12:56 Zagreb**. Time su pokriveni planirani sati drugog trening dana. Nova izolirana konfiguracija `TestResults/n5-evening-20261208/research-v5-100.json` dodaje 14. snapshot; prethodnih 13, svi drugi parametri i rezervacija v5 ostaju nepromijenjeni. Opažanje nije retroaktivno i ne potvrđuje marginu ili izvršivost naloga.

Logovi imaju 307 tick prozora, bez processing/storage failures ili kotacija starijih od dvije sekunde. Pipeline max je 132,53 ms, monotoni red max 238,97 ms. **N3 ipak ne prolazi:** najgori minutni queue P99 upper bound je 133,58 ms, flush max 5,61 s, enqueue-to-durable max **12,65 s**. Kvaliteta prikupljenih barova ne zatvara problem kašnjenja spremanja.

Za drugi trening dan priprema je dostupna. Računalo treba ostati budno, a nakon TWS logouta u 23:45 potrebno je dovršiti prijavu. Prije 09:00 provjeriti stvarno noćno prikupljanje i aktualni feed; nakon 17:00 ocijeniti cijeli fiksni dnevni prozor uz izvornih najmanje šest sati i 95% zdravih finalnih 5s barova. Nema automatskog nadzora ili obnove pravila. N5/FX-12 ostaju otvoreni.

[Strukturirani dokaz](evidence/n5-evening-2026-12-08.json) veže konfiguraciju, rezervaciju, snapshot, coverage, audit i opažanje pravila. Postojeće provjere stvarnih podataka i TWS proba prolaze. Produkcijski kod nije mijenjan pa nije ponavljana regresijska testna zbirka; nema treninga, naloga, model approvala, pregleda holdouta ili promjene aktivne baze/postavki.

## Noćni prekid Windowsa i neprihvatljiv drugi dan v5 — 9.12.2026.

**Prikupljanje trenutačno ne radi.** U provjeri oko 11:14–11:20 kolektor PID 16000 više ne postoji, localhost 5098 odbija vezu, a posljednji log je od **01:17:13**. TWS je pokrenut u **11:13:11** i paper API 7497 sada sluša; to samo po sebi ne pokreće kolektor. Korisnik je izričito odabrao **samo završiti provjeru**, pa kolektor nije ponovno pokrenut niti su mijenjani runtime, DB ili trading postavke.

### Uzrok i opseg nedostajućih podataka

Windows System log potvrđuje pokretanja OS-a u **01:19:40 i 01:23:18**. Događaj 1074 u **01:23:04** navodi `TrustedInstaller.exe`, razlog `Operating System: Upgrade (Planned)` i kod `0x80020003`. Time je dokazan noćni restart zbog nadogradnje, a ne samo TWS logout. Točan trenutak i razlog izlaska kolektora prije prvog restarta nije zasebno zabilježen. Raniji TWS prekid u 23:45 oporavio se u 00:09:01 i nije posljednji prekid.

Izvorni manifest i stvarni audit završavaju kotacijom **9.12. u 01:17:09** (primitak 01:17:09,3344817). Za današnji raspon **09:00–11:10** nema nijedne quote datoteke. Postojeći jutarnji stream audit ispravno završava kodom 1 i porukom **`ModelOps: No FX paired quote data.`** To nije prolaz praznog uzorka.

SQLite ima 19 završenih noćnih coverage faza i nula jutarnjih zapisa. Ugašen proces nije mogao upisivati trajajući prekid; **nula zapisa nije dokaz neprekinute pokrivenosti**. Praznina je vidljiva u izvornom manifestu i cijelom vremenskom rasponu audita. Operativna baza nije naknadno popravljana, nema umetanja tickova ili pomicanja timestampova.

### Noćni audit dostupnih podataka

Fiksni raspon **8.12. 22:10 → 9.12. 09:00 Zagreb**, uključujući nedostajuće kasnije sate, sadrži **17.788 potpunih parova, 144 uporabljive quote minute i 1.358/7.619 zdravih finalnih 5s barova (17,82%)**. Samo 137 frameova ima barem 26 uzastopnih 5s barova; za 15s ima 543/2.539 finalnih barova i 339 zagrijanih frameova. Nema stale/nepotpunih/duplih quote događaja u spremljenom podskupu; pet parova potisnuto je coverage pravilima, a šest callback sesija čuva oporavke. To ne potvrđuje cjelovitost noći.

Snapshot ima **1.885 datoteka / 35.586 manifest redaka**, uz 35.576 događaja nakon filtriranja granica. Svi odabrani hashovi odgovaraju izvorniku. Konfiguracija je identična večernjoj s 14 povijesnih opažanja pravila; postojeća pravila vrijede do **9.12. 22:12**, pa nisu uzrok nedostajućih podataka. Nova obnova nije bila potrebna za današnji prozor.

Noćni logovi prije prestanka rada imaju nula processing/storage failures i nula prijavljenih kotacija starijih od dvije sekunde pri primitku, ali red doseže **2,24 s**, flush **11,30 s**, enqueue-to-durable **20,44 s**. **N3 i dalje ne prolazi.** Nepostojanje logova nakon 01:17 nije razdoblje bez grešaka niti dokaz rada.

### Odluka za v5

**Drugi trening dan ne može proći izvorne kriterije.** Već do 11:10 nedostaje 130 minuta početka fiksnog prozora 09–17; čak i uz savršen nastavak tada bi ostalo najviše 350 minuta (5 h 50 min), manje od traženih šest sati, uz manje od 95% mogućeg pokrića cijelog prozora. Kasniji restart ne može nadoknaditi propuštene tickove.

Prvi prihvaćeni dan 8.12. i rezervacija v5 ostaju sačuvani. Nema premještanja validacije/holdouta u trening, snižavanja kriterija ili automatske nove rezervacije. Prije novog pokušaja treba zasebno obnoviti prikupljanje, riješiti oporavak nakon Windows restarta i unaprijed dogovoriti novu rezervaciju. **N5/FX-12 ostaju otvoreni.** Nema treninga, labela, novih naloga ili model approvala; sva četiri operativna brojila ostaju nula.

[Strukturirani dokaz](evidence/n5-morning-2026-12-09.json) i lokalni `TestResults/n5-morning-20261209` sadrže snapshot, coverage, audit, provjeru izvora i izvještaj kašnjenja. Nema izmjena produkcijskog koda pa regresijska testna zbirka nije ponovno pokretana. Jutarnji audit odbijen je zbog stvarnog nedostatka podataka, ne zbog promjene kriterija.

## Oporavak i nova rezervacija v6 — 9.12.2026.

Po novoj korisnikovoj uputi kolektor je ponovno pokrenut **9.12. u 17:25:10 Zagreb**, bez publisha i uz svih šest izvršnih guardova. Zasebno je instaliran [Windows oporavak](FOREX_COLLECTION_RECOVERY.md): startup, logon i jednominutna provjera pod istim korisnikom, bez spremanja lozinke. Više stvarnih provjera vratilo je rezultat 0 i zadržalo isti PID 16096. Korisnik je administratorskom naredbom dovršio registraciju nakon `0x80070005`. Puni reboot test još nije opažen; TWS prijava ostaje ručna.

Kratki post-restart audit **17:26–17:31** potvrđuje 3.574 potpuna para, 59/59 zdravih finalnih 5s barova i 34 zagrijana framea, bez odbijenih ili stale parova. Prekid od ranijeg prestanka prikupljanja ostaje u operativnoj bazi; backfill nije zamjena za izgubljene tickove. Ovaj dijagnostički uzorak ne popravlja današnji neuspjeli trening dan.

### Unaprijed rezervirani v6

[Rezervacija v6](evidence/n5-reserved-splits-v6-2026-12-09.json) zapisana je **9.12. u 17:28:54 Zagreb**, prije svih novih podataka. Raniji v5 i njegovi rezultati ostaju netaknuti. Novi prozori počinju nakon završetka ranije rezerviranog holdouta 12.12. u 09:00; 10./11.12. nisu prenamijenjeni u trening. Vikend nije računat kao reprezentativni dnevni FX trening.

| Namjena | Lokalni dnevni prozor (Europe/Zagreb) |
| --- | --- |
| Trening, prvi dan | ponedjeljak **14.12.2026. 09–17** |
| Trening, drugi dan | utorak **15.12.2026. 09–17** |
| Validacija | srijeda **16.12.2026. 09–17** |
| Netaknuti holdout | četvrtak **17.12.2026. 09–17** |

Strojne particije su **trening 14.12. 09:00 → 16.12. 09:00**, **validacija 16.12. 09:00 → 17.12. 09:00**, **holdout 17.12. 09:00 → 18.12. 09:00**, sve Zagreb. JSON koristi UTC. Dnevni prihvat provodi se zasebno u fiksnom 09–17 prozoru. Ostaju isti minimum šest sati/360 quote minuta i 95% zdravih finalnih 5s barova, minimumi labela 100/30/50, 120s buffer, purging prema stvarnom izlazu, troškovi i quality/risk pragovi. Budući label i konačni prihvat još ne postoje.

`TestResults/n5-recovery-20261209/research-v6-100.json` identičan je posljednjoj v5 konfiguraciji; starih 14 opažanja pravila nije mijenjano. Postojeći ModelOps `fx-dataset-review` potvrdio je valjanost novog plana s tom konfiguracijom koristeći isključivo već pregledani dijagnostički uzorak od 8.12. Nije čitao buduće rezervirane podatke niti trenirao model.

**Prije 14.12. u 09:00 treba novo stvarno opažanje brokerskih pravila**, a zatim obnova prije svakog 24-satnog isteka, tako da pokrije sve dane. Današnje staro pravilo vrijedi samo do 9.12. u 22:12 i ne pokriva v6. Recovery zadatak ne obnavlja pravila. Svakog dana provjeriti TWS prijavu i prikupljanje; po završetku 17:00 prihvatiti cijeli fiksni prozor, bez naknadnog izbora povoljnih sati. Ako neki dan zakaže, čuva se neuspjeh umjesto tihe izmjene rezervacije.

**5/5 novih skriptnih testova, 414/414 postojećih offline strategy/order testova**, build bez upozorenja i kratki stvarni audit prolaze. Stvarni Windows task radi, ali puna reboot/absent-process provjera još nije opažena. Nema naloga/modela, promjene odobrenja ili popravka starih podataka. [Dokaz](evidence/n5-recovery-2026-12-09.json). **N3, N5, FX-12 i stvarno paper izvršavanje ostaju otvoreni.**

## Noćna provjera oporavka i pravila — 10.12.2026.

**Kolektor PID 16096 nije prestao raditi.** Windows zadatak u rasponu 9.12. 22:10 → 10.12. 09:00 Zagreb zapisao je **650 provjera**, od toga 570 Healthy i 80 AwaitingFeed. Svaka je pronašla isti postojeći proces; nema novih startova ili duplikata. Zadnji rezultat zadatka je 0, a aktualni feed u 09:16 Healthy. Windows nije ponovno pokretan (zadnji boot 9.12. 01:23), pa **puni reboot/novi S4U proces još nije potvrđen**.

Noćni TWS logout u **23:45** završava potvrđenim feedom u **00:23:20**. Kraći prekid zbog neispravne L1 reference u 06:06 oporavlja se u 06:06:54, a brokerski prekid 06:27 u 06:29:35. Ostale faze oko 22:31, 23:15 i 23:28 ostaju u **22 izvornika coverage faza**. Broj faza nije broj neovisnih incidenata. Zadatak nije ubijao proces dok je čekao TWS/reference.

Postojeći audit cijelog raspona **22:10–09:00** daje **305.510 potpunih parova, 594 uporabljive quote minute, 6.831/7.619 zdravih finalnih 5s barova (89,66%) i 4.983 zagrijana framea**. Za 15s ima 2.333/2.539 finalnih barova i 2.028 zagrijanih frameova. Šest parova potisnuto je coverage pravilima; agregator odbija **64 stale quote događaja (32 para)**. Nema nepotpunih/duplih ili future događaja. Sirovi podaci ostaju sačuvani. Ovo je operativni noćni audit, ne prihvat dnevnog treninga.

Snapshot ima **10.588 datoteka / 611.528 manifest redaka**, uz 611.020 događaja nakon filtriranja granica; svi odabrani hashovi odgovaraju izvorniku. Pregled završava u 09:00, na granici početka stare v5 validacije. Nisu korišteni validacijski/holdout ishodi, nema treninga ili promjene rezervacija.

### Kašnjenja

Logovi imaju 586 tick prozora i 561 storage prozor, bez processing/storage failures. Lokalni pipeline max je **63,36 ms**, monotoni red **1,27 s**, flush **5,26 s**, enqueue-to-durable **11,44 s**: **N3 i dalje ne prolazi**.

Ukupno 64 događaja imaju prijavljenu dob pri primitku iznad dvije sekunde. U prozoru prijavljenom u 06:04 nalazi se 54 takva događaja; najstariji quote, s brokerskim vremenom 06:03:21, primljen je s dobi **4,9438 s**, uz **0,9765 ms lokalnog čekanja i 0,0163 ms pipelinea**. Kašnjenje te kotacije prethodi lokalnom redu; točan uzrok kod izvora/prijenosa nije dokazan. Ostali najstariji primjeri dosežu 2,00–2,43 s, uz manje od 0,2 ms lokalnog čekanja. Pragovi kvalitete nisu mijenjani.

### Obnovljena pravila i nastavak

Ponovno je pregledana [službena IBKR EUR tablica veličina](https://gdcdyn.interactivebrokers.com/en/trading/forexOrderSize.php), a read-only TWS contract/market-rule probe prošao je. [Novo opažanje](evidence/n5-rules-2026-12-10.json) dostupno je od **10.12. 09:16:43 Zagreb**, s valjanošću do **11.12. 09:16:42**. Zasebna konfiguracija `TestResults/n5-morning-20261210/research-v6-100.json` dodaje 15. opažanje; prethodnih 14 i svi drugi parametri ostaju nepromijenjeni.

Stara pravila istekla su **9.12. 22:12:56**, pa pregled nalazi **303.331 noćni par bez tada valjanih pravila**. Današnje opažanje to ne popravlja retroaktivno. Prikupljanje radi neovisno o dopuštenju trgovanja, ali taj noćni skup nije time odobren za izvršni replay. Današnja pravila također ne pokrivaju budući v6: prije **14.12. 09:00** treba novo stvarno opažanje, zatim obnova prije isteka kroz rezervirane dane.

Kolektor, trading način, approvali i rezervacije nisu mijenjani; sva četiri operativna brojila ostaju nula. Snapshot/audit/dataset review, hash provjera, task/guard provjera i read-only rules probe prolaze. Produkcijski kod nije mijenjan pa nije ponavljana regresija; [CI implementacije a39c2a0](https://github.com/dejanakadex/aiTradingBot/actions/runs/48351274128) uspješan je. [Strukturirani dokaz](evidence/n5-morning-2026-12-10.json) čuva rezultate i ograničenja. **N3, N5 i FX-12 ostaju otvoreni.**
