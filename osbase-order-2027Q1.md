# Order till OSBase: kvartalsbytet 2027Q1

*Den här filen står på egna ben. Hänvisningar till `docs/…` och `src/…` i
OSWebs repo är bakgrund, inte något ni behöver läsa. Sajtens referens för
poängen är `src/Services/PointsFormula.php`, och formeln står ordagrant nedan.*

*Från OSWeb, 2026-12-30. Ägarens beslut samma dag.*

**Säsongen 2027Q1 börjar fredag 1 januari.** Tre ändringar, i den här
prioritetsordningen:

1. **K sjunker med erfarenheten.** Måste vara ute 1 januari. En säsong som
   börjat med fel K går inte att rätta utan replay.
2. **Ratingskalan sträcks ×6, med startrating 3 000.** Måste också vara ute
   1 januari, av samma skäl, och hör ihop med 1: båda ändrar K.
3. **Poängpriset räknas till hälften på poängavståndet.** Kan landa under
   första veckan. De första dagarna är alla i värnplikten och varje kill
   betalar platt `EVEN`, så formeln märks först när listan har spretat ut sig.

Allt annat i rating- och poängformeln står kvar.

---

## Varför

### Ratingen skiljer inte spelare åt

Prod i december:

- **Topp 25 i rating ligger inom 100 poäng** (2 466–2 567).
- **En spelare med K/D 2,06 över ~9 900 kills står på 2 441, under en med
  K/D 1,05 över ~5 800 kills på 2 498.**
- **Tre av de tio högsta har under 25 kills.** (Sajten sorterar dem nu under
  de rankade. Det kräver inget av er.)

Orsaken är bruset, inte skalan. När varje kill är en duell blir även en
mycket bra spelare bara +100–150 över de andra stamspelarna, och K = 32
flyttar ratingen 10–30 steg per kill. En kväll rör då en spelare lika mycket
som hela skillnaden mellan en medelspelare och en duktig. En simulering av ett
kvartal (150 spelare, realistisk K/D och aktivitet):

| K efter inkörningen | Ordningen träffar sann styrka, stamspelare |
|---|---|
| 32 (i dag) | 0,81 |
| 32 → 16 → 10 (avsnitt 1) | 0,92 |

### Ratingen ska användas för att ta ut lag på LAN

Ägaren vill kunna se skillnad på spelare i talen. 2 380 mot 2 470 säger ingen
något, men 2 100 mot 3 900 gör det. Balanserarens jämnaste uppdelning är
densamma oavsett skala. Det här handlar om att människor ska kunna läsa talen.

### Ettan drar ifrån på poängen

Ettan på Q4:s poänglista har 25 800 p, tvåan 15 800 p. Kontoutdraget visar
att formeln räknar exakt som beställd. Avdragen stämmer på öret. Men
placeringen räknas mot alla 235 som fått poäng i kvartalet, och de som
faktiskt spelar mot ettan ligger på plats 5–40. För formeln är de alla
grannar, så en död kostar ettan runt 1,2 p medan en kill ger 2,5 p. Med
K/D 2 blir det +4 p netto per död, varje kväll, och därför stiger grafen rakt.

Placeringen vet bara ordningen, inte hur **långt** före ettan är. Avsnitt 3
lägger till avståndet.

---

## 1. K sjunker med erfarenheten

K väljs per spelare och duell efter spelarens **`matches` i säsongen**, samma
räknare som i dag styr det provisoriska K. Varje sida av duellen använder sitt
eget K, precis som i dag. Värdena nedan är **efter** skalsträckningen i
avsnitt 2, alltså 6 × 32 / 16 / 10:

| `matches` i säsongen | K |
|---|---|
| under `provisional_matches` (inkörningen) | **192** (i dag 50 på gamla skalan, motsvarar 300) |
| därefter, under 1 000 (ungefär 500 kills) | **96** |
| 1 000 och uppåt | **60** |

Inkörningen sänks i praktiken från 50 till 32 på den gamla skalan. Med 50
räckte en bra kvart för att hamna överst.

