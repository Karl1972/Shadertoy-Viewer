using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace GLSLViewer
{
    public class GLSLWindow : GameWindow
    {
        private int _vertexShader;
        private int _fragmentShader;
        private int _shaderProgram;
        private int _vao;
        private int _vbo;
        private float _time = 0.0f;
        private int _frameCounter = 0;   

        // Tracciamento movimento mouse per uscita
        private bool _mouseInitialized = false;
        private Vector2 _initialMousePosition;

        // Stato mouse per uniforme iMouse (compatibilità Shadertoy)
        private bool _mouseButtonDown = false;
        private Vector4 _iMouseValue = Vector4.Zero;

        private readonly float[] _vertices = {
            // Posizioni          // Coordinate texture
            -1.0f, -1.0f, 0.0f,  0.0f, 0.0f,
             1.0f, -1.0f, 0.0f,  1.0f, 0.0f,
             1.0f,  1.0f, 0.0f,  1.0f, 1.0f,
            -1.0f, -1.0f, 0.0f,  0.0f, 0.0f,
             1.0f,  1.0f, 0.0f,  1.0f, 1.0f,
            -1.0f,  1.0f, 0.0f,  0.0f, 1.0f
        };

        // Metodo migliorato per convertire codice Shadertoy in GLSL standard
        // Supporta tutti gli uniform e le funzionalità descritte nella documentazione Shadertoy

        private string WrapShadertoyCode(string shadertoyCode)
        {
            // Crea un wrapper completo che converte la sintassi Shadertoy in GLSL standard
            string wrapper = @"#version 410 core

in vec2 fragCoord;
out vec4 FragColor;

// ========================================
// Shadertoy Uniforms - Tutti gli input standard
// ========================================

// Viewport resolution (z is pixel aspect ratio, usually 1.0)
uniform vec3 iResolution;

// Current time in seconds
uniform float iTime;

// Time it takes to render a frame, in seconds
uniform float iTimeDelta;

// Current frame number
uniform int iFrame;

// Number of frames rendered per second
uniform float iFrameRate;

// Mouse position: xy = current pixel coords (if LMB is down), zw = click pixel
uniform vec4 iMouse;

// Year, month, day, time in seconds in .xyzw
uniform vec4 iDate;

// Sound sample rate (typically 44100)
uniform float iSampleRate;

// Time for each channel (if video or sound), in seconds
uniform float iChannelTime[4];

// Input texture resolution for each channel
uniform vec3 iChannelResolution[4];

// Sampler for input textures (iChannel0, iChannel1, iChannel2, iChannel3)
uniform sampler2D iChannel0;
uniform sampler2D iChannel1;
uniform sampler2D iChannel2;
uniform sampler2D iChannel3;

// ========================================
// Codice Shadertoy dell'utente
// ========================================

" + shadertoyCode + @"

// ========================================
// Entry point - Converte da GLSL standard a Shadertoy
// ========================================

void main()
{
    // Converti le coordinate da [0,1] a coordinate pixel Shadertoy
    // fragCoord in input è normalizzato [0,1], Shadertoy si aspetta pixel [0, width]
    vec2 pixelCoord = fragCoord * iResolution.xy;
    
    // Chiama la funzione mainImage dell'utente
    mainImage(FragColor, pixelCoord);
}
";
            return wrapper;
        }

        public GLSLWindow(GameWindowSettings gameWindowSettings, NativeWindowSettings nativeWindowSettings)
            : base(gameWindowSettings, nativeWindowSettings)
        {
        }

        protected override void OnLoad()
        {
            base.OnLoad();
            CursorState = CursorState.Hidden;
            GL.ClearColor(0.0f, 0.0f, 0.0f, 1.0f);

            // Carica gli shader con gestione errori
            string vertexShaderSource;
            string shadertoyCode;

            try
            {
                vertexShaderSource = File.ReadAllText("shader.vert");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERRORE: Impossibile caricare shader.vert: {ex.Message}");
                Console.WriteLine("Assicurati che il file shader.vert sia nella stessa directory dell'eseguibile.");
                Console.WriteLine("Premi un tasto per uscire...");
                Console.ReadKey();
                Close();
                return;
            }

            try
            {
                shadertoyCode = File.ReadAllText("shadertoy.glsl");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERRORE: Impossibile caricare shadertoy.glsl: {ex.Message}");
                Console.WriteLine("Assicurati che il file shadertoy.glsl sia nella stessa directory dell'eseguibile.");
                Console.WriteLine("Premi un tasto per uscire...");
                Console.ReadKey();
                Close();
                return;
            }

            string fragmentShaderSource = WrapShadertoyCode(shadertoyCode);

            // Compila vertex shader
            _vertexShader = GL.CreateShader(ShaderType.VertexShader);
            GL.ShaderSource(_vertexShader, vertexShaderSource);
            GL.CompileShader(_vertexShader);

            GL.GetShader(_vertexShader, ShaderParameter.CompileStatus, out int vertexSuccess);
            if (vertexSuccess == 0)
            {
                string infoLog = GL.GetShaderInfoLog(_vertexShader);
                Console.WriteLine($"ERRORE CRITICO: Compilazione vertex shader fallita:\n{infoLog}");
                Console.WriteLine("Premi un tasto per uscire...");
                Console.ReadKey();
                Close();
                return;
            }

            // Compila fragment shader
            _fragmentShader = GL.CreateShader(ShaderType.FragmentShader);
            GL.ShaderSource(_fragmentShader, fragmentShaderSource);
            GL.CompileShader(_fragmentShader);

            GL.GetShader(_fragmentShader, ShaderParameter.CompileStatus, out int fragmentSuccess);
            if (fragmentSuccess == 0)
            {
                string infoLog = GL.GetShaderInfoLog(_fragmentShader);
                Console.WriteLine($"ERRORE CRITICO: Compilazione fragment shader fallita:\n{infoLog}");
                Console.WriteLine("Premi un tasto per uscire...");
                Console.ReadKey();
                Close();
                return;
            }

            // Crea il programma shader
            _shaderProgram = GL.CreateProgram();
            GL.AttachShader(_shaderProgram, _vertexShader);
            GL.AttachShader(_shaderProgram, _fragmentShader);
            GL.LinkProgram(_shaderProgram);

            GL.GetProgram(_shaderProgram, GetProgramParameterName.LinkStatus, out int linkSuccess);
            if (linkSuccess == 0)
            {
                string infoLog = GL.GetProgramInfoLog(_shaderProgram);
                Console.WriteLine($"ERRORE CRITICO: Linking programma shader fallito:\n{infoLog}");
                Console.WriteLine("Premi un tasto per uscire...");
                Console.ReadKey();
                Close();
                return;
            }

            // Pulizia shader dopo il linking
            GL.DetachShader(_shaderProgram, _vertexShader);
            GL.DetachShader(_shaderProgram, _fragmentShader);
            GL.DeleteShader(_vertexShader);
            GL.DeleteShader(_fragmentShader);

            // Configura VAO e VBO
            _vao = GL.GenVertexArray();
            GL.BindVertexArray(_vao);

            _vbo = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
            GL.BufferData(BufferTarget.ArrayBuffer, _vertices.Length * sizeof(float), _vertices, BufferUsageHint.StaticDraw);

            // Posizione
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);

            // Coordinate texture
            GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 3 * sizeof(float));
            GL.EnableVertexAttribArray(1);

            GL.BindVertexArray(0);

            Console.WriteLine("Shader caricati con successo!");
            Console.WriteLine("Muovi il mouse per uscire (oppure premi ESC)");
        }

        // Metodo OnRenderFrame migliorato che passa TUTTI gli uniform Shadertoy
        // Sostituisci il tuo OnRenderFrame attuale con questo

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            _time += (float)args.Time;

            GL.Clear(ClearBufferMask.ColorBufferBit);
            GL.UseProgram(_shaderProgram);

            // ========================================
            // Passa tutti gli uniform Shadertoy
            // ========================================

            // iResolution (vec3): risoluzione viewport + aspect ratio
            int resolutionLocation = GL.GetUniformLocation(_shaderProgram, "iResolution");
            if (resolutionLocation != -1)
                GL.Uniform3(resolutionLocation, (float)Size.X, (float)Size.Y, 1.0f);

            // iTime (float): tempo corrente in secondi
            int timeLocation = GL.GetUniformLocation(_shaderProgram, "iTime");
            if (timeLocation != -1)
                GL.Uniform1(timeLocation, _time);

            // iTimeDelta (float): tempo per renderizzare un frame
            int timeDeltaLocation = GL.GetUniformLocation(_shaderProgram, "iTimeDelta");
            if (timeDeltaLocation != -1)
                GL.Uniform1(timeDeltaLocation, (float)args.Time);

            // iFrame (int): numero frame corrente
            int frameLocation = GL.GetUniformLocation(_shaderProgram, "iFrame");
            if (frameLocation != -1)
                GL.Uniform1(frameLocation, _frameCounter);
            _frameCounter++;

            // iFrameRate (float): FPS
            int frameRateLocation = GL.GetUniformLocation(_shaderProgram, "iFrameRate");
            if (frameRateLocation != -1)
            {
                float frameRate = (float)args.Time > 0.0f ? 1.0f / (float)args.Time : 60.0f;
                GL.Uniform1(frameRateLocation, frameRate);
            }

            // iMouse (vec4): posizione mouse
            int mouseLocation = GL.GetUniformLocation(_shaderProgram, "iMouse");
            if (mouseLocation != -1)
            {
                GL.Uniform4(mouseLocation, _iMouseValue);
            }

            // iDate (vec4): anno, mese, giorno, secondi
            int dateLocation = GL.GetUniformLocation(_shaderProgram, "iDate");
            if (dateLocation != -1)
            {
                DateTime now = DateTime.Now;
                float secondsInDay = (float)(now.Hour * 3600 + now.Minute * 60 + now.Second + now.Millisecond / 1000.0);
                GL.Uniform4(dateLocation, (float)now.Year, (float)now.Month, (float)now.Day, secondsInDay);
            }

            // iSampleRate (float): sample rate audio (tipicamente 44100)
            int sampleRateLocation = GL.GetUniformLocation(_shaderProgram, "iSampleRate");
            if (sampleRateLocation != -1)
                GL.Uniform1(sampleRateLocation, 44100.0f);

            // iChannelTime[4] (float array): tempo per ogni canale
            int channelTimeLocation = GL.GetUniformLocation(_shaderProgram, "iChannelTime");
            if (channelTimeLocation != -1)
            {
                float[] channelTimes = { 0.0f, 0.0f, 0.0f, 0.0f };
                GL.Uniform1(channelTimeLocation, 4, channelTimes);
            }

            // iChannelResolution[4] (vec3 array): risoluzione per ogni canale
            int channelResolutionLocation = GL.GetUniformLocation(_shaderProgram, "iChannelResolution");
            if (channelResolutionLocation != -1)
            {
                float[] channelResolutions = {
            512.0f, 512.0f, 1.0f,  // Channel 0
            512.0f, 512.0f, 1.0f,  // Channel 1
            512.0f, 512.0f, 1.0f,  // Channel 2
            512.0f, 512.0f, 1.0f   // Channel 3
        };
                GL.Uniform3(channelResolutionLocation, 4, channelResolutions);
            }

            // iChannel0-3 (sampler2D): texture input (non implementate per ora, ma disponibili)
            // Se vuoi usarle, dovrai caricare texture e bindarle qui

            // Disegna
            GL.BindVertexArray(_vao);
            GL.DrawArrays(PrimitiveType.Triangles, 0, 6);

            SwapBuffers();
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            // Inizializza la posizione del mouse al primo frame
            if (!_mouseInitialized)
            {
                _initialMousePosition = new Vector2(MouseState.X, MouseState.Y);
                _mouseInitialized = true;
                return;
            }

            // Aggiorna iMouse secondo la specifica Shadertoy
            // Y è invertito (0 in basso, altezza in alto)
            float mouseX = MouseState.X;
            float mouseY = Size.Y - MouseState.Y;

            if (MouseState.IsButtonDown(MouseButton.Left))
            {
                if (!_mouseButtonDown)
                {
                    // Primo click - salva posizione iniziale in zw
                    _iMouseValue.Z = mouseX;
                    _iMouseValue.W = mouseY;
                    _mouseButtonDown = true;
                }
                // Aggiorna posizione corrente in xy mentre il pulsante è premuto
                _iMouseValue.X = mouseX;
                _iMouseValue.Y = mouseY;
            }
            else
            {
                if (_mouseButtonDown)
                {
                    // Pulsante rilasciato - inverti il segno di zw per indicare "rilasciato"
                    _iMouseValue.Z = -Math.Abs(_iMouseValue.Z);
                    _iMouseValue.W = -Math.Abs(_iMouseValue.W);
                    _mouseButtonDown = false;
                }
            }

            // Calcola il movimento del mouse per uscita automatica
            Vector2 currentMousePosition = new Vector2(MouseState.X, MouseState.Y);
            float mouseDelta = Vector2.Distance(currentMousePosition, _initialMousePosition);

            // Se il mouse si è mosso di almeno 10 pixel, esci
            // Soglia aumentata per evitare uscite accidentali su schermi ad alta risoluzione
            if (mouseDelta > 10.0f)
            {
                Console.WriteLine("Movimento del mouse rilevato. Uscita...");
                Close();
            }

            // Premi ESC per uscire (opzione alternativa)
            if (KeyboardState.IsKeyDown(Keys.Escape))
            {
                Close();
            }
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);
            GL.Viewport(0, 0, Size.X, Size.Y);
        }

        protected override void OnUnload()
        {
            base.OnUnload();

            GL.DeleteBuffer(_vbo);
            GL.DeleteVertexArray(_vao);
            GL.DeleteProgram(_shaderProgram);
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            var nativeWindowSettings = new NativeWindowSettings()
            {
                ClientSize = new Vector2i(1920, 1080),
                Title = "GLSL Viewer - Muovi il mouse per uscire",
                WindowBorder = WindowBorder.Hidden,
                WindowState = WindowState.Fullscreen,
                StartVisible = true,
                API = ContextAPI.OpenGL,
                APIVersion = new Version(4, 1),
                Profile = ContextProfile.Core
            };

            using (var window = new GLSLWindow(GameWindowSettings.Default, nativeWindowSettings))
            {
                window.Run();
            }
        }
    }
}
