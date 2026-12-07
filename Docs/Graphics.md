# Grafica: stilul „insule plutitoare”

Scop: jocul să arate ca imaginea de referință trimisă: insule cu iarbă verde și maluri de pământ în straturi,
în apă turcoaz cu spumă albă la mal, stânci gri, copaci rotunzi, flori, garduri și pari de lemn, munți albaștri în ceață.

Totul e generat din cod (fără modele sau texturi descărcate), deci nu trebuie importat nimic.
Branch-ul `visual-style` pornește din `levels-2-3`.

## Ce a fost verificat și ce nu

| Verificare | Rezultat |
|---|---|
| Runtime, editor, co-op, setările Android și testele se compilează | Da, 0 erori |
| Geometria generată (`StyleGeometryTests`, 50 de teste): nicio față întoarsă pe dos, normalele corecte, iarba nu iese peste marginea platformei (nu pari că stai în aer), nimic nu se ridică peste suprafața pe care calci, pluta nu iese peste platforma mobilă, mesh-urile încap în index de 16 biți | 144/144 teste trec |
| Testele prind greșeli: am întors intenționat fețele și am stricat colțurile, au picat 15 și 1 teste, apoi am pus codul la loc | Da |
| Previzualizare: aceeași geometrie și aceleași culori, randate în browser (three.js), nu în Unity — vezi imaginile atașate | Da |
| Jocul rulat în Unity / pe telefon | **Nu.** Unity nu poate rula în mediul meu; lumina și umbrele din Unity vor arăta puțin diferit de previzualizare |

## Ce se schimbă în joc

*Versiunea 2 (după „vreau mai aproape de poză”):* iarbă groasă cu margine rotunjită, maluri în straturi care ies una peste alta,
stânci rotunjite și netede, poduri din scânduri cu balustradă de frânghie (se întind odată cu podul), porți din scânduri între doi
bușteni, steaguri galbene la checkpoint-uri și la finish, insule care plutesc în aer, bușteni culcați, post-processing
(tonemapping Neutral, saturație +14, contrast +8, bloom slab 0.3, vignetă 0.16).

- **Platformele** devin insule: iarbă cu margine rotunjită, maluri de pământ în dungi până în apă, spumă albă și stânci la bază.
  Coliziunile rămân **exact** aceleași (se ascunde doar cutia vizibilă). Platformele lipite (coridoare) arată ca o singură bucată de pământ.
- **Pragurile** (de pe platforme) au aceeași iarbă și pământ, fără apă.
- **Apă** turcoaz cu model de lumină care se mișcă încet. Dacă **cazi în apă** revii la checkpoint (înainte: la −15 m, acum la −6.2 m).
- **Pereții de lângă uși** devin garduri de pari ascuțiți care stau în apă.
- **Platformele mobile** devin plute din bușteni.
- **Ușile** sunt porți din scânduri între doi bușteni; **podurile** sunt din scânduri cu balustradă de frânghie, cu stâlpi la capete.
- **Plăcile, checkpoint-urile și finish-ul** își păstrează culorile (portocaliu, albastru, galben), ca să se vadă clar ce e important.
- **Decor**: flori și fire de iarbă pe margini (nu pe plăci, uși sau checkpoint-uri); în jurul nivelului 14 insule cu copaci, tufișuri,
  ciuperci și garduri. Sunt la cel puțin 18 m de orice loc pe care calci, deci nu pot fi folosite ca scurtătură, și nu au coliziune.
- **Cer** albastru, ceață deschisă la orizont, munți albaștri departe, soare cald cu umbre moi.
- **Meniul principal**: în spate e o insulă cu copaci și vecinele ei, iar camera se rotește încet în jurul lor. Titlul are contur închis, ca să se citească pe cer.

## Optimizare pentru telefon

- Tot decorul folosește **un singur material** (o textură mică de 32×32 cu culori); fiecare vârf de mesh „arată” spre culoarea lui. Asta înseamnă puține draw call-uri.
- Decorul e **static** (static batching), fără coliziuni; munții nu fac umbre.
- Copacii au ~400 de vârfuri, mesh-urile încap în index de 16 biți.
- Ceața ascunde marginea lumii, iar camera vede până la 320 m.
- Dacă pe telefoane slabe e greu: scade numărul de insule decorative (`count: 14` în `VisualStyle.ApplyToLevel`) sau pune
  `Shadow Distance` mai mic în URP Asset.

