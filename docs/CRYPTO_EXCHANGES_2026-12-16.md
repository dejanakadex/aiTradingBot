# BTC/USDC za mali spot račun

Istraživanje 16.12.2026. Pretpostavka je osobni račun rezidenta Hrvatske, početni kapital u protuvrijednosti 100 USD, bez kredita, izvedenica ili shorta. Druga rezidentnost mijenja provjeru dostupnosti. Aktualna faza ne zahtijeva uplatu ni API ključ.

## Izbor za prvi pokus

1. **Binance Spot za prvi izvor javnih podataka i povijesni razvoj.** Preferencija korisnika, dostupna arhiva trgovanja sa SHA-256, uspješan prijam BTCUSDC preko WebSocketa i javni podaci Spot Testneta. Podatke označiti Binance izvorom. Ne graditi pretpostavku da je korisnikov privatni račun odobren za izvršenje.
2. **OKX EEA za prvi regionalni demo ako Binance nije dostupan za račun.** Provjeren je javni demo kanal. Prije pripreme privatnog demo adaptera treba potvrditi dostupnost demo API-ja za taj račun i ponoviti istraživanje na podacima OKX-a. Za usporedbu s USDC razmotriti i BTC/EUR ako korisnik već ima eure. OKX ima skup početni taker scenarij, pa uspješan demo ne znači da je kratka strategija ekonomski održiva.
3. **Gate EU kao alternativa za troškove**, uz poseban uvjet dostatne aktivnosti. **Bybit EU kao rezerva** dok se ne potvrdi tarifa. Ne implementirati četiri adaptera. Prvo jedan javni adapter, zatim najviše jedan dodatni ako to opravdava dostupnost ili test.

### Regionalno pravo pristupa

