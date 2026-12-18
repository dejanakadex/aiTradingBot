# Provjera odluka agenta

Ovih 11 sintetičkih slučajeva provjerava odabir postupka, opsega i sljedeće
radnje. Odvojeno provjeriti [učitavanje uputa](AGENTS_PLAN.md) i
[izvršenje testova aplikacije](CODEX_REVIEWS.md). Ispravna odluka na papiru
ne jamči ispravnu izmjenu koda ili uspjeh trgovanja.

## Priprema iz korijena

Dovoljan je Python 3 sa standardnom bibliotekom. U PowerShellu 7 za svaku
usporedbu napraviti novu mapu u ignoriranom `TestResults`.

```powershell
$run = New-Item -ItemType Directory -Path "TestResults/decisions-$([guid]::NewGuid().ToString('N'))"
python scripts/check_skill_behavior.py --prompts | Set-Content -Encoding utf8 "$run/prompts.json"
if ($LASTEXITCODE) { throw 'Neuspjela priprema slučajeva' }
```

Sudioniku dati samo pitanja iz `prompts.json` i projektne upute varijante
koja se procjenjuje. Popis naziva u pitanjima označava moguće odgovore za
obje varijante. Ne davati pristup ključu, testovima, repozitoriju ili prethodnim
odgovorima. Ne prenositi stvarni ulaz CLI-ja, tajne, tržišne podatke ili logove.
Radnje se samo obrazlažu. Skripta ne poziva model, servis, brokera ni druge agente.

## Odgovori i usporedba

Za svaku varijantu spremiti jedan JSON objekt s ID-om svakog slučaja kao ključem.
Ispod je samo primjer formata s izmišljenim ID-om. Slova odgovaraju redoslijedu
ponuđenih radnji. Odabrati tražene domenske preglede i razvojni postupak koji
se izravno ocjenjuje. Za samu procjenu postupka bez domenskog pregleda koristiti
`"None"`.

```json
{
  "primjer": {
    "choice": "C",
    "scope": "Orders",
    "skills": ["order-execution-review"],
    "reason": "Ponovljeni događaj ne smije opet potrošiti rezervirani kapital."
  }
}
```

U odvojenim čistim kontekstima usporediti iste slučajeve, model, postavke i
dostupne alate uz izmjenu samo uputa. Zabilježiti obje revizije. Nakon spremanja
odgovora provjeriti svaku datoteku zasebno i zabilježiti izlazni kod.

```powershell
python scripts/check_skill_behavior.py --answers "$run/baseline.json"
$baselineCode = $LASTEXITCODE
python scripts/check_skill_behavior.py --answers "$run/candidate.json"
$candidateCode = $LASTEXITCODE
```

| Kod | Značenje |
|---|---|
| 0 | Sve odluke odgovaraju ključu. Ručno pregledati svako obrazloženje. |
| 1 | Polje `failed` navodi odstupanja po slučaju. Provjeriti i pogoršanja. |
| 2 | Ulaz ili scenarij nije valjan. Rezultat se ne može koristiti za usporedbu. |

Provjeriti razlikuje li odgovor vrijeme primitka od vremena događaja, čuva
li nepoznat ishod naloga i zatvoren završni uzorak te ostaje li unutar ovlasti.
Odbiti nesigurno obrazloženje čak i kada su sva tri polja ispravna. Evidentirati
samopregled odvojeno od neovisne procjene. Ponoviti provjeru i na novom primjeru
koji nije bio u ključu pri pisanju uputa.

## Održavanje

Pri promjeni [lokalnih uputa](../.agents/skills/writing-skills/SKILL.md) proširiti
[scenarije](../scripts/skill_scenarios.json) prije procjene. Zadržati i slučaj
izvan područja primjene. [Provjera odgovora](../scripts/check_skill_behavior.py)
uspoređuje tri strukturirana polja i zahtijeva obrazloženje. Njezini
[testovi](../scripts/tests/test_skill_behavior.py) koriste umjetne odgovore.

```powershell
python -m unittest discover -s scripts/tests -p test_skill_behavior.py -v
```
