using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text;

[assembly: SupportedOSPlatform("browser")]

namespace Janhyang.Web
{
    // ISurface 드로우 명령을 문자열 버퍼에 배치 수집해 JS로 프레임당 1회 전송
    sealed class WebSurface : ISurface
    {
        readonly StringBuilder sb = new StringBuilder(16384);
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public void Reset()
        {
            sb.Length = 0;
        }

        public string Flush()
        {
            return sb.ToString();
        }

        static string F(float v)
        {
            return v.ToString("0.##", Inv);
        }

        public void Fill(float x, float y, float w, float h, int rgb, int alpha)
        {
            if (w <= 0 || h <= 0 || alpha <= 0) return;
            sb.Append("F\t").Append(F(x)).Append('\t').Append(F(y)).Append('\t')
              .Append(F(w)).Append('\t').Append(F(h)).Append('\t')
              .Append(rgb & 0xFFFFFF).Append('\t').Append(alpha).Append('\n');
        }

        public void Line(float x1, float y1, float x2, float y2, int color, float width)
        {
            sb.Append("L\t").Append(F(x1)).Append('\t').Append(F(y1)).Append('\t')
              .Append(F(x2)).Append('\t').Append(F(y2)).Append('\t')
              .Append(color & 0xFFFFFF).Append('\t').Append(F(width)).Append('\n');
        }

        public void Text(string value, float x, float y, float w, float h, float size, int color, bool bold, int align)
        {
            if (string.IsNullOrEmpty(value)) return;
            string safe = value.Replace("\\", "\\\\").Replace("\t", " ").Replace("\r", "").Replace("\n", "\\n");
            sb.Append("T\t").Append(F(x)).Append('\t').Append(F(y)).Append('\t')
              .Append(F(w)).Append('\t').Append(F(h)).Append('\t')
              .Append(F(size)).Append('\t').Append(color & 0xFFFFFF).Append('\t')
              .Append(bold ? '1' : '0').Append('\t').Append(align).Append('\t')
              .Append(safe).Append('\n');
        }

        public void Image(float x, float y, float w, float h)
        {
            sb.Append("I\t").Append(F(x)).Append('\t').Append(F(y)).Append('\t')
              .Append(F(w)).Append('\t').Append(F(h)).Append('\n');
        }

        public void Art(float x, float y, float w, float h)
        {
            sb.Append("A\t").Append(F(x)).Append('\t').Append(F(y)).Append('\t')
              .Append(F(w)).Append('\t').Append(F(h)).Append('\n');
        }
    }

    // JavaScript <-> .NET WebAssembly 고속 상호운용 브리지
    public static partial class WebBridge
    {
        const int WorldW = 640;
        const int WorldH = 360;

        static Client game;
        static WebSurface surface;
        static byte[] rgbaPixels;
        static float[] audioStereo;
        static byte[] audioBytes;
        static double fpsAccum;
        static int fpsFrames;

        [JSImport("uploadFrame", "main.js")]
        internal static partial void UploadFrame([JSMarshalAs<JSType.MemoryView>] Span<byte> rgba);

        [JSImport("flushUi", "main.js")]
        internal static partial void FlushUi(string commands);

        [JSImport("pushAudio", "main.js")]
        internal static partial void PushAudio([JSMarshalAs<JSType.MemoryView>] Span<byte> pcmFloatBytes);

        [JSImport("saveStorage", "main.js")]
        internal static partial void SaveStorage(string key, string value);

        [JSImport("loadStorage", "main.js")]
        internal static partial string LoadStorage(string key);

        [JSImport("copyClipboard", "main.js")]
        internal static partial void CopyClipboard(string text);

        public static void Main()
        {
            // 초기화는 JS에서 모듈 바인딩 완료 후 Init() 호출로 수행
        }