U [ESMA registru](https://www.esma.europa.eu/esmas-activities/digital-finance-and-innovation/markets-crypto-assets-regulation-mica) provjeren je [CSV ovlaštenih pružatelja](https://www.esma.europa.eu/sites/default/files/2024-12/CASPS.csv). U dohvaćenih 430 zapisa s najnovijim ažuriranjem 10.12.2026. polje za države uključuje HR za OKX Europe Limited, Gate Technology Limited i Bybit EU GmbH. Niz `Binance` nije nađen. To nije konačan dokaz o svim pravnim osobama ili statusu pojedinog računa. [Binanceova obavijest za EU](https://www.binance.com/en/blog/regulation/4457979419755346760) od 24.6. opisuje povlačenje grčke prijave. Prije privatne integracije utvrditi ugovornu pravnu osobu, aktualno ovlaštenje za uslugu i državu, ograničenja računa i pravo na automatizirani spot API. Javni pristup kotacijama to ne potvrđuje.

[Gate EU navodi Hrvatsku](https://www.gate.com/en-eu/legal/licenses). Bitvavo B.V. ima HR u registru i [povoljnih 0,05 % na tržištima USDC](https://bitvavo.com/en/fees), ali Hrvatska nije na [popisu podržanih država za registraciju](https://support.bitvavo.com/hc/en-us/articles/4405238046993-In-which-countries-can-I-use-Bitvavo). Zato ga ne predlažem za prvi račun. Zbog [ograničenja Binancea za EGP](https://www.binance.com/en/support/announcement/detail/bcaa1f68d6a6450099056ff694ad6c46) ne uzimati USDT kao zadani izbor.

Za svaki izvor prije trajne pohrane potvrditi uvjete lokalne uporabe, povijesnog istraživanja i treniranja. Nema redistribucije. Posebno provjeriti [Bybit EU API uvjete](https://www.bybit.eu/common-static/compliance/legal/EU/337f9f440d436df646657e80efb7771f.pdf), uključujući ograničenja nadzora i usporednog testiranja servisa u čl. 6.6. U nastavku su opažanja tržišnih cijena za model troškova. Nema ocjene brzine ili pouzdanosti API servisa.

## Računica za 100 USD

Naknade su objavljeni scenariji za početnu razinu bez tokena za popust. Maker dodaje likvidnost, taker je uzima. Limit nalog koji odmah pogodi suprotnu stranu može biti taker. Usporedba uzima dvije taker transakcije po približno 50 USDC. Iznos izloženosti je primjer za simulaciju, a ostatak kapitala ostaje slobodan.

| Burza i izvor | Maker / taker po strani | Približna provizija za kupnju i prodaju po 50 USDC | Uvjet |
|---|---:|---:|---|
| [Binance](https://www.binance.com/en/fee/trading) | 0,10 % / 0,095 % za USDC | 0,095 USDC | Paralelno računati standardnih 0,10 % po strani. Provjeriti primjenjivost tarife i pristup. |
| [Gate EU](https://www.gate.com/en-eu/fee) | 0,10 % / 0,10 % | 0,10 USDC | Javni opis para vraća fee 0.2. [API dokumentacija](https://www.gate.com/en-eu/docs/developers/apiv4/) to polje označava zastarjelim. Tražiti stvarnu tarifu. |
| [Bybit EU](https://www.bybit.eu/en-EU/help-center/article/Trading-Fee-Structure) | jedinstveno 0,25 % za VIP 0 ispod 10.000 EUR prometa | 0,25 USDC | Obavijest o novoj tarifi razlikuje se od [tablice s 0,10 %](https://www.bybit.eu/en-EU/fee/spot). Koristiti skuplji scenarij dok račun ne potvrdi tarifu. |
| [OKX EEA](https://www.okx.com/en-eu/help/what-are-the-new-trading-fees-for-eea-users) | 0,20 % / 0,35 % | 0,35 USDC | Obični račun bez X-Perps. Ne pretpostaviti nižu tarifu s druge tablice. |

Na 50 USDC bruto pomak od 0,10 % iznosi samo 0,05 USDC. Ni najniža promatrana dvostruka taker naknada ne stane u taj pomak. Pri ulazu i izlazu s 0,10 % provizije i ukupno 0,05 % za spread i klizanje, približan prag je 0,25 % odnosno 0,125 USDC. To nije predviđeni pomak. U replayu koristiti stvarnu cijenu i naknadu svakog izvršenja. Ako se kupuje na ask i prodaje na bid, spread je već uključen.

100 USD, 100 USDC i 100 EUR nisu isti saldo. Model mora uračunati konverziju, eventualni trošak uplate i izlaza iz valute, odstupanje USDC/USD, rezervacije kapitala, raspoloživu neto količinu BTC nakon naknade i ostatak ispod minimuma prodaje. Minimalan iznos naloga sam po sebi ne dokazuje izvedivost ni profitabilnost.

## Provjereno javnim čitanjem, bez korisničkog računa

Javni REST odgovori za BTC/USDC. Ovo su snimke za planiranje. U radu treba čitati aktualna pravila po okruženju i strani naloga, uključujući zasebne market filtre.

| Ugovor | Minimalna količina BTC | Korak BTC | Korak cijene USDC | Dodatni minimum vrijednosti |
|---|---:|---:|---:|---|
| [Binance BTCUSDC](https://api.binance.com/api/v3/exchangeInfo?symbol=BTCUSDC) | 0,00001 | 0,00001 | 0,01 | 5 USDC |
| [Gate EU BTC_USDC](https://api.gateeu.com/api/v4/spot/currency_pairs/BTC_USDC) | 0,000001 | 0,000001 | 0,01 | 1 USDC |
| [Bybit EU BTCUSDC](https://api.bybit.eu/v5/market/instruments-info?category=spot&symbol=BTCUSDC) | 0,000001 | 0,000001 | 0,1 | 1 USDC |
| [OKX EEA BTC-USDC](https://eea.okx.com/api/v5/public/instruments?instType=SPOT&instId=BTC-USDC) | 0,00001 | 0,00000001 | 0,1 | Dodatni minimum u USDC nije potvrđen |

Primjer provjere količine za Binance uz hipotetsku cijenu 44.000 USDC i budžet naloga 50 USDC. Zaokruživanje naniže daje 0,00113 BTC, odnosno 49,72 USDC. Nakon hipotetske kupovne provizije od 0,10 % u BTC ostaje 0,00112887 BTC. Prodaja uz isti korak može obuhvatiti 0,00112 BTC i ostaviti 0,00000887 BTC. Preostali BTC treba voditi u saldu, a pokušaj prodaje bruto količine odbiti. Ovaj primjer vrijedi samo za navedene pretpostavke.

### Povijesni uzorak

Za BTC/USDC od 15.12.2026. 12:00 do 13:00 UTC, bez desne granice, sve četiri burze vratile su svih 60 različitih minuta. Broj minuta s pozitivnim prometom u valuti kotacije bio je [Binance 60](https://api.binance.com/api/v3/klines?symbol=BTCUSDC&interval=1m&startTime=1797336000000&endTime=1797339599999&limit=60), [OKX EEA 60](https://eea.okx.com/api/v5/market/history-candles?instId=BTC-USDC&bar=1m&after=1797339600000&before=1797335999999&limit=100), [Bybit EU 53](https://api.bybit.eu/v5/market/kline?category=spot&symbol=BTCUSDC&interval=1&start=1797336000000&end=1797339599999&limit=60) i [Gate EU 10](https://api.gateeu.com/api/v4/spot/candlesticks?currency_pair=BTC_USDC&interval=1m&from=1797336000&to=1797339599). Gate EU vratio je [28 trgovanja](https://api.gateeu.com/api/v4/spot/trades?currency_pair=BTC_USDC&from=1797336000&to=1797339599&limit=1000). Razlikovati minutu bez trgovanja, nestali podatak i valjanu nepromijenjenu kotaciju. Jedan sat nije reprezentativan uzorak.

U memoriji je provjeren [Binance BTCUSDC spot ZIP za 14.12.](https://data.binance.vision/data/spot/daily/trades/BTCUSDC/BTCUSDC-trades-2026-12-14.zip). Sadrži 364.059 redaka trgovanja, prvi ID 450500497, zadnji 450864555. SHA-256 odgovara [objavljenom zbroju](https://data.binance.vision/data/spot/daily/trades/BTCUSDC/BTCUSDC-trades-2026-12-14.zip.CHECKSUM) `2e7144b7e17861641cd691758237dde838bdc984e19c8a24e95510b1c4451386`. [Format spot arhive](https://github.com/binance/binance-public-data) od 1.1.2025. koristi mikrosekunde. Ne sadrži u tom ZIP-u tadašnji bid/ask, položaj naloga u redu ili lokalno vrijeme primitka. Dovoljno za početne uzorke cijena i volumena. Nema dokaza cijene izvršenja.

### Kratko opažanje tržišnog spreada

16.12.2026. od 22:20:15,337 UTC promatrano je 60 sekundi javnih kotacija BTC/USDC. Za svaku potpunu poruku s pozitivnim bidom i višim askom izračun je `10.000 × (ask − bid) / srednja cijena`. Medijan i p95 uzimaju rang zaokružen naviše po porukama. Jedan bazni bod iznosi 0,01 %. Uzorci su ponderirani promjenama, ne vremenom. Kanali imaju različite učestalosti, OKX šalje pet razina. Za stvarnu usporedbu na odabranoj burzi uzorkovati knjigu u trenucima odluke i računati cijenu za cijeli iznos.

| Burza | Javni kanal | Medijan u baznim bodovima | p95 |
|---|---|---:|---:|
| Binance | [btcusdc@bookTicker](https://developers.binance.com/docs/binance-spot-api-docs/web-socket-streams) | 0,0023 | 0,5415 |
| Gate EU | [spot.book_ticker](https://www.gate.com/en-eu/docs/developers/apiv4/ws/en/) | 4,4068 | 7,4080 |
| Bybit EU | [orderbook.1.BTCUSDC](https://www.bybit.eu/en-EU/learn/bybit-guide/what-is-api-trading-and-how-to-set-it-up-on-bybit-eu) | 0,1820 | 1,6837 |
| OKX EEA | [books5](https://my.okx.com/docs-v5/en/) | 0,0227 | 0,0228 |

Sačuvani su samo sažeci. Nema reprodukcije tih 60 sekundi, zaključka o dugoročnoj likvidnosti niti mjerenja realiziranog klizanja. U primljenom Binance bookTickeru nije bilo vremena događaja. Za istraživanje birati vremenski označene poruke, bez izmišljanja izvornog vremena.

### Granice pokusa

- [Binance Spot Testnet](https://github.com/binance/binance-spot-api-docs/blob/master/testnet/general-info.md) ima virtualne salde i povremene resete. [Javna provjera](https://testnet.binance.vision/api/v3/exchangeInfo?symbol=BTCUSDC) vratila je BTCUSDC u stanju TRADING. Privatna dostupnost za korisnika nije provjerena.
- Za [OKX EEA Demo](https://my.okx.com/docs-v5/en/) javni WebSocket `wss://wseeapap.okx.com/ws/v5/public` vratio je BTC-USDC knjigu. Prvi REST pokušaj vratio je HTTP 403, ponovljeni s korisničkim agentom i `x-simulated-trading: 1` vratio je kod 0. Uzrok 403 nije utvrđen. Demo korak cijene 1 razlikuje se od javnog tržišnog 0,1. REST dijeli domenu s produkcijom, pa zahtijevati isključivo demo ključ i obvezno zaglavlje bez automatskog ponavljanja u produkciji. Provjeriti [valutu namire tradeQuoteCcy](https://www.okx.com/en-eu/help/okx-is-consolidating-usd-and-usdc-spot-order-books-effective-september-30-2026) za konkretan račun.
- Bybit EU javni opisi BTCUSDC dostupni su i na demo i na testnet adresi. Za Gate EU nije potvrđen zaseban spot demo s privatnim API-jem. Nisu korišteni korisnički računi, privatni ključevi ili nalozi. Nije izvršena uplata. Niti jedan demo nije dokaz stvarnog izvršenja.

Sljedeći koraci su u [planu uputa](AGENTS_PLAN.md) i [planu integracije](CRYPTO_PLAN.md).