## Cum aplici

1. Fă pull la branch-ul `visual-style`.
2. **Echo Run > Milestone 5 > Build Online Co-op** (sau **Milestone 4 > Build Menus and Tutorial Level**). Stilul se aplică automat pe
   toate nivelurile și pe meniu. Se creează `Assets/Art/Style/` (paleta, modelul apei, materialele `M_Style`, `M_Water`, `M_Sky`).
3. Play din `MainMenu`.

## Setări pe care le poți schimba

- **Culorile**: `Assets/Editor/VisualStyle.cs` > `ColourOf` (iarbă, pământ, stânci, lemn, frunze, munți...). Rulează din nou meniul de build.
- **Nivelul apei** și înălțimea la care cazi: `VisualStyle.WaterY` (−5) și `KillHeight` (−6.2).
- **Apa**: `M_Water` (Smoothness 0.8 = luciu); viteza de mișcare a modelului: componenta **Water Surface** pe obiectul `Scenery/Water`.
- **Lumina**: `Directional Light` (culoare caldă, intensitate 1.25, umbre Soft); ceața și lumina ambientală în **Window > Rendering > Lighting > Environment**.
- **Meniul**: componenta **Menu Camera Orbit** pe `Main Camera` (raza, înălțimea, viteza).

## Fișiere

Noi:
- `Assets/Scripts/Visuals/StyleGeometry.cs` — generează insulele, stâncile, copacii, florile, iarba, ciupercile, stâlpii, gardurile de pari, plutele și munții (matematică pură, testată).
- `Assets/Scripts/Visuals/WaterSurface.cs` — mișcă încet modelul apei (fără alocări pe cadru).
- `Assets/Scripts/Visuals/MenuCameraOrbit.cs` — camera meniului care se rotește.
- `Assets/Editor/VisualStyle.cs` — aplică stilul pe scene: paletă, materiale, cer, ceață, lumină, insule, decor, apă.
- `Assets/Tests/EditMode/StyleGeometryTests.cs`.

Modificate:
- `Assets/Editor/Milestone4Setup.cs` — aplică stilul pe fiecare nivel și pe meniu; contur la titlu.

## Probleme cunoscute

- Nimic nu a fost văzut în Unity. De verificat mai ales: umbrele pe insule, cât de tare se vede modelul apei, culorile după tonemapping-ul URP.
- Post-processing-ul se configurează prin reflecție (după numele tipurilor URP), fiindcă verificarea mea de compilare nu are pachetul URP. Dacă un tip nu e găsit, apare un warning în Consolă și pasul e sărit. Se poate regla din `Assets/Art/Style/PP_Style.asset`; pe telefoane slabe poți dezactiva Bloom acolo.
- O copie 1:1 a imaginii nu e posibilă doar din cod: imaginea e făcută cu modele lucrate manual.
- Personajul (stickman-ul) nu s-a schimbat.
- Florile și firele de iarbă nu au coliziune: treci prin ele (e intenționat).

## Checklist de testare

- [ ] Build-ul scenelor merge fără erori în Consolă; apare `Assets/Art/Style/`.
- [ ] Nicio textură roz (dacă vezi roz, URP nu e activ în proiect).
- [ ] Tutorial, nivelul 2 și nivelul 3: platformele arată ca insule, marginea ierbii se potrivește cu locul unde cazi.
- [ ] Coridoarele lipite de platforme arată ca o singură bucată (fără dungi care pâlpâie).
- [ ] Căzut în apă: revii la checkpoint, fără să vezi camera sub apă.
- [ ] Platformele mobile arată ca plute și te duc ca înainte.
- [ ] Gardurile de pari stau lângă uși; nu poți trece pe lângă ele.
- [ ] Podul de scânduri se întinde și se retrage odată cu podul (scândurile se văd corect când e întins).
- [ ] Poarta din scânduri urcă și coboară cu ușa.
- [ ] Post-processing: în Consolă nu apar warning-uri „not found”; culorile sunt vii, nu arse.
- [ ] Meniul: insulele se văd în spate, camera se rotește, titlul și butoanele se citesc.
- [ ] Pe telefon (build Development): FPS-ul din colț rămâne aproape de 60 (sau 30 pe telefoane slabe).