        [JSExport]
        public static void Init()
        {
            game = new Client(WorldW, WorldH);
            surface = new WebSurface();
            rgbaPixels = new byte[WorldW * WorldH * 4];
            audioStereo = new float[2048];
            audioBytes = new byte[audioStereo.Length * 4];

            // 내장 재질 아틀라스 및 낙조의 종루 스카이맵 로드
            var asm = typeof(WebBridge).Assembly;
            using (var s = asm.GetManifestResourceStream("Janhyang.Materials"))
                if (s != null)
                    using (var r = new BinaryReader(s))
                        game.Scene.SetMaterials(r.ReadBytes(131072));
            using (var s = asm.GetManifestResourceStream("Janhyang.BellSky"))
                if (s != null)
                    using (var r = new BinaryReader(s))
                        game.Scene.SetBellSky(r.ReadBytes(1536 * 512 * 3));

            // 브라우저 localStorage에서 프로필(잔향석·업그레이드·업적·검 테마) 및 설정 복원
            string profRaw = LoadStorage("janhyang.profile.v3");
            if (!string.IsNullOrEmpty(profRaw))
                game.Profile.Deserialize(profRaw);
            game.Profile.OnPersist = delegate (string data) { SaveStorage("janhyang.profile.v3", data); };
            game.Scene.Theme = game.Profile.ActiveTheme;

            int vol = ParsePref("janhyang.vol", 8);
            int sens = ParsePref("janhyang.sens", 3);
            game.LoadOptions(vol, sens);
            game.Preferences(
                ParsePref("janhyang.cap", 0) != 0,
                ParsePref("janhyang.steady", 0) != 0,
                ParsePref("janhyang.music", 1) != 0,
                ParsePref("janhyang.fov", 82),
                ParsePref("janhyang.en", 0) != 0,
                ParsePref("janhyang.fps", 0) != 0);

            game.SaveOptions = delegate (int v, int s)
            {
                SaveStorage("janhyang.vol", v.ToString(CultureInfo.InvariantCulture));
                SaveStorage("janhyang.sens", s.ToString(CultureInfo.InvariantCulture));
                SavePrefs();
            };
            game.SavePreferences = SavePrefs;
            game.Copy = CopyClipboard;
            game.Exit = delegate { game.Home(); };

            game.RenderWorld();
            UploadWorldPixels();
        }

