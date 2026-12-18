# Preuzimanje projekta aiTradingBot

Presjek 18.12.2026. po Zagrebu. Zadnja operativna odluka je [pauza EUR/USD](FX_PAUSE_2026-12.md) u commitu `1cc3c43`. [Razvojne upute A1–A11](AGENTS_PLAN.md) su završene. Provjera izvršenih testova obuhvaća svih sedam postojećih regresijskih klasa za K1–K5. Za novi kod dodati zasebne testove. **Sljedeća planirana točka je K1, ugovor i konfiguracija za spot kripto.** Implementacija kripta još nije započeta. Ako postoji noviji [status](IMPLEMENTATION_STATUS.md) ili drugačiji korisnikov zahtjev, prvo usporediti s aktualnim kodom.

## Prvi koraci bez pokretanja bota

1. Provjeriti `git status --short --branch`, `git log -3 --oneline` i `git worktree list`. Zajednička grana je `trading-bot-v2` u `C:\PrivateGit\aiTradingBot`. Codex je radio u odvojenom checkoutu `C:\Users\Dorinet\.codex\worktrees\dd5e\aiTradingBot` s odvojenim HEAD-om. Sačuvati tuđe izmjene. Pri integraciji koristiti samo čisti fast-forward. Lokalni commit ne znači da je GitHub ažuran.
2. Slijediti [AGENTS.md](../AGENTS.md), [README](../README.md), [plan](V2_PLAN.md) i [pregled](PROJECT_REVIEW.md). Za rad preko granica projekata pročitati [Infrastructure](../TradingBot.Infrastructure/AGENTS.md) i [ModelOps](../TradingBot.ModelOps/AGENTS.md). Raditi jednu odobrenu točku, provjeriti je, ažurirati status i napraviti zaseban commit.
3. Iz korijena koristiti [.NET 10](../global.json), [službeni IBKR DLL](../third_party/ibkr/10.49.02/README.md) i [offline provjere](CODEX_REVIEWS.md). Na ovom računalu korišten je SDK 10.0.405. Pokretanje Web projekta pokreće i pozadinske servise. Kolektor, TWS, API ključevi i korisničke baze nisu potrebni za offline testove. Nakon čišćenja builda izostaviti `-SkipBuild`.

```powershell
dotnet restore TradingBot.sln
dotnet build TradingBot.sln -c Release --no-restore
dotnet test TradingBot.sln -c Release --no-build --no-restore
```

## Kako je sustav povezan

| Područje | Odakle početi |
| --- | --- |
| Web i sastavljanje servisa | [Blazor host](../TradingBot.Web/Program.cs), [registracije](../TradingBot.Infrastructure/ServiceCollectionExtensions.cs), [operativno stanje EF Core i SQLite](../TradingBot.Persistence/TradingBotDbContext.cs) |
| Identitet i konfiguracija, K1 | [InstrumentType](../TradingBot.Domain/Enums/InstrumentType.cs), [TradingSettings.GetValidationErrors](../TradingBot.Application/Configuration/TradingSettings.cs), [validator](../TradingBot.Infrastructure/Options/TradingInstrumentOptionsValidator.cs), [registar](../TradingBot.Infrastructure/Services/InstrumentRegistryService.cs) |
| Ulaz i pohrana | [Tick pretplata](../TradingBot.Infrastructure/Background/TickMarketDataHostedService.cs), [obrada](../TradingBot.Infrastructure/Services/MarketDataPipeline.cs), [kvaliteta](../TradingBot.Infrastructure/Services/MarketDataQualityService.cs), [Parquet](../TradingBot.Infrastructure/Services/ParquetMarketDatasetStore.cs) |
| Strategije i rizik | [Uzorci](../TradingBot.Infrastructure/Services/PatternDetector.cs), [strategije](../TradingBot.Infrastructure/Services/StrategyEngine.cs), [odabir signala](../TradingBot.Infrastructure/Services/SignalArbitrationService.cs), [rizik](../TradingBot.Infrastructure/Services/RiskEngine.cs), [nalozi](../TradingBot.Infrastructure/Services/OrderManager.cs) |
| Reprodukcija i modeli | [ModelOps CLI](../TradingBot.ModelOps/ModelOpsProgram.cs), [deterministički replay](../TradingBot.Infrastructure/Services/DeterministicReplayService.cs), [N4 simulacija](N4_TRADE_LIFECYCLE.md), postojeći ML.NET i LightGBM |

**K1** prema [planu K](CRYPTO_PLAN.md) dodaje novi tip bez promjene postojećih vrijednosti. Provjeriti da SPY, EUR/USD i BTC/USDC koegzistiraju, da identitet uključuje burzu i da nepoznati instrument neće završiti na IBKR-u. Dozvole za prikupljanje, istraživanje i demo ostaju odvojene. Prvi planirani izvor je javni Binance, a 100 USD je simulirani iznos. Ne uvoditi ključeve ili stvarne naloge. Zadržati dionice, ETF i FX te zajednički risk i životni ciklus naloga.

