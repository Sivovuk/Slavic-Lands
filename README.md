# Slavic Lands

2D side-scroller akcioni RPG inspirisan slovenskom mitologijom. Igrač seče šumu, kopa rudu, lovi, bori se sa slovenskim bićima u tamnici od 12 nivoa, unapređuje opremu u selu i posle smrti se vraća po svoje stvari (Corpse Run, kao u Dark Souls igrama).

Ovaj dokument je glavna specifikacija projekta: tehnologija, plan razvoja i pravila po kojima se piše kod. Kad se nešto od ovoga promeni, menja se i README.

---

## Sadržaj

- [Tehnologija](#tehnologija)
- [Pokretanje](#pokretanje)
- [Kontrole](#kontrole)
- [Plan razvoja](#plan-razvoja)
- [Igra ukratko](#igra-ukratko)
- [Struktura projekta](#struktura-projekta)
- [Arhitektura](#arhitektura)
- [Pravila projekta](#pravila-projekta)
- [Editor alati](#editor-alati)

---

## Tehnologija

| | |
|---|---|
| Engine | Unity **6000.5.4f1** |
| Render | URP 2D (`com.unity.render-pipelines.universal` 17.5) |
| Kamera | Cinemachine 3.1.7 |
| Unos | Input System 1.19 (`Assets/Settings/InputSystem_Actions.inputactions`, generisan `Controls.cs`) |
| UI | uGUI 2.5 + TextMeshPro |
| Platforma | PC (tastatura + miš) |
| Jezik igre | srpski (latinica, ekavica) |

---

## Pokretanje

1. Otvori folder `Slavic Lands` u Unity Hub-u (verzija 6000.5.4f1).
2. Otvori scenu `Assets/Scenes/Village.unity` i pritisni Play.

Save fajlovi su u `Application.persistentDataPath`:
- `player_save.json` čuva igrača: nivoe, resurse, inventar, Corpse Run, tamnicu, opremu i questove.
- `world_save.json` čuva svet: posečeno drveće, stanje stena, mladice i biljke.

Za čist start uključi `SaveAdminTool` → *Reseting Save Data On Load* na objektu `GameManager` u sceni.

---

## Kontrole

| Taster | Akcija |
|---|---|
| A / D | Kretanje |
| Shift | Trčanje (troši izdržljivost) |
| Space | Skok |
| Shift + smer, Space + smer | Izmicanje (dash) |
| Levi klik | Napad / seča / kopanje / pucanje (zavisi od opreme) |
| Desni klik | Blok štitom |
| Q (drži) | Točak opreme: ratna sekira + štit, luk, sekira, kramp |
| 1 / 2 / 3 | Veštine: Zamah, Udarac štitom, Probojna strela |
| E | Razgovor, ulaz u tamnicu, branje biljaka, žrtva na svetilištu, izlaz nivoa |
| I | Inventar (mreža predmeta, opis pri prelasku mišem, oprema) |
| Tab | Profil igrača (nivo, veštine) |
| B | Bestijarijum |
| Esc | Pauza (podešavanja, kontrole, čuvanje, izlaz) |
| C | Izrada strela |
| F | Jedenje (meso, kuvano meso, napitak) |
| V | Sadnja mladice |
| F6 / F7 | Samo u editoru: +3 sata / promena vremena |
| F1 | Samo u editoru i development build-u: cheat panel (HP, stamina, god mode, strele, groš, oprema, mobovi, životinje, vreme, zadaci); prekidači su u `Core/DevCheats.cs` i ne čuvaju se |

---

## Plan razvoja

| Faza | Sadržaj | Status |
|---|---|---|
| 1 | Osnovna petlja i borba: blok, dash, izdržljivost, hrana, smrt i Corpse Run, mladice, jazbine životinja, izrada strela, HUD | urađeno |
| 2 | Nivoi igrača i veština (max 30), tamnica nivoi 1–3, mobovi Drekavac, Milosnica, Rusalka | urađeno |
| 3 | Ekonomija sela u grošima: questovi starešine, nadogradnja opreme kod kovača, kuvanje, dijalozi, prodavnica, seljani | urađeno |
| 4 | Tamnica nivoi 4–12, kristali od 8. nivoa, 7 mobova (Nežit, Talason, Psoglav, Vampir, Todorac, Leši, Ala), bosovi Patuljak (6) i Zmaj (12). Do Faze 9 mobovi daju samo XP. | urađeno |
| 5 | Combat feel: hit-stop, drmanje kamere, brojevi štete, partikli, telegrafi napada, oznaka za Corpse Run | urađeno |
| 6 | Audio (SFX, krici bića, muzika, ambijent), dan i noć (noću su životinje agresivnije), vreme, lekovite biljke i napici | urađeno |
| 7 | 4 slovenska svetilišta (Dažbog/vuk, Veles/medved, Perun/orao, Živa/jelen): žrtva daje privremeni blagoslov, aktivan je samo jedan. Trofeji životinja. Bestijarijum (B). | urađeno |
| 8 | Kompletan save/load, glavni meni, pauza, podešavanja, tutorijal, finalni balans (oko 30. nivoa kod Zmaja) | urađeno |
| 9 | Vizuelni inventar (I) i loot tabele mobova (rude, kristali od 8. nivoa, trofeji, zmajeva krljušt) | urađeno |

**Backlog (ne radi se u fazama 1–9):** kovčeg u selu, nadogradnja zgrada, New Game+, lokalizacija.

Kod koji je napisan unapred za kasnije faze stoji u `_Parked/` (van Unity projekta, ne kompajlira se). `_Parked/README.md` opisuje kako se vraća.

---

## Igra ukratko

- **Resursi:** drvo (bukva, breza, hrast, bor), kamen, ugalj, gvožđe, zlato, kristal, koža, meso, perje, mladice, strele, lekovite biljke, groš (valuta). Trofeji za svetilišta: vučja, medveđa i jelenja koža (po jedna od svake ulovljene životinje). Kamen i ruda se vraćaju u stenu s vremenom. Drveće se vraća samo ako posadiš mladicu.
- **Životinje:** vuk, medved, jelen, zec, orao. Agresivne životinje najavljuju napad (0,35 s) i noću vide dalje i udaraju jače.
- **Tamnica:** 12 nivoa. Do izlaza nivoa N otključava se nivo N+1. Sadržaj nivoa se generiše pri svakom ulasku. Izlaz nivoa sa bosom je zapečaćen dok bos ne padne. U sceni su nivoi `Dungeon/Levels/Dungeon_Level_01` do `_12`, svi instance prefaba `DungeonLevel` sa istim grupama: `Ground`, `Passages` (`Entrance_Up`, `Entrance_Down`, `Exit`), `SpawnPoints` (`Spawn_01`–`Spawn_10`), `Resources`, `Mobs`. Ulaz sa površine je `Dungeon/Surface/Entrance_Surface`. Meni za biranje nivoa: Površina, Nivo 1–12; zlatno je trenutni nivo, zatamnjeni su zaključani.
- **Zmaj (12):** izbliza grize, izdaleka bljuje 3 vatrene lopte u lepezi od 15°. Pre paljbe 0,75 s raste plamen u čeljustima i telo pocrveni.
- **Strele:** obična i Probojna strela okrenute su u pravcu leta; Probojna je veća, sa svetlim vrhom i tirkiznim tragom.
- **Loot u tamnici (Faza 9):** svaki mob pored XP-a baca rude po šansi (ugalj, gvožđe, zlato), od 8. nivoa i kristale, a retko i trofej. Patuljak sigurno daje zlato, gvožđe i trofej, a Zmaj zmajevu krljušt, kristale, zlato i trofeje. Tabele su u `Assets/Data/Resource/Mobs` (polje *Loot Table*). Trgovac otkupljuje trofeje (35), krljušt (180) i kože za svetilišta.
- **Inventar (I):** mreža slotova sa nazivom i količinom; boja okvira je kategorija. Kad predmet (`ItemSO`) dobije ikonicu, ona zamenjuje inicijale, bez izmene koda. HUD gore levo pokazuje samo groš i strele, a gore desno sat, aktivan quest i blagoslov.
- **Smrt:** resursi ostaju na mestu smrti (leš sa svetlosnim stubom i strelicom na ivici ekrana). Kad ih pokupiš, vraćaju se.
- **Selo:** starešina Radomir (lanac od 19 questova; 10–19 vode kroz nivoe tamnice 4–12, do Zmaja), kovač (nadogradnja 5 slotova × 3 nivoa), trgovac, kuvarica (kuvano meso, napici), seljani sa savetima. Prodavnica ima kartice Kupi i Prodaj (količina ili „Sve“); kovač samo otkupljuje rude. Prozor prodavnice se pravi u kodu (`ShopUIController`), u istom pergament stilu kao kovačnica.
- **Svetilišta:** četiri, u šumi (pored jazbine svoje životinje kad ona postoji). E prinosi prvu žrtvu koju imaš i daje blagoslov na 6 minuta. Novi blagoslov zamenjuje stari. Vrednosti su u `Assets/Resources/Shrines`.

  | Svetilište | Žrtva | Blagoslov |
  |---|---|---|
  | Vuka (Dažbog) | 2 vučje kože ili 6 sirovog mesa | +25% štete ratnom sekirom, Zamahom i štitom, Zamah 30% brže |
  | Medveda (Veles) | 1 medveđa koža ili 10 sirovog mesa | +30% max zdravlja, blok troši 40% manje izdržljivosti |
  | Orla (Perun) | 6 perja | +25% štete lukom, 25% brži luk, +50% munje na Probojnoj streli |
  | Jelena (Živa) | 2 jelenje kože ili 5 lekovitih biljaka | izdržljivost 50% brže, zdravlje 2x brže, dash 40% jeftiniji |
- **Bestijarijum (B):** 17 bića (životinje, bića tamnice, bosovi). Prvo ubistvo otključava zapis i priču, treće (kod bosova prvo) taktički savet. Tekstovi su u `Assets/Resources/Bestiary`.
- **Napredak:** XP od borbe, seče, kopanja i luka. Svaki nivo igrača daje 1 poen za veštine (Tab). Kriva: prvi nivo 12 XP, svaki sledeći ×1,14 (`PlayerProfile.asset`). Procena: oko 15. nivoa kod Patuljka (6), oko 28. kod Zmaja (12), 30. posle njega. Kriva iz asseta važi i za postojeće save-ove.
- **Meni i save:** glavni meni na startu (Nastavi, Nova igra, Podešavanja, Kontrole, Izlaz), Esc je pauza. Nova igra briše save igrača, stanje sveta i sat, pa ponovo učitava scenu. Podešavanja (zvuk, grafika, efekti borbe) su u `settings.json` i nova igra ih ne briše. Nova igra prikazuje kratko uputstvo (6 koraka, Enter preskače).

---

## Struktura projekta

```
Slavic-Lands/
├─ README.md               ovaj dokument
├─ _Parked/                kod za kasnije faze (van Unity-ja)
└─ Slavic Lands/           Unity projekat
   └─ Assets/
      ├─ Animations/       Player/ i Entities/<Vrsta>/ (čisti sprite klipovi + kontroler bez tranzicija za svaku životinju i moba; klipovi seljana), World/, Unused/ (stari klipovi i kontroleri iz prvog projekta, igra ih ne koristi)
      ├─ Audio/            Music/ i Sounds/
      ├─ Data/             ScriptableObject asseti (entiteti, resursi, itemi, prodavnice, ekonomija, dijalozi)
      ├─ Fonts/            Pixel (font igre) i stari pixelmix
      ├─ Prefabs/          igrač, životinje, mobovi, selo, tamnica, UI
      ├─ Resources/        Audio/SoundLibrary (prazan slot = sintetizovani zvuk; muzika i deo zvukova su pravi klipovi iz `Assets/Audio`), Shrines/, Bestiary/, Villagers/ (muški i ženski kontroler seljana)
      ├─ Scenes/           Village.unity (jedina scena: selo, šuma, tamnica)
      ├─ Settings/         Input System, URP
      ├─ Sprites/          Animals/, Mobs/, Characters/, Player/, Buildings/, Dungeon/, Environment/ (drveće, stene, žbunje, tlo, pozadina), Items/, Ammo/, UI/, Common/ (jednobojni oblici); PSD izvori su u podfolderu PSD/ ili uz sprajt
      ├─ _ThirdParty/      TextMesh Pro
      └─ Scripts/
         ├─ Audio/         AudioManager, SoundLibrarySO, proceduralni zvuk
         ├─ Combat/        projektili, feedback (hit-stop, brojevi, telegrafi)
         ├─ Core/          interfejsi, HitInfo, konstante
         ├─ Data/          ScriptableObject klase
         ├─ Editor/        editor alati (setup menija)
         ├─ Entities/      bazni entitet, životinje, NPC-ovi, mobovi i bosovi
         ├─ Environment/   resursi (drvo/stena), mladice, biljke, parallax
         ├─ Gameplay/      inventar, prodavnica, izrada, kuvanje, questovi, nadogradnje, smrt
         ├─ Managers/      GameManager, DialogueManager, bootstrap
         ├─ Player/        kontroler, borba, blok, kretanje, energija, zdravlje, unos, profil
         ├─ SaveSystem/    SaveManager, šema save-a
         ├─ UI/            HUD, profil, prodavnica, tamnica, runtime UI
         └─ World/         tamnica, dan/noć, vreme, stanje sveta, jazbine
```

---

## Arhitektura

- **Podaci u ScriptableObject-ima.** Statistike igrača, entiteta, resursa, predmeta, prodavnica, recepata, questova i nadogradnji su asseti u `Assets/Data`. Kod čita vrednosti iz njih i ne drži brojeve za balans.
- **Interfejsi u `Core.Interfaces`:** `IDamageable`, `IInteractable`, `ILevelData`, `ILoadStatsResource`, `ILoadingStatsPlayer`. Šteta ide kroz `HitInfo` (`Core.Combat`).
- **Komponente su male i jednonamenske.** Igrač je `PlayerController` sa delovima `PlayerMovement`, `PlayerCombat`, `PlayerBlock`, `PlayerHealth`, `PlayerEnergy`, `PlayerResource`, `PlayerInventory` i ostalim.
- **Događaji umesto polling-a.** Sistemi se pretplate na C# događaje (`OnHealthChanged`, `OnResourceChanged`, `DialogueStarted`…) u `OnEnable` i odjave u `OnDisable`.
- **Singletoni samo za servise scene:** `GameManager`, `DialogueManager`, `ShopManager`, `CraftingManager`, `AudioManager`, `DungeonLevelsUI`, `PlayerController`. Šablon je `Instance` sa `private set`, a duplikat se uništava u `Awake`.
- **Bootstrap.** `Phase1Bootstrap` (`RuntimeInitializeOnLoad`) pravi servise i runtime UI (statusni HUD, poruke, quest tracker, boss traka, oznaka leša), pa scena ne mora ručno da se povezuje.
- **UI:**
  - Paneli koje treba ručno raspoređivati su prefabi u `Prefabs/UI` i stoje na `Canvas - UI` (Screen Space Overlay, sort order 100).
  - Runtime UI pravi `RuntimeUIFactory` na svojim canvas-ima (sort order 8–60), ispod panela.
  - Prozori koji traže klik (nadogradnja) imaju sort order 120.
- **Animacije entiteta:** telo je dete „Visual“ (SpriteRenderer + Animator). `EntityAnimator` na korenu pušta stanja po imenu (`Idle`, `Walk`, `Run`, `Attack`, `AttackRanged`, `AttackCharge`, `AttackSlam`, `Death`); stanje koje vrsta nema pada na sledeće (Run → Walk → Idle, Attack* → Attack). `DungeonMobAI` sam okreće sprajt i javlja koji napad radi, životinje okreće `EntityAnimator`. Pri smrti telo se odvaja kao `EntityCorpse`, odigra `Death` (ili samo izbledi) i nestane. Strana na koju gleda art je polje `Sprite Faces Right`.
- **Save:** `SaveManager` piše JSON atomski (tmp → replace, `.bak` kopija). Šema ima `SchemaVersion` (trenutno 5). Kad se šema promeni, verzija raste, a stari save se učitava sa podrazumevanim vrednostima.

---

## Pravila projekta

### Kod
1. **Namespace prati sloj, ne folder do kraja:** `Core.*`, `Data.*`, `Entities`, `Environment.*`, `Combat.*`, `UI.*`, `SaveSystem`, `Managers`, `GameAudio`. Gameplay sistemi su u `Gameplay.*`, a to važi i za `Player/*` (`Gameplay.Player`), `World/Dungeon` (`Gameplay.Dungeon`) i `Environment/Resources` (`Gameplay.Resources`). Svaka skripta je u nekom namespace-u.
2. **Imena:** klase, metode i svojstva su `PascalCase`. Privatna polja su `_camelCase`. Konstante su `PascalCase`. ScriptableObject klase imaju sufiks `SO`.
3. **Inspector:** `[SerializeField] private` umesto `public` polja. Za javni pristup koristi se svojstvo (`[field: SerializeField] public X Y { get; private set; }`). Polja se grupišu sa `[Header]`, a nejasna dobijaju `[Tooltip]`.
4. **Događaji:** pretplata u `OnEnable`, odjava u `OnDisable`, uvek u paru. Pre pristupa singletonu proverava se `null`.
5. **Bez magičnih brojeva za balans:** sve što se štimuje ide u SO ili u `[SerializeField]` sa podrazumevanom vrednošću.
6. **Komentari i imena u kodu su na engleskom.** XML `<summary>` se piše za javne klase i nejasne metode.
7. **Bez zakomentarisanog koda i praznih Unity metoda.** Izuzetak je kod koji je namerno ostavljen za kasnije, uz komentar koji kaže zašto.
8. **Proveren Unity API:** Unity 6.5 je neke stare pozive označio kao zastarele (`GetInstanceID` više ne prolazi kompajliranje, `FindObjectOfType` daje upozorenje). Koriste se `FindAnyObjectByType` / `FindObjectsByType`.

### Tekst u igri
9. **Sav tekst koji igrač vidi je na srpskom, latinicom, ekavicom** (poruke, imena predmeta, dijalozi, UI). Valuta je *groš*, ruda je *gvožđe* (ne „željezo“), prodavnica je *prodavnica* (ne „trgovina“).

### Art
10. **Sav art je pixel art:** sprajtovi se uvoze sa *Filter Mode: Point (no filter)* i *Compression: None*. Stari klipovi u `Assets/Animations/Unused` se ne koriste; klipovi i kontroleri koje igra koristi su u `Assets/Animations`.

### Rad na projektu
11. **Faza po faza.** Sledeća faza počinje tek kad se prethodna proveri u Play Mode. Ništa iz kasnijih faza i backloga ne ulazi ranije.
12. **Refaktor ne dodaje funkcije.** Sve što se primeti usput prvo se dogovori.
13. **Editor alati umesto ručnog klikanja.** Kad nešto treba podesiti u sceni, pravi se meni stavka „Slavic Lands → …“ koja se pokreće jednim klikom i sme da se pokrene više puta bez štete. Jednokratni alati se brišu kad posluže.
14. **Git:** commit i push se rade po fazama, na `main`, sa kratkom porukom na engleskom („Phase N: …“). Ne commit-uje se `Library/`, `Temp/`, `Logs/` ni lični fajlovi.
15. **Taskovi su na ClickUp-u** (lista *Slavic Lands*) i ažuriraju se uz rad.

---

## Editor alati

| Meni | Šta radi |
|---|---|
| Slavic Lands → World → Create Den / Burrow / Nest | Jazbine za vukove, medvede, zečeve, jelene, orlove |
| Slavic Lands → World → Create Herb | Lekovita biljka na sredini Scene prozora |
| Slavic Lands → World → Create Shrine – … | Svetilište (Dažbog, Veles, Perun, Živa) na sredini Scene prozora |
| Slavic Lands → Debug → … | Test resursi (i trofeji), ubij igrača, reset sveta (Play Mode) |
| Tools → Setup Shop Assets / Setup Shop Scene & UI | Stari alati za prodavnicu. **Ne pokretati**: pregaze podešavanja iz Faze 3. |

Alati „World“ rade sa otvorenom `Village` scenom. Posle postavljanja scenu treba sačuvati (Ctrl+S).