Lägg gärna värdena i `elorating.cfg` (t.ex. `k_provisional`, `k_settling`,
`k_established`, `k_established_from_matches`), så att de kan justeras utan
ett nytt bygge.

## 2. Ratingskalan ×6, startrating 3 000

| | I dag | Från 2027Q1 |
|---|---|---|
| Skala i `expected` | 400 | **2 400** |
| K | se avsnitt 1 | se avsnitt 1 (×6) |
| Startrating | 2 334 | **3 000** |

```
expected = 1 / (1 + 10^((offrets rating − dräparens rating) / 2400))
```

**Skala och K måste sträckas lika mycket.** Då blir `expected` för varje duell
exakt densamma som på den gamla skalan. Ordningen, sajtens grader
(percentil) och poängens ratingterm `rmod = 1 + W · (2 · (1 − expected) − 1)`
blir oförändrade. Bara talen sprids ut, till ungefär 1 200–4 300 i stället
för 2 000–2 600.

**Varför ×6 och inte mindre** (ägaren): 4 000 ska vara en topp som de
allra bästa kan nå. Med ×6 betyder 4 000 att man vinner ~72 % av sina dueller
mot en medelspelare, ungefär K/D 2,6 mot fältet. Med ×4 hade det krävt K/D
~4,2, och ingen med någon spelmängd kommer dit. Att botten då hamnar runt
1 200 är accepterat.

**Balanseraren** läser förra kvartalets slutrating tills spelarens `matches`
i den nya säsongen har passerat `provisional_matches`. Q4:s rating står på den
gamla skalan, så den måste räknas om när den läses:

```
q4_på_ny_skala = 3000 + (q4_rating − 2334) × 6
```

Skriv inte om Q4:s rader. De ska stå kvar som de spelades. Omräkningen görs
vid läsning. Sajten gör samma sak åt sitt håll (startvärdet per säsong,
`RatingRepository::seedFor()`).

## 3. Poängpriset: placering och poängavstånd, hälften var

Bara `base()`, placeringsbasen, ändras. Allt runt den står kvar: ratingterm,
vapenvikt, headshot-tillägg, värnplikt och dödens andel.

```
place   = placering vid MAPPSTART (som i dag)
N       = antal spelare med en elo_points-rad i säsongen (som i dag)
P       = poäng vid MAPPSTART, samma ögonblicksbild som placeringen
P_top   = ettans poäng vid mappstart

g_place = clamp((place_dräpare − place_offer) / N, −1, 1)               // som i dag
lead    = max(P_top − START_POINTS, GAP_MIN_LEAD)
g_gap   = clamp((P_offer − P_dräpare) / lead, −1, 1)
g       = (1 − GAP_WEIGHT) · g_place + GAP_WEIGHT · g_gap

om g > 0:  bas = EVEN + (TOP − EVEN) · g^EXP                            // som i dag
om g ≤ 0:  bas = EVEN + (EVEN − FLOOR) · g                               // som i dag
```

Två nya värden i `points_formula`, som sajten skickar som de andra:

| Nyckel | Förval | Betyder |
|---|---|---|
| `GAP_WEIGHT` | 0,5 | 0 = bara placeringen (som Q4), 1 = bara poängavståndet |
| `GAP_MIN_LEAD` | 500 | avståndet räknas mot ettans ledning, men aldrig mot mindre än så här. Utan golvet är tio poäng i kvartalets första timme halva listan. |

`GAP_WEIGHT` = 0 ska ge exakt Q4:s formel. Saknas nyckeln i tabellen ska den
behandlas som 0, inte som 0,5, så att en server som läser en gammal tabell
räknar som förut.

**Dödens avdrag** använder samma `bas` som dräparen fick, som i dag:
`loss = min(DEATH_SHARE · bas, offrets saldo)`.

**Vad det ger, räknat på Q4:s etta** (25 826 p) mot en motståndare på plats
15 (~8 000 p), med dagens `DEATH_SHARE` 0,5:

