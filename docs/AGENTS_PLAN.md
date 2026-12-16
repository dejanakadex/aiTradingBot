# Plan uputa za aiTradingBot

16.12.2026. · Prijedlog za odobrenje prije K1. Ovaj dokument ne mijenja aktivne upute.

## Odluka o rasporedu

Zadržati jedan kratki [korijenski AGENTS.md](../AGENTS.md). Predložena su još dva lokalna dokumenta samo za područja s različitim pravilima rada. Risk i istraživanje dijele dio koda u `TradingBot.Infrastructure/Services`, pa se lokalne upute ne mogu osloniti samo na ime mape. Za provjere koje prelaze granice projekata već postoje dva [postupka pregleda](CODEX_REVIEWS.md). Njih treba dopuniti primjerima za kripto.

Prema [OpenAI uputama o otkrivanju AGENTS.md](https://developers.openai.com/codex/guides/agents-md/), Codex pri pokretanju čita lanac od korijena do radnog direktorija. Pokretanje iz korijena ne učitava automatski sve podmape. Dublje upute imaju prednost, a zadani ukupni limit projekta je 32 KiB. U korijenu zato treba navesti koju dodatnu datoteku otvoriti prije rada u određenoj mapi, uključujući rad iz korijena. Ne uvoditi `AGENTS.override.md`. Trajne sigurnosne granice ostaju zajedničke.

## Redoslijed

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

**Završetak A1–A5** zahtijeva potvrdu da upute vode do istog sigurnog postupka iz svake početne mape. Ako lokalni dokument samo ponavlja korijen ili postojeći postupak, izostaviti ga. Nakon toga slijedi [plan kripto integracije](CRYPTO_PLAN.md).
