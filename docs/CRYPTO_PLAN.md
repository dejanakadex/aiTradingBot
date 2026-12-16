# Plan K — spot kripto u postojećem aiTradingBotu

17.12.2026. · [Razvojne upute A1–A5](AGENTS_PLAN.md) su uvedene. Implementacija kripta nije započeta. K1 slijedi nakon dogovorenog [završnog presjeka FX-a](FX_PAUSE_2026-12.md). Jutarnji prekid 16.12. isključio je prolaz N5 v6. Ne otvarati njegov završni uzorak radi ugađanja kripto strategija.

**Prvi cilj** je reproducibilan put od javnog BTC/USDC događaja preko signala, rizika i simuliranog izvršenja do zatvorene pozicije i usklađenog salda. Ulaganje 100 USD je simulirani početni kapital. Samo spot, kupnja pa prodaja posjedovanog iznosa, bez poluge. Stvarni nalozi, short, margin i izvedenice izvan su plana. Negativan rezultat i ispravno odbijanje neisplativog signala valjani su ishodi testa.

## Odabir izvora

Prema [istraživanju i stvarnim javnim provjerama](CRYPTO_EXCHANGES_2026-12-16.md), prvi je izbor Binance za razvoj na javnim podacima, uz provjeru dopuštene uporabe. Privatni put uvjetovati pravnom osobom, državom, dostupnošću spot API-ja i demom. Ako Binance nije dostupan, prvi kandidat za regionalni demo je OKX EEA. Ako je cijena izvršenja previsoka, provjeriti Gate EU na više sesija s dovoljno stvarnih trgovanja. Trošak i kvaliteta izvršenja imaju prednost pred preferencijom burze. Nema odluke o financiranju računa.

Za promjenu burze ponoviti provjeru pravila, prikupljanja, troškova i uzorka na podacima te burze. Ne pripisivati ispunjenje naloga jedne burze drugoj. Vanjski signal zahtijeva zaseban vremenski provjeren model dostupnosti obaju izvora.

## Što već postoji i gdje je potrebno proširenje

| Dio | Oslonac u kodu | Potrebna promjena |
|---|---|---|
| Identitet | [InstrumentType](../TradingBot.Domain/Enums/InstrumentType.cs), [InstrumentIdentity](../TradingBot.Domain/Models/InstrumentIdentity.cs), [InstrumentSettings](../TradingBot.Application/Configuration/InstrumentSettings.cs) | Danas STK i CASH. Za kripto odvojiti baznu i kotiranu imovinu te burzu. FX provjera duljine 3+3 ne vrijedi za USDC. |
| Veza | [Registracije](../TradingBot.Infrastructure/ServiceCollectionExtensions.cs), [tick servis](../TradingBot.Infrastructure/Background/TickMarketDataHostedService.cs) | Registracije idu na IbkrBrokerService. Tick servis koristi SingleOrDefault, čeka IIbkrConnectionService i grana po Forex. Samo dodavanje drugog servisa uzrokovalo bi problem pri odabiru. |
| Podaci | [ITickMarketDataService](../TradingBot.Application/Interfaces/ITickMarketDataService.cs), [CanonicalMarketDataEvent](../TradingBot.Application/DTOs/CanonicalMarketDataModels.cs), [MarketDataSession](../TradingBot.Infrastructure/Services/MarketDataSession.cs) | Postoje bid, ask, trade, bar, izvor, redoslijed i dva vremena. Dodati pravila sesije i metapodatke potrebne za kripto. Sačuvati čitljivost starih Parquet datoteka. |
| Strategije | [ShortAggregateSettings](../TradingBot.Application/Configuration/ShortAggregateSettings.cs), FeatureEngine, SignalArbitrationService | Trenutačno zadano 5 i 15 s, podržana i 1 s. Provjeriti koji put pokreće odluke za novu vrstu instrumenta i spriječiti nenamjerno korištenje stock pravila. |
| Rizik i nalozi | PositionSizer, PortfolioRiskService, TradingExecutionGuard, OrderManager, ExitManagementService, BrokerStateReconciliationService | Zadržati odluke, rezervacije i trajno stanje. Dodati raspoloživu imovinu po računu, količinske korake, valutu provizije i ovlasti konkretnog adaptera. |
| Istraživanje | DeterministicReplayService, ReplayTradeSimulator, ModelOps, NumericalModelService | Proširiti postojeći replay pravilima spota i izvorom troškova. Ne preusmjeravati BTC kroz FX CLI niti uvoditi drugi engine. |

## Redoslijed provedbe