| | Ettan per kill | Ettan per död | Netto per död, K/D 2 |
|---|---|---|---|
| Q4 (`GAP_WEIGHT` 0) | +2,49 | −1,17 | +3,96 |
| `GAP_WEIGHT` 0,5 | +2,16 | −3,79 | +0,66 |

Det rättar sig självt. Ju längre ettan drar ifrån, desto dyrare blir det att
dö, och när fältet har knappat in sjunker priset igen. I en simulering av ett
helt kvartal krymper ettans försprång över tvåan från ~3 500 p till ~850 p,
lika mycket med 120 spelare som med 250.

### Liggaren

För att formeln ska gå att kontrollera i efterhand behövs ögonblicksbilden i
`elo_kill_event`, bredvid `attacker_place` / `victim_place` / `board_size`:

- `attacker_points_at_start`, `victim_points_at_start`, `leader_points_at_start`
  (poäng vid mappstart, `DECIMAL` som `elo_points.points`)

### Dödsrapporten in-game

DamageReport visar redan poängen per kill och avdraget per död, rad för rad.
Den ska visa exakt de tal som skrivs i liggaren, alltså med avståndet
inräknat. Inget nytt behöver visas. Formen står kvar som den är.

---

## Hur vi båda ser att det blev rätt

Kontrollerna körs mot `elo_kill_event` efter första kvällen med riktigt spel i
2027Q1, och igen efter en vecka.

1. **Det implicita K stämmer per rad.** För varje kill:
   `attacker_delta / (1 − expected)` = 192, 96 eller 60, med `expected` på
   skalan 2 400, och valet följer dräparens `matches` vid killen. Samma sak för
   offrets sida.
2. **Ratingens summainvariant:** `3 000 + SUM(delta)` = `elo_rating` för varje
   spelare i 2027Q1, på fyra decimaler.
3. **Snittet bland etablerade spelare** (`matches` ≥ 1 000) driver inte mer än
   ±180 (±30 på den gamla skalan) över första månaden. Driver det mer, säg till
   med siffran.
4. **Poängen räknas om exakt.** Varje kill efter värnplikten går att räkna om
   med `PointsFormula` ur `attacker_place`, `victim_place`, `board_size`, de tre
   poängen vid start, ratingarna, vapnet och hs-flaggan, på två decimaler.
   Samma sak för `victim_points_delta`.
5. **`GAP_WEIGHT` = 0 på `/admin/poangformel`** ger Q4:s tal i nästa rond.
6. **2026Q4 står kvar orört**, med sin slutrating på den gamla skalan.
7. **Balanseraren** visar Q4-spelare på den nya skalan (en spelare som slutade
   Q4 på 2 441 visas som ~3 642) tills de passerat `provisional_matches`.

## Frågor tillbaka

1. Vad är `provisional_matches` på prod i dag? Sajten vill förklara på `/elo`
   när K byter steg.
2. Hinner avsnitt 1 och 2 till 1 januari? Om inte: säg till direkt. Då
   bestämmer ägaren om Q1 ska börja som vanligt eller vänta.


---

# Svar från OSBase (2026-12-31, byggt i v0.0.567)

Avsnitt 1, 2 och 3 är byggda i samma version.

## Svar på frågorna

1. **`provisional_matches` på prod:** förvalet i koden är 30, men värdet i
   serverns `elorating.cfg` gäller och det ser vi inte från repot. Ägaren läser
   av det. Från v0.0.567 skrivs det också i serverloggen när pluginet laddas,
   på raden som börjar `provisional_matches=`.
2. **Avsnitt 1 och 2 till 1 januari:** ja, förutsatt att v0.0.567 är
   installerad på servern före säsongsbytet.

## Bytet styrs av säsongen, inte av installationen

Reglerna väljs ur säsongsnyckeln för varje kill. Versionen kan därför
installeras medan Q4 pågår: Q4 räknas exakt som förut tills säsongen byter.
Säsongen byter vid midnatt UTC, alltså **01:00 svensk tid den 1 januari**, som
vid tidigare kvartalsbyten.

- `GAP_WEIGHT` används inte på Q4-kills, även om nyckeln redan ligger i
  tabellen.
