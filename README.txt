# GLSL Viewer - Visualizzatore Shader Shadertoy

## Descrizione
Questo programma carica ed esegue shader in **sintassi Shadertoy** in modalità full screen usando OpenTK e OpenGL 4.1.

## Requisiti
- Visual Studio 2022
- .NET 8.0 SDK
- Windows (per l'esecuzione)

## Come usare

### 1. Aprire il progetto
- Apri il file `GLSLViewer.sln` con Visual Studio 2022

### 2. Ripristinare i pacchetti NuGet
Visual Studio dovrebbe ripristinare automaticamente il pacchetto OpenTK. Se non lo fa:
- Tasto destro sulla soluzione → "Restore NuGet Packages"

### 3. Compilare ed eseguire
- Premi F5 o clicca su "Start" per compilare ed eseguire
- L'applicazione partirà in modalità full screen

### 3b. Compilare come SINGLE-FILE (OPZIONALE)
Se vuoi creare un eseguibile standalone con tutti i riferimenti incorporati:
- Esegui il file `Compila-SingleFile.bat` 
- Oppure leggi `COMPILAZIONE-SINGLEFILE.txt` per istruzioni dettagliate
- Troverai l'eseguibile completo nella cartella `publish`

### 4. Controlli
- **Muovi il mouse**: Chiude l'applicazione (movimento di almeno 5 pixel)
- **ESC**: Metodo alternativo per chiudere l'applicazione

## Personalizzare gli shader

### File shader:
- `shadertoy.glsl`: **Il tuo shader in sintassi Shadertoy** - Modifica questo file!
- `shader.vert`: Vertex shader (non serve modificarlo)

### Sintassi Shadertoy
Gli shader devono usare la funzione:
```glsl
void mainImage(out vec4 fragColor, in vec2 fragCoord)
{
    // Il tuo codice qui
    fragColor = vec4(colore, 1.0);
}
```

### Uniform disponibili:
- `iTime`: Tempo trascorso in secondi (float)
- `iResolution`: Risoluzione dello schermo (vec3) - usa .xy per larghezza e altezza
- `iMouse`: Posizione del mouse (vec4) - attualmente non implementato
- `fragCoord`: Coordinate pixel da (0,0) a (width, height)

### Esempio base:
```glsl
void mainImage(out vec4 fragColor, in vec2 fragCoord)
{
    vec2 uv = fragCoord / iResolution.xy;
    vec3 col = vec3(uv.x, uv.y, 0.5 + 0.5 * sin(iTime));
    fragColor = vec4(col, 1.0);
}
```

### Dove trovare shader:
Puoi copiare shader da **Shadertoy.com** e usarli direttamente!
1. Vai su https://www.shadertoy.com
2. Scegli uno shader che ti piace
3. Copia il codice della funzione `mainImage`
4. Incollalo in `shadertoy.glsl`
5. Ricompila ed esegui!

## Note tecniche
- Il programma converte automaticamente la sintassi Shadertoy in GLSL standard
- Le coordinate `fragCoord` sono in pixel, proprio come su Shadertoy
- Gli shader vengono compilati al runtime
- Eventuali errori di compilazione shader vengono stampati nella console
- **I file PDB (simboli di debug) sono incorporati nell'eseguibile** - nessun file .pdb separato
- Uscita automatica quando il mouse viene mosso (evita blocchi in full screen)

## Struttura del progetto
```
GLSLViewer/
├── GLSLViewer.sln       # File soluzione Visual Studio
├── GLSLViewer.csproj    # File progetto
├── Program.cs           # Codice principale C#
├── shader.vert          # Vertex shader (non modificare)
├── shadertoy.glsl       # IL TUO SHADER SHADERTOY (modifica questo!)
└── README.txt           # Questo file
```

## Risoluzione problemi

### L'applicazione non parte
- Verifica che .NET 8.0 SDK sia installato
- Verifica che i pacchetti NuGet siano stati ripristinati

### Errori di compilazione shader
- Controlla la console per vedere l'errore specifico
- Verifica che il codice usi la sintassi Shadertoy corretta
- Assicurati di avere la funzione `mainImage`

### Schermo nero
- Controlla la console per eventuali errori
- Verifica che shadertoy.glsl contenga codice valido

### Prestazioni basse
- Semplifica lo shader
- Riduci la risoluzione modificando ClientSize in Program.cs

## Crediti
- Creato con OpenTK - https://opentk.net/
- Compatibile con Shadertoy.com