        static int ParsePref(string key, int fallback)
        {
            string raw = LoadStorage(key);
            int v;
            return !string.IsNullOrEmpty(raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        static void SavePrefs()
        {
            if (game == null) return;
            SaveStorage("janhyang.cap", game.Captions ? "1" : "0");
            SaveStorage("janhyang.steady", game.Steady ? "1" : "0");
            SaveStorage("janhyang.music", game.Music ? "1" : "0");
            SaveStorage("janhyang.fov", game.FieldOfView.ToString(CultureInfo.InvariantCulture));
            SaveStorage("janhyang.en", Loc.English ? "1" : "0");
            SaveStorage("janhyang.fps", game.ShowFps ? "1" : "0");
        }

        static void UploadWorldPixels()
        {
            int[] src = game.Scene.Pixels;
            byte[] dst = rgbaPixels;
            int len = src.Length;
            for (int i = 0, o = 0; i < len; i++, o += 4)
            {
                int c = src[i];
                dst[o] = (byte)((c >> 16) & 255);
                dst[o + 1] = (byte)((c >> 8) & 255);
                dst[o + 2] = (byte)(c & 255);
                dst[o + 3] = 255;
            }
            UploadFrame(dst);
        }

        // 매 animationFrame마다 호출: 상태 업데이트 -> 3D 픽셀 업로드 -> UI 명령 배치 전송
        [JSExport]
        public static bool StepFrame(double dtSec, double forward, double side, bool quiet, bool block, bool mapHeld, double arrowYaw, double arrowPitch)
        {
            if (game == null) return false;
            float dt = (float)Math.Min(.08, Math.Max(.001, dtSec));

            game.MapHeld = game.InGame && mapHeld;
            if (game.InGame)
            {
                game.Net.Local.Forward = (float)forward;
                game.Net.Local.Side = (float)side;
                game.Net.Local.Quiet = quiet;
                game.Net.Local.Block = block;
                if (arrowYaw != 0 || arrowPitch != 0)
                    game.Aim((float)arrowYaw * dt * 1.9f, (float)arrowPitch * dt * 1.4f);
            }
            else
            {
                game.Net.Local.Forward = 0;
                game.Net.Local.Side = 0;
                game.Net.Local.Fire = false;
                game.Net.Local.Block = false;
            }

            game.Update(dt);

            bool needWorld = (game.Screen == ScreenId.Play && game.Net.Me != null) || game.Screen == ScreenId.Solo;
            if (needWorld)
            {
                game.RenderWorld();
                UploadWorldPixels();
            }

            fpsFrames++;
            fpsAccum += dt;
            if (fpsAccum >= .5)
            {
                game.CurrentFps = (float)(fpsFrames / fpsAccum);
                fpsFrames = 0;
                fpsAccum = 0;
            }

            surface.Reset();
            game.Paint(surface);
            FlushUi(surface.Flush());
            return game.InGame;
        }

        // Web Audio 콜백에서 호출: 24kHz 스테레오 PCM 버퍼 실시간 합성
        [JSExport]
        public static void GenerateAudio(int frameCount)
        {
            if (game == null || frameCount <= 0) return;
            int samples = frameCount * 2;
            if (audioStereo.Length != samples)
            {
                audioStereo = new float[samples];
                audioBytes = new byte[samples * 4];
            }
            game.Sound.Fill(audioStereo);
            Buffer.BlockCopy(audioStereo, 0, audioBytes, 0, audioBytes.Length);
            PushAudio(audioBytes);
        }

        [JSExport] public static bool IsInGame() { return game != null && game.InGame; }
        [JSExport] public static bool IsEditingText() { return game != null && game.EditingText; }
        [JSExport] public static bool IsOverButton(double x, double y) { return game != null && game.OverButton((float)x, (float)y); }

        [JSExport] public static void OnPointer(double x, double y) { if (game != null) game.Pointer((float)x, (float)y); }
        [JSExport] public static void OnClick(double x, double y) { if (game != null) game.Click((float)x, (float)y); }
        [JSExport] public static void OnAimDelta(double dx, double dy) { if (game != null) game.AimMouse((float)dx * .00265f, -(float)dy * .00265f); }
        [JSExport] public static void OnAttack(bool down) { if (game != null) game.Attack(down); }
        [JSExport] public static void OnGuard() { if (game != null) game.Guard(); }
        [JSExport] public static void OnDash() { if (game != null) game.Dash(); }
        [JSExport] public static void OnJump() { if (game != null) game.Jump(); }
        [JSExport] public static void OnAbility(int axis, bool down) { if (game != null) game.Ability(axis, down); }
        [JSExport] public static void OnRestore() { if (game != null) game.Restore(); }
        [JSExport] public static void OnCastFlame() { if (game != null) game.CastFlame(); }
        [JSExport] public static void OnTakeFlight() { if (game != null) game.TakeFlight(); }
        [JSExport] public static void OnWeapon(int n) { if (game != null) game.Weapon(n); }
        [JSExport] public static void OnDecoy() { if (game != null) game.Decoy(); }
        [JSExport] public static void OnCollect() { if (game != null) game.Collect(); }
        [JSExport] public static void OnMend() { if (game != null) game.Mend(); }
        [JSExport] public static void OnUseSupply() { if (game != null) game.UseSupply(); }
        [JSExport] public static void OnEsc() { if (game != null) game.Esc(); }
        [JSExport] public static void OnEnter() { if (game != null) game.Enter(); }
        [JSExport] public static void OnNavigate(int dir) { if (game != null) game.Navigate(dir); }
        [JSExport] public static void OnAppend(string s) { if (game != null) game.Append(s); }
        [JSExport] public static void OnBackspace() { if (game != null) game.Backspace(); }
        [JSExport] public static void OnClearInput() { if (game != null) game.ClearInput(); }
        [JSExport] public static void OnPauseIfPlaying()
        {
            if (game != null && game.InGame && !game.Paused)
                game.Esc();
        }
    }
}