Svaka točka ide zasebno uz odobrenje, test, zapis dokaza i commit. Nazivi novih postavki i testova u nastavku su prijedlozi. Prve provjere rade u zasebnom direktoriju s vlastitom bazom i Parquet manifestom.

### K1–K5 · Prvi stvarni podaci bez računa

1. **K1 — Ugovor i konfiguracija.** Dodati CryptoSpot kao novu vrijednost bez renumeriranja. Predloženi identitet `BINANCE:SPOT:BTC:USDC`, izvorni simbol `BTCUSDC`. Uključivanje prikupljanja, istraživanja i dozvole za demo držati odvojeno. Proširiti TradingInstrumentOptionsValidator i registar. Prolaz kad SPY, EUR/USD i BTC/USDC koegzistiraju, a isti par na dvije burze ima dva različita identiteta. Nepoznata kombinacija ne smije pasti na IBKR.
2. **K2 — Odabir adaptera.** Jedan usmjerivač prema instrumentu za tickove i povijest, stanje veze po izvoru, odvojena provjera spremnosti za izvršenje. Ukloniti obvezno čekanje TWS-a na kripto putu. Zadržati službeni IBKR DLL i postojeće postavke. Testirati kripto bez TWS-a te istodobni kvar jedne veze bez utjecaja na drugu. Javni adapter nema ovlast za naloge.
3. **K3 — Pravila tržišta i vrijeme.** Prikupiti status para, minimalne vrijednosti, tick, korak količine, granice market i limit naloga, vremenska ograničenja i izvor tarife. Spremiti kada je pravilo opaženo, otkad vrijedi i kojem okruženju pripada. Otvoreno 24/7 uz održavanje, halts i delisting. Zastarjela pravila blokiraju nove ulaze, prikupljanje ostaje aktivno. Test promjene koraka i prijelaza dana po UTC-u.
4. **K4 — WebSocket i pohrana.** Primati trgovanja i vrh knjige. Za Binance krenuti s vremenski označenim trade i depth događajima, uz REST snapshot i oporavak prema dokumentiranim ID-jevima. Odvojiti ID trgovanja od redoslijeda knjige. Spojiti na MarketDataPipeline, kontrolu kvalitete i Parquet. Testirati duplikat, pogrešan redoslijed, nestanak veze, ponovno učitavanje knjige, puni red i uredno gašenje. Za svaku prazninu zadržati razlog. Zabraniti ulaz na starim cijenama i umjetno popravljanje cijena.
5. **K5 — Povijest i jednaki agregati.** Uvesti provjerenu arhivu transakcija s hashom. Razlikovati ms i µs, sačuvati izvorni ID, raspon, verziju i dostupnost. Ne izmišljati povijesni primitak, bid/ask ili volume. Arhivu bez knjige označiti kao istraživačku. Na istim snimljenim događajima usporediti offline i streaming 5 s, 15 s, 1 min i 5 min, zatvaranje intervala, kašnjenje i zagrijavanje indikatora. Za 5 min koristiti isključivo zatvorene svijeće. Usporediti hashove ili unaprijed definiranu toleranciju.

**Prva odluka nakon K5.** Izmjeriti barem jedan radni dan i vikend, pokrivenost knjige i trgovanja odvojeno, spread, dubinu za 10/25/50 USDC, rupe, starost, vrijeme trajnog zapisa i GB/dan. Prije duljeg snimanja odrediti limit prostora i postupak zaustavljanja bez brisanja rezerviranih podataka. N3 ostaje dug. Kašnjenje provjeriti i pri punom checkpointu.

### K6–K10 · Simulacija računa i provjera strategije