## Ako se vraćamo na FX

- [N5 v6](N5_DATASET_READINESS.md) završio je bez prolaza. Dva dana treninga prošla su dnevne kriterije, validacija 16.12. imala je 93,23 % umjesto potrebnih 95 %. Završni uzorak ostaviti zatvoren. Nema nove rezervacije ni odobrenog modela iz ovog kruga. Sačuvati prekide, originalna vremena, pravila i podjele.
- U [N6](N6_FEASIBILITY.md) devet signala odbijeno je s 500 simuliranih USD i polugom 1×. Minimum od 20.000 EUR bio je količina u zabilježenom profilu naloga. FX traži uzorke na 5 s, s najmanje 26 uzastopnih barova. Nema dokaza profitabilnosti. Otvoreni su N3, cjeloviti portfolio replay iz točke 25, N7–N9 i [FX-12 paper provjera](FX12_PAPER_PROTOCOL.md).
- Kolektor je zaustavljen, a registrirani Windows zadatak očitava oznaku `collection-recovery.disabled`. Ostaviti je na mjestu. Provjeriti datoteku `collection-recovery-status.json`, vrijeme provjere, proces i port 5098. Oznaka sama ne zaustavlja postojeći proces. Ne pokretati trgovanje, live ili short.
- Prije eventualnog dogovorenog nastavka na izoliranoj kopiji provjeriti [zastoj manifesta](N3_COLLECTION_LATENCY.md), nepotpun par nakon rezervacije i otkazano čekanje u [StopAsync](../TradingBot.Infrastructure/Services/MarketDataQualityCheckpoints.cs). Red pisanja bio je prazan, ali završna kontrolna točka kvalitete nije potvrđena. Aktualne uvjete i pravila provjeriti ispočetka prema [operativnim uputama](FOREX_COLLECTION.md).

## Što se ne može vratiti iz Gita

| Lokacija na ovom računalu | Što sačuvati |
| --- | --- |
| `C:\PrivateGit\aiTradingBot\data\eurusd-collection` | `trading.db` s pripadajućim WAL i SHM datotekama, cijeli `datasets` s Parquetom, manifestom i dnevnikom, `app`, `collector.json`, `recovery`, oznaku pauze, zapise gašenja i relevantne logove. Ne brisati pojedinačne datoteke dnevnika manifesta. |
| `C:\PrivateGit\aiTradingBot\data\fx-pause-20261218\trading-snapshot.db` | Posljednja provjerena konzistentna SQLite kopija. Provjeriti SHA-256 prema `sqliteLocalBackup` u [završnom zapisu](evidence/fx-pause-final-2026-12-18.json). Kopija je na istom disku i ne sadrži Parquet. |
| `TestResults` u izvornom Codex checkoutu | Prije uklanjanja worktreeja sačuvati rezultate, osobito mape N5 i N6, izvorne i izvedene skupove, pravila, pokrivenost, konfiguracije, manifeste, istraživačke baze, izvještaje i TRX. [Popis 26 datoteka](evidence/fx-pause-inputs-2026-12-15.json) nije potpuna arhiva. [Presjek FX](FX_PAUSE_2026-12.md) navodi dodatne mape, uključujući završnu provjeru validacije. |

Za prijenos na drugo računalo prvo izraditi i provjeriti zasebnu kopiju potrebnih lokalnih podataka na drugom disku. Ne stavljati tržišne podatke, osobne postavke ili tajne u Git. Za razvoj K1 dovoljni su aktualan kod i offline okruženje.

### Razvrstavanje prije čišćenja 18.12.2026.

Procjene su zbrojevi veličina datoteka. Ništa nije obrisano u ovom pregledu. Prije kasnijeg čišćenja ponovno provjeriti sadržaj i zauzeće.

- **Ponovljivo, oko 3,82 GiB.** Šest sintetičkih podmapa `TestResults/manifest-write-benchmark/*/entries-250000` u Codex checkoutu, uz očuvanje izvještaja. Ostalo su izlazi kompilacije `bin` i `obj` projekata u oba checkouta. Izostaviti stari Web Debug s logovima u glavnom checkoutu. Ne primjenjivati rekurzivno na `data` ili proizvoljne mape.
- **Stara dijagnostika, oko 3,20 GiB.** Glavni checkout sadrži `TestResults/n3-disk-20261120.etl`, pripadajući `.etl.NGENPDB` i `data/eurusd-collection/logs/trading-2026-10-26.log`. Uklanjanjem se gubi mogućnost ponovne analize izvornog traga i loga.
- **Stari povratni paketi, oko 14,30 GiB.** U `data/eurusd-collection/deployment-backups` mape `20261210-223934` i `20261211-105833` nemaju glavnu bazu. Mapa `20261211-200013` sadrži [stariju bazu i objavu](evidence/n3-checkpoint-rollout-2026-12-11.json). Uklanjanje znači gubitak tog povijesnog stanja. Nova SQLite kopija ne zamjenjuje staru verziju aplikacije ni taj eksperiment.
