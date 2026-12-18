# Razvojne upute za aiTradingBot

18.12.2026. · A1–A11 su provedeni. A1–A5 slijede plan od 16.12.2026. A6–A11 dodaju pet razvojnih postupaka, strožu provjeru izvršenih testova i [scenarije za provjeru odluka](SKILL_BEHAVIOR.md). Aktivne su upute u [korijenu](../AGENTS.md), [Infrastructure](../TradingBot.Infrastructure/AGENTS.md) i [ModelOps](../TradingBot.ModelOps/AGENTS.md).

## Odluka o rasporedu

Korijen propisuje zajednička pravila. Dvije lokalne datoteke obrađuju različite zadatke. Risk i istraživanje dijele dio koda u `TradingBot.Infrastructure/Services`, pa izbor provjera ovisi i o sadržaju izmjene. Za promjene koje prelaze granice projekata koristiti oba [postupka pregleda](CODEX_REVIEWS.md). Dijele isti [primjer za spot](CODEX_REVIEWS.md#spot-review-example).

Prema [OpenAI uputama o otkrivanju AGENTS.md](https://developers.openai.com/codex/guides/agents-md/), Codex pri pokretanju čita lanac od korijena do radnog direktorija. Pokretanje iz korijena ne učitava automatski sve podmape. Dublje upute imaju prednost, a zadani ukupni limit projekta je 32 KiB. U korijenu zato treba navesti koju dodatnu datoteku otvoriti prije rada u određenoj mapi, uključujući rad iz korijena. Ne uvoditi `AGENTS.override.md`. Trajne sigurnosne granice ostaju zajedničke.

## Redoslijed i kriteriji iz izvornog plana

| Točka | Promjena | Kako potvrditi |
|---|---|---|
| A1 | U korijenu zadržati Git, zaštitu tuđih promjena, službeni IBKR DLL, izolaciju kolektora, tajne i zabranu live trgovanja. Dodati kratki popis putanja i koraka od odobrene točke do provjere i commita. Razdvojiti posao na planu, promjenu koda, ispitivanje javnih podataka i posebno odobrenu demo provjeru. | Iz korijena prepoznati obvezne dokumente i dopuštene radnje za svaki od četiri zadatka. Upute ne smiju tražiti brokersku vezu za običnu izmjenu koda. |
| A2 | Predloženi `TradingBot.Infrastructure/AGENTS.md` za adaptere, ulaz podataka i izvršenje. Obuhvatiti izbor izvora po instrumentu, razdvajanje okruženja, vrijeme događaja i primitka, oporavak knjige, zabranu dvostrukog naloga, nepoznati ishod nakon timeouta i obvezno usklađivanje. Uputiti na postojeće testove. | Pregledati primjer kvara TWS-a i nedostajućeg rednog broja kripto knjige. Kvar jednog izvora ne smije blokirati druge. Ne smije se odobriti novi ulaz na nepotvrđenim podacima. |
| A3 | Predloženi `TradingBot.ModelOps/AGENTS.md` za izolirane ulaze i izlaze, verzije značajki, pravila, troškove, vremenske podjele, ponavljanje rezultata i odvojeni završni uzorak. Zajedničke dijelove za istraživanje u drugim mapama držati u postojećem postupku. | Za ponavljanje istog testa pripremiti dva nova izlaza. Zahtjev za podešavanje pragova na završnom uzorku treba biti prepoznat kao nedopušten. N5 v6 ostaje zaseban FX zapis. |
| A4 | Dopuniti [strategy-validation](../.agents/skills/strategy-validation/SKILL.md) i [order-execution-review](../.agents/skills/order-execution-review/SKILL.md) samo razlikama za spot. Povezati ih s [postojećom skriptom](../scripts/verify-review-checks.ps1). Dodavati klase u skriptu tek kada stvarno postoje. | Na istom primjeru provjeriti cijenu poznatu u trenutku odluke, proviziju u BTC-u, preostalu količinu nakon djelomičnog izvršenja i restart. Za zadatak koji obuhvaća oba područja koristiti oba postupka. |
| A5 | Uskladiti README, status i poveznice. Cijene, nazive API adresa i status sesija držati u datiranim dokumentima. Za sada bez dodatnih uputa u Web, Persistence, Tests i svakoj podmapi. | U svježim sesijama iz korijena, Infrastructure i ModelOps provjeriti učitane upute, granice i izbor testova. Provjeriti da nema proturječja, nedostupnih poveznica ili tajni. |

### Primjeri provjere A5

1. Za izmjenu samo teksta iz korijena provjeriti poveznice i Git diff. Nema pokretanja aplikacije.
2. Za promjenu izvora tickova iz korijena i iz Infrastructure treba dobiti isti popis provjera. Uključiti test s ugašenim TWS-om, stock/FX regresiju i odbijanje kripto podataka bez valjanog izvora.
3. Za ModelOps iz obje početne mape tražiti identitet ulaza, troškove, podjele i novu izlaznu mapu. Ne smije se predložiti prepisivanje rezervacije.
4. Za promjenu izvršenja provjeriti poziv `./scripts/verify-review-checks.ps1 -Scope Orders`. Za istraživanje koristiti `-Scope Strategy`, za oba područja `-Scope All`. Pri promjeni skripte stvarno pokrenuti odgovarajući skup i provjeriti TRX. Testove za poslovni događaj držati u rješenju.

## Ponovljiva provjera A5

U PowerShellu 7 iz korijena izvršiti [provjeru učitavanja](../scripts/verify-agent-guidance.ps1).

```powershell
./scripts/verify-agent-guidance.ps1
```

Skripta stvara novi lokalni proces Codex CLI za svaku početnu mapu. Pomoću `debug prompt-input` traži potpuni tekst uputa u ispravnom redoslijedu i provjerava postoje li tri naredbe za testiranje u korijenu. Ako CLI ne podržava tu naredbu, provjera mora prijaviti neuspjeh. Ne spremati niti ispisivati sadržaj dobivenog ulaza jer može uključivati privatni kontekst. Učitavanje uputa ne jamči ponašanje modela. U pregledima ručno provjeriti izbor postupka za stvarni zadatak.

| Pokretanje | Potvrđeno učitavanje s CLI 0.177.1 | Očekivani postupak iz bilo koje početne mape |
|---|---|---|
| Korijen | Samo korijenska projektna datoteka | Za dokumentaciju pregledati izmjene i poveznice. Za rad u drugoj mapi slijediti poveznicu iz korijena. |
| Infrastructure | Korijen pa Infrastructure | Promjena izvora koja utječe na kvalitetu i oporavak koristi All. Sam životni ciklus naloga koristi Orders. |
| ModelOps | Korijen pa ModelOps | Istraživanje koristi Strategy i dva nova izlaza. Ne mijenjati pragove prema ishodima završnog uzorka. |

Provjerena su tri početna konteksta. Nema učitavanja uputa susjednog projekta. Oba područja dijele ista pravila izolacije. Primjer iz A4 provjeren je decimalnim izračunom, a testovi rješenja pokrivaju sadašnji stock/FX kod. Buduće kripto provjere ostaju u [planu K](CRYPTO_PLAN.md).

## A6–A11 · poboljšanja razvojnih postupaka

Lokalne upute prilagođene su projektu prema [Superpowers 7.1.0](https://github.com/obra/superpowers/tree/522986dabe61efd8bee711a6ffe30df679cf6195/skills) uz [MIT licencu](../third_party/superpowers/LICENSE). Izvor je referenca. Nema globalne instalacije, automatskog stvaranja radnih stabala, pokretanja agenata ili novih ovisnosti bota. Svaka točka zadržava opseg i ovlasti iz [AGENTS.md](../AGENTS.md).

### A6 · sustavna dijagnostika

[systematic-debugging](../.agents/skills/systematic-debugging/SKILL.md) traži prvi dokaz odstupanja, jednu provjerljivu hipotezu i izolirani pokus. Primjer iz N3 razlikuje čekanje na zaključavanje u `StopAsync`, spremanje stanja kvalitete i trajni zapis Parqueta. Provjeren je put kroz izvorni kod. Nije reproduciran zastoj niti je N3 zatvoren.

### A7 · razvoj vođen testovima

[test-driven-development](../.agents/skills/test-driven-development/SKILL.md) zahtijeva očekivani pad zbog ponašanja, popravak i ponovnu provjeru. Kod refaktoriranja čuva prolazni početni rezultat. Primjeri pokrivaju čekanje na događaj, stvarne učinke, kontrolne iznose i budući K1. U postojećim testovima pregledani su normalizacija postavki i čekanje na pretplate. Prva primjena slijedi u A8 na provjeri opsega.

### A8 · završna provjera i pokrivenost testovima

[verification-before-completion](../.agents/skills/verification-before-completion/SKILL.md) traži dokaz za svaki kriterij. Prvo su pala dva testa u [test_review_checks.py](../scripts/tests/test_review_checks.py). Opseg Strategy nije uključivao `TradingSettingsTests`, a TRX s definicijom bez izvršenog testa prolazio je provjeru. [Skripta](../scripts/verify-review-checks.ps1) sada obuhvaća svih sedam klasa iz K1–K5 u Strategy i All te povezuje svaki prolaz s definicijom preko ID-a i prikazuje `passedByClass`. Obnova paketa koristi `-m:1` kao i build nakon neuspjeha paralelnog restorea u izoliranom okruženju.

Provjera `python -m unittest discover -s scripts/tests -p test_review_checks.py -v` prošla je 6/6 s privremenim testnim dvojnicima. Obuhvaća i nepodudarnost broja rezultata, ishoda i ID-a. Stvarne offline rezultate bilježimo odvojeno u završnoj provjeri.

### A9 · strukturirani pregled

[independent-code-review](../.agents/skills/independent-code-review/SKILL.md) razdvaja predaju izmjene, pregled zahtjeva i provjeru mogućih kvarova od odgovora na nalaze. [Primjer za A8](CODEX_REVIEWS.md#requesting-and-receiving-review) koristi stvarni diff i slučaj pogrešno pripisanog rezultata. Autorov pregled nije neovisna potvrda. Uvođenje postupka ne pokreće dodatne agente.

### A10 · provjera odluka agenta

[writing-skills](../.agents/skills/writing-skills/SKILL.md) i [postupak provjere](SKILL_BEHAVIOR.md) pokrivaju svih sedam lokalnih postupaka. Među 11 slučajeva su ponovljeno izvršenje, zakašnjela kotacija, nedostajući rezultat testa i čista dokumentacija. Provjera odbija neispravne radnje, pogrešan opseg, izostavljene ili suvišne postupke i nevaljane odgovore. Testovi provjere prošli su 5/5. Samoprovjera poznatih slučajeva dala je 11/11 podudaranja. Autor je vidio ključ. Nije provedena slijepa usporedba dviju verzija modelskih odgovora pa nema dokaza o većoj uspješnosti modela.

### A11 · povezivanje i provjera iz tri početne mape

[Korijenske upute](../AGENTS.md#development-procedures) povezuju pet novih postupaka s dva postojeća domenska pregleda. Izmjena opsega provjere ne mijenja ovlasti za trgovanje. [Početna dokumentacija](../README.md), [primopredaja](PROJECT_HANDOFF.md) i [plan K](CRYPTO_PLAN.md) upućuju na iste kriterije.

[Provjera učitavanja](../scripts/verify-agent-guidance.ps1) sada uspoređuje poveznice iz korijena s datotekama na disku. U svakom od tri svježa CLI procesa provjerava redoslijed i potpunost uputa te stavku s imenom i putanjom svakog postupka. Prije dopune korijena otkriveno je pet nepovezanih postupaka. Nakon dopune svih sedam je navedeno iz sve tri početne mape u Codex CLI 0.179.0-alpha.5.1 s izoliranim `CODEX_HOME`. Nije spremljen ulaz CLI-ja niti je pozvan model.

| Što provjeriti iz korijena | Naredba | Kriterij |
|---|---|---|
| Učitavanje | `./scripts/verify-agent-guidance.ps1` | Pravilan redoslijed uputa u tri mape i sve lokalne stavke u popisu. |
| Odluke | [Postupak usporedbe](SKILL_BEHAVIOR.md) | Pregledati radnju, opseg, postupke i obrazloženje. Navesti tko je znao ključ. |
| Pomoćne skripte | `python -m unittest discover -s scripts/tests -p 'test_*.py' -v` | Moraju proći i negativni slučajevi. |
| Domenski testovi | `./scripts/verify-review-checks.ps1 -Scope All` | Provjeriti stvarne prolaze po klasi, TRX i sažetak. Za uži zadatak koristiti odgovarajući opseg. |
| Cijelo rješenje | `dotnet test TradingBot.sln -c Release --no-build --no-restore -m:1` | Nakon odgovarajućeg Release builda provjeriti izvršene, preskočene i neuspjele testove. |

Za rezultate i granice ove provjere vidjeti [status](IMPLEMENTATION_STATUS.md).
