# EUR/USD kolektor — oporavak nakon Windows restarta

## Potvrđen stvarni reboot — 11.12.2026.

Windows Update (`MoUsoCoreWorker.exe`, događaj 1074) pokrenuo je planirani restart
u 02:33. S4U zadatak sam je pokrenuo kolektor PID 10372 u **02:33:59 Zagreb**;
TWS je do ručne prijave ostao nedostupan. Feed se oporavio u **10:01:01** bez novog
restarta kolektora. Task rezultat 0, hashovi instaliranih sigurnih skripti/runtimea
nepromijenjeni, nula naloga/modela. Ovo potvrđuje jedan stvarni startup oporavak;
ne automatizira brokersku prijavu niti popravlja tick prazninu. Prvi zapis nakon
povratka ne prolazi N3 latenciju (25,29 s); to je zasebna otvorena dorada journala.
[Analiza i ograničenja](N3_COLLECTION_LATENCY.md#jutarnji-reboot-i-hladno-učitavanje--11122026).

## Kontrolirano održavanje 10.12.2026.

Pri uključivanju manifest journala recovery je pauziran markerom, a stari PID
16096 uredno zaustavljen kroz Ctrl+C u provjerenoj zasebnoj konzoli. Nakon backupa
i prebacivanja aplikacije novi PID 25628 pokrenut je postojećim launcherom, sa svih
šest zabrana naloga. Marker je uklonjen nakon potvrde procesa. Stvarni zakazani
pozivi ponovno potvrđuju Healthy i rezultat 0, bez duplikata ili restarta.

Recovery skripte i zadatak nisu mijenjani. Journal opcija i interval 4096 čuvaju se
u runtime `app/appsettings.ForexCollection.json`; ostale postavke i NLog su očuvani.
Recovery i dalje koristi `-SkipPublish`, pa ne prepisuje tu konfiguraciju.
Pri budućem ručnom publishu treba sačuvati operativni profil. Postojeći journal
dataset mora čitati journal-sposobna verzija; ne vraćati staru aplikaciju/manifest
preko novih zapisa. [N3 zapis aktivacije](N3_COLLECTION_LATENCY.md#kontrolirano-uključivanje--10122026).

## Instalirano 9.12.2026.

Windows zadatak `aiTradingBot-EURUSD-Collection-Recovery` pokreće provjeru pri
pokretanju Windowsa, korisničkoj prijavi i svake minute. Registriran je pod istim
korisnikom, s najmanjim ovlastima i passwordless S4U prijavom; lozinka se ne sprema.
Administrator je potreban za instalaciju zadatka koji radi i prije interaktivne
prijave. Prvi pokušaj bez tih ovlasti vratio je `0x80070005`; korisnik je zatim
uspješno izvršio pripremljenu instalacijsku naredbu kao administrator.

Zadatak koristi ugrađeni Windows PowerShell, a skripte su kopirane u trajni runtime
`C:\PrivateGit\aiTradingBot\data\eurusd-collection\recovery`. Zato oporavak ne
ovisi o otvorenom Codexu ili opstanku ovog worktreea. Za rad trebaju ostati dostupni
lokalni runtime i instalirani .NET 10. S4U nije namijenjen pristupu mrežnim shareovima.

`watch-forex-collection.ps1` poziva postojeći launcher s
`-Background -SkipPublish -IfNotRunning`. Ne radi build, publish, trening ili
obnovu brokerskih pravila. `start-forex-collection.ps1` drži ekskluzivni file lock
tijekom provjere/pokretanja, provjerava stvarnu komandnu liniju procesa umjesto
zastarjelog PID-a iz `collector.json`, odbija duplikate i zauzet port te prije novog
pokretanja provjerava hash službenog `CSharpAPI.dll` 10.49.02.

Sve šest izvršnih zabrana dodaju se na komandnu liniju: ReadOnly API, trading
disabled, AnalysisOnly, live disabled, FX paper execution disabled i automatic
paper signals disabled. Postojeći proces bez tih guardova prijavljuje grešku i
ostaje netaknut. Zadatak ne dopušta paralelne instance (`IgnoreNew`); jedna provjera
ima vremensko ograničenje dvije minute. Task nije uvjetovan mrežom, mirovanjem ili
mrežnim napajanjem. Pokušaj bez procesa ponovit će se sljedeće minute.

## Što oporavak potvrđuje

Provjera razlikuje pokrenut proces od spremnog feeda. Status je `Healthy` samo za
EUR/USD s dopuštenim i nedavno ažuriranim L1/tick cijenama. Nedostupni TWS, zatvorena
sesija, zastarjele kotacije ili nedostupni HTTP status bilježe se kao
`AwaitingFeed`/`AwaitingWebOrFeed`; postojeći proces se zbog toga ne ubija. On koristi
postojeći brokerski reconnect. `RecoveryFailed` označava grešku pokretanja ili
nedostatak guardova. Nema automatskog popravka rezerviranih skupova ili tick rupa.

Status i rotirani log dostupni su lokalno:

- `C:\PrivateGit\aiTradingBot\data\eurusd-collection\collection-recovery-status.json`
- `C:\PrivateGit\aiTradingBot\data\eurusd-collection\collection-recovery.log`

Log se rotira nakon približno 2 MB u jednu `.1` kopiju. To je odvojeno od postojećih
NLog logova aplikacije. Status/log ne šalje obavijest korisniku niti zamjenjuje
prihvat dnevnog skupa.

## Instalacija i namjerno zaustavljanje

Iz administratorskog PowerShella, u repozitoriju:

```powershell
& ./scripts/install-forex-collection-recovery.ps1 -RuntimeDirectory C:\PrivateGit\aiTradingBot\data\eurusd-collection
```

`-PrepareOnly` priprema kopije i `recovery/scheduled-task.xml` bez registracije ili
pokretanja zadatka. Ponovna instalacija osvježava iste skripte i definiciju; odbija
prepisati istoimeni zadatak koji ima drukčiju izvršnu radnju.

Prije planiranog zaustavljanja kolektora, spriječiti njegov automatski povratak:

```powershell
New-Item -ItemType File -Path C:\PrivateGit\aiTradingBot\data\eurusd-collection\collection-recovery.disabled -Force
```

Marker samo pauzira pokušaje oporavka; ne zaustavlja već pokrenuti kolektor. Nakon
namjernog održavanja ukloniti samo taj marker da bi sljedeća provjera ponovno
smjela pokrenuti proces. Alternativno administrator može onemogućiti ovaj točno
imenovani zadatak u Task Scheduleru. Zaustavljanje samog kolektora ostaje zasebna
operativna radnja s urednim dovršavanjem zapisa.

## Dokazi i ograničenja

Kolektor PID 16096 pokrenut je **9.12. u 17:25:10 Zagreb**, iz postojeće objavljene
verzije, bez novog publisha. Feed je Healthy od 17:25:18. Više stvarnih zakazanih
provjera vraća rezultat **0**, potvrđuje Healthy i zadržava isti PID bez duplikata.
Postojeći audit 17:26–17:31 ima **3.574 potpuna para, 59/59 zdravih finalnih 5s
barova i 34 zagrijana framea**, bez odbijenih/stale/future parova ili coverage
prekida u tom uzorku. Hashovi 86 snapshot datoteka odgovaraju izvorniku.
Raniji prekid do pokretanja sačuvan je u operativnom coverage zapisu.

Provjere: **5/5 testova recovery skripti** s više slučajeva (odsutan/dupli/nesiguran
proces, zauzet port, zaključan launcher, nedostajući host, promijenjen DLL, stale ili
nedostupan feed, pauza, startup failure); **414/414 postojećih offline strategy/order
testova** kroz `verify-review-checks.ps1 -Scope All`, build bez upozorenja/grešaka.
Novi testovi uključeni su u postojeći CI. Početni ograničeni restore vratio je kod
1 bez korisnog izlaza; ponovljeni restore/build/test s potrebnim pristupom prolazi.

Ovo je 9.12. potvrdilo implementaciju, simulaciju kvarova i stvarno izvršavanje
Windows zadatka uz postojeći proces. Tada puni reboot i automatsko S4U pokretanje
još nisu bili opaženi. Nije potvrđen paper order/fill ciklus.
[Strukturirani dokaz od 9.12.](evidence/n5-recovery-2026-12-09.json).

**Nadopuna 11.12.:** Windows Update restart u 02:33 stvarno je pokrenuo S4U
kolektor PID 10372 u sesiji 0; nakon korisnikove TWS prijave u 10:01 feed se
oporavio. Tick praznina ostaje zabilježena. To potvrđuje jedno stvarno automatsko
pokretanje nakon restarta, ali ne automatsku TWS prijavu ili N3 prihvat;
[jutarnji dokaz](evidence/n3-morning-reboot-2026-12-11.json) uključuje zastoj 25 s.

Pri zasebno odobrenoj objavi dijagnostike kolektor je uredno zaustavljen u 10:57:31
kroz jednokratnu, identitetom PID-a/vremena pokretanja/putanje i šest zabrana
ograničenu radnju postojećeg zadatka u istoj sesiji. Helper odbija zajedničku
konzolu s neočekivanim procesima; nije korišten force-kill. Izvorni watcher vraćen
je prije slanja Ctrl+C i hash mu je ostao identičan. Registracija zadatka i launcher
nisu mijenjani. Nakon sigurnosne kopije novi PID 8360 pokrenut je u 11:02, privremena
recovery pauza uklonjena, a postojeći zadatak ponovno potvrđuje Healthy i isti PID.
Ovo nije novi trajni maintenance API; lokalni jednokratni artefakti nisu aktivni.
[Dokaz objave](evidence/n3-diagnostics-rollout-2026-12-11.json).

TWS se mora zasebno pokrenuti i prijaviti nakon restarta ili logouta. Kolektor može
raditi prije toga, ali bez prijavljenog TWS-a nema novih kotacija. Skripte ne spremaju
IBKR vjerodajnice, ne prijavljuju korisnika automatski, ne sprječavaju Windows Update
restart i ne mijenjaju sleep postavke; ugašeno ili uspavano računalo ne prikuplja.
Oporavak ne nadoknađuje već izgubljene tickove niti rješava N3 kašnjenja spremanja.

Za tehničku podlogu: [Microsoft — Start-Process](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.management/start-process?view=powershell-5.1),
[postavke Windows zadatka](https://learn.microsoft.com/en-us/powershell/module/scheduledtasks/new-scheduledtasksettingsset),
[dijagnostika zakazanih zadataka](https://learn.microsoft.com/en-us/troubleshoot/windows-server/system-management-components/troubleshoot-scheduled-tasks-not-running).
