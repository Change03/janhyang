using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Janhyang.Desktop
{
    sealed class DesktopSurface : ISurface, IDisposable
    {
        readonly Bitmap world, cover;
        readonly Dictionary<int, Font> fonts = new Dictionary<int, Font>();
        readonly StringFormat[] formats = new StringFormat[3];
        public Graphics G;
        public DesktopSurface(Scene scene)
        {
            world = new Bitmap(scene.Width, scene.Height, PixelFormat.Format32bppRgb);
            using (var stream = typeof(DesktopSurface).Assembly.GetManifestResourceStream("Janhyang.TitleArt"))
                if (stream != null)
                    using (var artwork = new Bitmap(stream)) cover = new Bitmap(artwork);
            using (var stream = typeof(DesktopSurface).Assembly.GetManifestResourceStream("Janhyang.Materials"))
                if (stream != null)
                    using (var data = new System.IO.BinaryReader(stream)) scene.SetMaterials(data.ReadBytes(131072));
            using(var stream=typeof(DesktopSurface).Assembly.GetManifestResourceStream("Janhyang.BellSky"))
                if(stream!=null) using(var data=new System.IO.BinaryReader(stream)) scene.SetBellSky(data.ReadBytes(1536*512*3));
            for (int i = 0; i < 3; i++)
                formats[i] = new StringFormat
                {
                    Alignment = (StringAlignment)i,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter
                };
        }

        public void Load(Scene scene)
        {
            var bits = world.LockBits(new Rectangle(0, 0, world.Width, world.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            try
            {
                Marshal.Copy(scene.Pixels, 0, bits.Scan0, scene.Pixels.Length);
            }
            finally
            {
                world.UnlockBits(bits);
            }
        }

        static Color C(int rgb, int alpha)
        {
            return Color.FromArgb(alpha, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        }

        public void Fill(float x, float y, float w, float h, int rgb, int alpha)
        {
            if (w <= 0 || h <= 0)
                return;
            using (var b = new SolidBrush(C(rgb, alpha)))
                G.FillRectangle(b, x, y, w, h);
        }

        public void Line(float x1, float y1, float x2, float y2, int rgb, float width)
        {
            using (var p = new Pen(C(rgb, 255), width))
                G.DrawLine(p, x1, y1, x2, y2);
        }

        public void Text(string t, float x, float y, float w, float h, float size, int rgb, bool bold, int align)
        {
            int key = (int)(size * 10) * 2 + (bold ? 1 : 0);
            Font font;
            if (!fonts.TryGetValue(key, out font))
            {
                font = new Font("Malgun Gothic", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
                fonts[key] = font;
            }

            using (var b = new SolidBrush(C(rgb, 255)))
                G.DrawString(t, font, b, new RectangleF(x, y, w, h), formats[align]);
        }

        public void Image(float x, float y, float w, float h)
        {
            Fitted(world,x,y,w,h);
        }
        public void Art(float x, float y, float w, float h)
        {
            Fitted(cover ?? world,x,y,w,h);
        }
        void Fitted(Bitmap picture, float x, float y, float w, float h)
        {
            float scale = Math.Max(w/picture.Width,h/picture.Height), sw=w/scale, sh=h/scale;
            G.DrawImage(picture,new RectangleF(x,y,w,h),new RectangleF((picture.Width-sw)/2,(picture.Height-sh)/2,sw,sh),GraphicsUnit.Pixel);
        }

        public void Paint(Graphics g, Client client, int w, int h)
        {
            G = g;
            G.ResetTransform();
            G.Clear(Color.FromArgb(16, 22, 20));
            float scale = Math.Min(w / 1200f, h / 720f);
            if (scale <= 0)
                return;
            G.TranslateTransform((w - 1200 * scale) / 2, (h - 720 * scale) / 2);
            G.ScaleTransform(scale, scale);
            G.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            G.SmoothingMode = SmoothingMode.AntiAlias;
            G.InterpolationMode = InterpolationMode.Bilinear;
            client.Paint(this);
        }

        public void Dispose()
        {
            world.Dispose();
            if (cover != null) cover.Dispose();
            foreach (var f in fonts.Values)
                f.Dispose();
            foreach (var f in formats)
                f.Dispose();
        }
    }

    sealed class ArenaWindow : Form
    {
        [DllImport("winmm.dll")]
        static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll")]
        static extern uint timeEndPeriod(uint period);
        readonly Client game = new Client(960, 540);
        readonly DesktopSurface surface;
        readonly WavePlayer wave;
        readonly Timer timer = new Timer();
        readonly HashSet<Keys> keys = new HashSet<Keys>();
        readonly Stopwatch clock = Stopwatch.StartNew();
        double last, lastImage, fpsAccum;
        int fpsFrames;
        bool captured, closing, fullscreen;
        Rectangle oldBounds;
        Point center;
        public ArenaWindow()
        {
            timeBeginPeriod(1);
            Text = "잔향 3.0  ·  감각을 바치는 1인칭 액션";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(26, 32, 31);
            var area = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
            float size = Math.Min(1, Math.Min((area.Width - 45) / 1200f, (area.Height - 60) / 720f));
            ClientSize = new Size((int)(1200 * size), (int)(720 * size));
            MinimumSize = new Size(710, 465);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            try
            {
                using (var saved = Registry.CurrentUser.OpenSubKey(@"Software\Janhyang\Game"))
                    if (saved != null)
                    {
                        object volume = saved.GetValue("Volume"), sensitivity = saved.GetValue("Sensitivity");
                        game.LoadOptions(volume is int ? (int)volume : 8, sensitivity is int ? (int)sensitivity : 3);
                        game.Preferences(Setting(saved,"Captions",0)!=0,Setting(saved,"Steady",0)!=0,Setting(saved,"Music",1)!=0,Setting(saved,"Fov",82),Setting(saved,"English",0)!=0,Setting(saved,"ShowFps",0)!=0);
                        game.ServerAddress = saved.GetValue("Server","") as string ?? "";
                    }
            }
            catch (System.Security.SecurityException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.IO.IOException) { }
            game.SaveOptions = SaveOptions;
            game.SavePreferences = delegate { SaveOptions(game.Volume,game.Sensitivity); };
            string dataDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Janhyang","Records");
            game.Book.Open(dataDir);
            game.Profile.Open(dataDir);
            game.Scene.Theme = game.Profile.ActiveTheme;
            surface = new DesktopSurface(game.Scene);
            wave = new WavePlayer(game.Sound);
            game.Exit = Close;
            game.Copy = delegate (string t)
            {
                try
                {
                    Clipboard.SetText(t);
                }
                catch (ExternalException)
                {
                }
            };
            game.RenderWorld();
            surface.Load(game.Scene);
            timer.Interval = 8;
            timer.Tick += delegate
            {
                Frame();
            };
            timer.Start();
        }

        static int Setting(RegistryKey key, string name, int fallback)
        {
            object value=key.GetValue(name);
            return value is int ? (int)value : fallback;
        }
        void SaveOptions(int volume, int sensitivity)
        {
            try
            {
                using (var saved = Registry.CurrentUser.CreateSubKey(@"Software\Janhyang\Game"))
                {
                    saved.SetValue("Volume", volume);
                    saved.SetValue("Sensitivity", sensitivity);
                    saved.SetValue("Captions",game.Captions ? 1 : 0);
                    saved.SetValue("Steady",game.Steady ? 1 : 0);
                    saved.SetValue("Music",game.Music ? 1 : 0);
                    saved.SetValue("Fov",game.FieldOfView);
                    saved.SetValue("English",Loc.English ? 1 : 0);
                    saved.SetValue("ShowFps",game.ShowFps ? 1 : 0);
                    saved.SetValue("Server",game.ServerAddress);
                }
            }
            catch (System.Security.SecurityException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.IO.IOException) { }
        }

        protected override bool IsInputKey(Keys key)
        {
            return true;
        }

        bool Held(Keys k)
        {
            return keys.Contains(k);
        }

        void Frame()
        {
            if (closing)
                return;
            double now = clock.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(.14, now - last);
            last = now;
            game.MapHeld=game.InGame && ContainsFocus && Held(Keys.M);
            if (game.InGame && ContainsFocus)
            {
                game.Net.Local.Forward = (Held(Keys.W) ? 1 : 0) - (Held(Keys.S) ? 1 : 0);
                game.Net.Local.Side = (Held(Keys.D) ? 1 : 0) - (Held(Keys.A) ? 1 : 0);
                game.Net.Local.Quiet = Held(Keys.ControlKey) || Held(Keys.LControlKey) || Held(Keys.RControlKey);
                // 우클릭 꾹 누르기 무한 방어 삭제 → 정밀 패링(Guard) 전용!
                game.Net.Local.Block = false;
                game.Aim(((Held(Keys.Right) ? 1 : 0) - (Held(Keys.Left) ? 1 : 0)) * dt * 1.9f, ((Held(Keys.Up) ? 1 : 0) - (Held(Keys.Down) ? 1 : 0)) * dt * 1.4f);
                if (captured)
                {
                    Point cp = System.Windows.Forms.Cursor.Position;
                    int dx = cp.X - center.X, dy = cp.Y - center.Y;
                    if (dx != 0 || dy != 0)
                    {
                        game.AimMouse(dx * .00265f, -dy * .00265f);
                        System.Windows.Forms.Cursor.Position = center;
                    }
                }
            }
            else
            {
                game.Net.Local.Side = game.Net.Local.Forward = 0;
                game.Net.Local.Fire = false;
                game.Net.Local.Block = false;
            }

            game.Update(dt);
            if (game.InGame && ContainsFocus && !captured)
                Grab(true);
            else if ((!game.InGame || !ContainsFocus) && captured)
                Grab(false);
            if (WindowState != FormWindowState.Minimized)
            {
                if (now - lastImage >= (game.InGame ? 1 / 64.0 : 1 / 22.0))
                {
                    game.RenderWorld();
                    surface.Load(game.Scene);
                    lastImage = now;
                    fpsFrames++;
                }

                fpsAccum += dt;
                if (fpsAccum >= .5)
                {
                    game.CurrentFps = (float)(fpsFrames / fpsAccum);
                    fpsFrames = 0;
                    fpsAccum = 0;
                }

                Invalidate();
            }
        }

        void Grab(bool value)
        {
            if (value == captured)
                return;
            captured = value;
            if (value)
            {
                center = PointToScreen(new Point(ClientSize.Width / 2, ClientSize.Height / 2));
                System.Windows.Forms.Cursor.Clip = RectangleToScreen(ClientRectangle);
                System.Windows.Forms.Cursor.Position = center;
                System.Windows.Forms.Cursor.Hide();
            }
            else
            {
                System.Windows.Forms.Cursor.Clip = Rectangle.Empty;
                System.Windows.Forms.Cursor.Show();
                Cursor = Cursors.Default;
            }
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            keys.Clear();
            game.Net.Local.Fire = false;
            game.Net.Local.Side = game.Net.Local.Forward = 0;
            if (!closing && game.InGame && !game.Paused)
                game.Esc();
            Grab(false);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (captured)
                Grab(false);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            surface.Paint(e.Graphics, game, ClientSize.Width, ClientSize.Height);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
        }

        PointF VirtualPoint(Point p)
        {
            float sc = Math.Min(ClientSize.Width / 1200f, ClientSize.Height / 720f);
            return new PointF((p.X - (ClientSize.Width - 1200 * sc) / 2) / sc, (p.Y - (ClientSize.Height - 720 * sc) / 2) / sc);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (captured)
                return;
            var p = VirtualPoint(e.Location);
            game.Pointer(p.X,p.Y);
            Cursor = game.OverButton(p.X, p.Y) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if ((e.Button==MouseButtons.Middle || e.Button==MouseButtons.XButton1) && game.InGame && captured) {game.Dash();return;}
            if (e.Button == MouseButtons.Right && game.InGame && captured)
            {
                game.Guard();
                return;
            }
            if (e.Button != MouseButtons.Left)
                return;
            Focus();
            if (game.InGame)
            {
                if (!captured)
                    Grab(true);
                else
                    game.Attack(true);
            }
            else
            {
                var p = VirtualPoint(e.Location);
                game.Click(p.X, p.Y);
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
                game.Attack(false);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!game.InGame || !captured || e.Delta == 0)
                return;
            // 마우스 휠로 시각(기본) 또는 Ctrl+휠로 청각 단계를 직관적으로 조절 (Shift 질풍참과 완전 분리)
            bool earAxis = (ModifierKeys & (Keys.Control | Keys.Alt)) != 0;
            game.Ability(earAxis ? 1 : 0, e.Delta < 0);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!keys.Add(e.KeyCode))
                return;
            if (e.KeyCode == Keys.Escape)
            {
                game.Esc();
                Grab(false);
                e.SuppressKeyPress = true;
                return;
            }

            if (e.KeyCode == Keys.F11)
            {
                fullscreen = !fullscreen;
                if (fullscreen)
                {
                    oldBounds = Bounds;
                    FormBorderStyle = FormBorderStyle.None;
                    Bounds = System.Windows.Forms.Screen.FromControl(this).Bounds;
                }
                else
                {
                    FormBorderStyle = FormBorderStyle.Sizable;
                    Bounds = oldBounds;
                }

                return;
            }

            if (!game.InGame && (e.KeyCode == Keys.Tab || e.KeyCode == Keys.Up || e.KeyCode == Keys.Down))
            {
                game.Navigate(e.KeyCode == Keys.Up || e.Shift ? -1 : 1);
                e.SuppressKeyPress = true;
                return;
            }
            if (game.EditingText)
            {
                if (e.Control && e.KeyCode == Keys.V)
                {
                    try
                    {
                        game.Append(Clipboard.GetText());
                    }
                    catch (ExternalException)
                    {
                    }

                    e.SuppressKeyPress = true;
                }

                if (e.Control && e.KeyCode == Keys.A)
                {
                    game.ClearInput();
                    e.SuppressKeyPress = true;
                }

                if (e.KeyCode == Keys.Back)
                {
                    game.Backspace();
                    e.SuppressKeyPress = true;
                }

                if (e.KeyCode == Keys.Enter)
                {
                    game.Enter();
                    e.SuppressKeyPress = true;
                }

                return;
            }

            if (e.KeyCode == Keys.Enter)
                game.Enter();
            // Shift는 질풍참 전용, 감각 1단계 회복은 Ctrl/Alt + Q·E 전용 (조작 충돌 0%)
            if (e.KeyCode == Keys.Q)
            {
                game.Ability(0, e.Control || e.Alt);
                if (e.Control || e.Alt) e.SuppressKeyPress = true;
            }
            if (e.KeyCode == Keys.E)
            {
                game.Ability(1, e.Control || e.Alt);
                if (e.Control || e.Alt) e.SuppressKeyPress = true;
            }
            if (e.KeyCode == Keys.R)
                game.Restore();
            if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1)
                game.Weapon(0);
            if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2)
                game.Weapon(1);
            if (e.KeyCode == Keys.F || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.LShiftKey)
                game.Dash();
            if (e.KeyCode == Keys.Z || e.KeyCode == Keys.G)
                game.Ultimate();
            if (e.KeyCode == Keys.Space)
                game.Jump();
            if (e.KeyCode == Keys.V)
            {
                if (game.Net.State != null && game.Net.State.Rule == Rule.Survival) game.Decoy();
                else game.EchoPulse();
            }
            if(e.KeyCode==Keys.T) game.Collect();
            if(e.KeyCode==Keys.H) game.Mend();
            if(e.KeyCode==Keys.B) game.UseSupply();
            if(e.KeyCode==Keys.D3 || e.KeyCode==Keys.NumPad3) game.Weapon(2);
            if(e.KeyCode==Keys.C) game.CastFlame();
            if(e.KeyCode==Keys.X) game.TakeFlight();
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (game.EditingText && !char.IsControl(e.KeyChar))
                game.Append(e.KeyChar.ToString());
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            keys.Remove(e.KeyCode);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            closing = true;
            Grab(false);
            timer.Stop();
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timeEndPeriod(1);
            timer.Dispose();
            game.Dispose();
            wave.Dispose();
            surface.Dispose();
            base.OnFormClosed(e);
        }
    }

    static class DesktopMain
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();
        [STAThread]
        static void Main()
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ArenaWindow());
        }
    }
}