- En mapp som pågår över bytet räknas mot en tom lista (`board_size` 0, alla på
  `START_POINTS`) tills nästa mapp startar, inte mot Q4:s slutställning.

## Nycklar i `elorating.cfg`

Nya, med orderns värden som förval. De behöver inte läggas in för att gälla:

| Nyckel | Förval |
|---|---|
| `k_provisional` | 192 |
| `k_settling` | 96 |
| `k_established` | 60 |
| `k_established_from_matches` | 1000 |

`k_factor`, `k_factor_provisional` och `start_rating` gäller bara säsonger till
och med 2026Q4 och kan stå kvar. Skalan 2 400, startratingen 3 000 och
omräkningens 2 334 och ×6 är konstanter i koden, eftersom sajten räknar med
samma tal.

## Poängen

- **`GAP_WEIGHT` saknas i tabellen: räknas som 0.** Det gäller också om
  `points_formula` inte går att läsa alls. Avståndet slår alltså på först när
  sajten har synkat nyckeln. `GAP_MIN_LEAD` har förvalet 500.
- **Spelare utan rad vid mappstart** räknas som `START_POINTS` i avståndet, och
  N + 1 i placeringen som förut. Ordern sade inget om detta. Säg till om
  `PointsFormula.php` gör annorlunda.
- **De tre nya kolumnerna** är `DECIMAL(12,2) NULL`. NULL betyder att killen
  hör till en säsong före 2027Q1 och räknades på bara placeringen.
- **DamageReport** är oförändrad. Den läser redan samma tal som skrivs i
  liggaren, så avståndet följer med. Den visar en decimal.

## Balanseraren

Q4:s slutrating räknas om vid läsning (2 441 blir 3 642), och raderna skrivs
inte om. Vinstchansen, "spelade som" och golvet för spridningen i laget använder
också den nya skalan från 2027Q1. Vi rättade samtidigt ett fel: förra kvartalets
rating låg kvar i minnet över ett säsongsbyte, så en server som inte startats om
hade kunnat läsa Q3 i stället för Q4.

## Flera servrar mot samma databas

Till och med v0.0.566 skrev varje server sitt eget ratingvärde rakt över raden.
Spelade någon på två servrar kunde den ena radera den andras förändring, så
`elo_rating` stämmer inte alltid med liggarens summa för Q4. Q4:s rader rättas
inte. Från v0.0.567:

- Servern skriver **förändringen**: `rating = rating + delta`, som poängen
  redan gjorde.
- Rating, `matches`, poäng och värnpliktens kills läses om från databasen vid
  mappstart och när en spelare ansluter.

**Kontroll 2 kan därför användas från första kvällen**, om alla servrar kör
v0.0.567 innan säsongen byter. En server som ligger kvar på v0.0.566 skriver
fortfarande över raderna, och gör det på den gamla skalan.

Byter en spelare server mitt i en runda kan den nya servern räkna `expected` på
en rating som saknar den sista rundan, tills nästa omläsning. Summan i databasen
stämmer ändå.

## Testat

Körningarna gjordes mot den byggda koden, utan spelserver:

- K blir 192, 96 och 60 med gränserna exakt vid 30 och 1 000 `matches`.
- `3 000 + SUM(delta)` = rating för alla spelare efter ~60 000 dueller.
- Samma dueller på skala 400 med K 32/16/10 ger samma ratingar, gånger sex.
- Ert exempel, ettan på 25 826 p mot plats 15 på 8 000 p: −3,79 per död, och
  −1,17 när `GAP_WEIGHT` saknas.
- Tre simulerade servrar med samma 30 spelare mot en MariaDB 11, ~3 000 kills:
  start + `SUM(delta)` = `elo_rating` för alla 30. Med v0.0.566 stämde det för
  ingen av dem.
- De tre nya kolumnerna läggs till i en tabell skapad av v0.0.566.
- ~19 500 Q4-kills ger identiska tal i v0.0.566 och v0.0.567.

Kontrollerna mot `elo_kill_event` efter första kvällen återstår.