6. **K6 — Novčanik i izvedivost.** Početni saldo je protuvrijednost 100 USD nakon izričitog tečaja i konverzije. Testirati iznose 10/25/50 USDC kao scenarije. Zaokruživati naniže, rezervirati naknade i provjeriti minimalnu prodaju nakon naknade u BTC. Zbroj slobodnog, rezerviranog i utrošenog salda mora odgovarati knjigovodstvu po imovini. Testovi uključuju dvije strategije koje istodobno traže ista sredstva, pad ispod minimuma i ostatak koji nije moguće prodati.
7. **K7 — Cijeli replay.** Na postojećem simulatoru modelirati kupnju na dostupnom asku, prodaju na bidu, raspoloživu dubinu, kašnjenja, djelomično izvršenje, neizvršeni limit, otkazivanje, SL/TP i izlaz u sekundama. Bez dokaza mjesta u redu dodir cijene nije dovoljan za maker izvršenje. Voditi stvarne ili jasno verzionirane pretpostavljene tarife. Dvaput izvesti isti ulaz u izoliranim bazama. Usporediti signale, izvršenja, razloge izlaza, neto rezultat i saldo.
8. **K8 — Signali i vremenski okviri.** Prvo zadržati jedan već postojeći primjenjiv obrazac kao polazište. Usporediti kratke okidače s kontekstom 1 i 5 min. Tek potom zasebno dodati proboj uz povećan promet ili neravnotežu knjige. Sačuvati više strategija i instrumenata uz zajedničku arbitražu. Dokazati isto vrijeme dostupnosti značajki u replayu i prikupljanju. Model se ne trenira na nezatvorenim barovima ili budućim ishodima.
9. **K9 — Neovisna evaluacija.** Prije pregleda ishoda zamrznuti kripto plan s vremenskim granicama, bufferom za najdulji život naloga, minimalnim brojem valjanih ishoda i pragovima kvalitete. Izbaciti labele čiji stvarni izlaz prelazi granicu. Odvojiti radne dane, vikend i volatilnost. Mjeriti neto očekivanje, broj trgovanja, pad kapitala, neizvršenja i stres naknada, klizanja i latencije. Usporediti s neulaskom. Završni uzorak otvoriti jednom tek nakon zamrzavanja izbora. ML.NET/LightGBM tek uz dovoljno kvalitetnih primjera.
10. **K10 — Shadow i Blazor.** Prikazati izvor i okruženje, starost i rupe, zadnje pravilo, saldo, naknade, signal i razlog odbijanja. Svaku odluku bez naloga usporediti s offline ponavljanjem. Izvršiti lokalni pozitivan scenarij uz sintetički signal i negativan na preskupom tržištu. Sintetički signal nikad ne prelazi u vanjski adapter.

### K11–K13 · Izvršenje samo u odvojenom testnom okruženju

11. **K11 — Jedan demo adapter.** Nakon provjere zemlje, dozvola, uvjeta, naknade i API-ja odabrati jedno testno okruženje. Privatni ključ izvan repozitorija, samo demo s minimalnim pravima i bez isplate. Poseban identitet računa, dozvoljene adrese i obvezne demo oznake. Bez automatskog prijelaza na produkciju. Testovi moraju blokirati pogrešnu okolinu, ključ, adresu ili zaglavlje prije slanja.
12. **K12 — Životni ciklus i usklađivanje.** Proširiti postojeći OrderManager trajnom namjerom naloga, stabilnim klijentskim ID-jem i deduplikacijom po burzi, računu i izvršenju. Timeout nakon slanja zahtijeva provjeru naloga, izvršenja i salda prije ponavljanja. Zaštititi samo neto ispunjenu količinu. Provjeriti podršku za izvorni OCO ili odgovarajuću zaštitu, utrku izlaza i timera, prekid privatnog toka, pad procesa i reset testneta. Bez potvrđene zaštite ili konzistentnog stanja blokirati nove ulaze. Prvo dokazati na lažnom brokeru.
13. **K13 — Posebno odobren demo pokus i zaključak.** Prije slanja potvrditi identitet demo okruženja i ograničenje na simuliranih 100 USD i kad burza daje veći testni saldo. Dokazati jedan ulaz, izvršenje, zaštitu, izlaz i usklađivanje bez duplikata ili zaostalih naloga. Ako nema odobrenog demo pristupa, zadržati lokalni rezultat i označiti vanjsku provjeru neizvedenom. Odvojeno ocijeniti tehničku ispravnost, kvalitetu podataka i ekonomsku izvedivost. Zasebna odluka za bilo kakav budući live rad.

## Regresije i dokaz

- K1–K5 uključuju postojeće TradingSettingsTests, ForexInstrumentConfigurationTests, StockCompatibilityBaselineTests, TickMarketDataTests, MarketDataSubscriptionHostedServiceTests, ParquetMarketDatasetStoreTests i ShortAggregateTests.
- K6–K10 uključuju PortfolioRiskServiceTests, SignalArbitrationServiceTests, ReplayTradeSimulatorTests, ResearchEvaluationCalculatorTests i provjeru sa `./scripts/verify-review-checks.ps1 -Scope Strategy`.
- K11–K13 uključuju TradingExecutionGuardTests, PaperFlowEndToEndTests, ForexPaperLifecycleTests, BrokerStateReconciliationTests i `./scripts/verify-review-checks.ps1 -Scope Orders`. Postojeći testovi ne dokazuju kripto integraciju. Dodati slučajeve svake točke i punu regresiju `dotnet test TradingBot.sln -c Release` prije prijelaza u vanjski demo.
- U svakom izvještaju zapisati verziju, izvor, stvarno provedene testove i ograničenja. Lokalna simulacija, javne kotacije, shadow odluke i vanjska demo izvršenja su četiri odvojena dokaza.
