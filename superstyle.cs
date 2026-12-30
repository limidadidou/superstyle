using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StylishSplash
{
    public class SplashForm : Form
    {
        // Personaliza aqui o nome e subtitulo da tua app
        private const string AppTitle = "NEXUS ENGINE";
        private const string AppSubtitle = "SISTEMA PRONTO";
        private const float TotalDuration = 5.2f; // segundos

        private readonly Timer _timer;
        private readonly Stopwatch _clock;
        private readonly List<Particle> _particles;
        private readonly Random _rng = new Random();

        private float _elapsed;
        private bool _inMainScreen;
        private float _mainFade;

        public SplashForm()
        {
            Text = AppTitle;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            BackColor = Color.FromArgb(6, 9, 16);
            TopMost = true;
            DoubleBuffered = true;
            KeyPreview = true;

            _particles = new List<Particle>();
            InitParticles(55);

            _clock = new Stopwatch();
            _clock.Start();

            _timer = new Timer();
            _timer.Interval = 16; // ~60 FPS
            _timer.Tick += OnTick;
            _timer.Start();

            KeyDown += OnKeyDownHandler;
        }

        private void InitParticles(int count)
        {
            _particles.Clear();
            for (int i = 0; i < count; i++)
            {
                Particle p = new Particle();
                p.Angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
                p.Distance = 120f + (float)(_rng.NextDouble() * 480f);
                p.Speed = 25f + (float)(_rng.NextDouble() * 65f);
                p.Size = 1.5f + (float)(_rng.NextDouble() * 2.8f);
                p.Alpha = 40 + _rng.Next(120);
                p.ColorIndex = _rng.Next(3);
                _particles.Add(p);
            }
        }

        private void OnKeyDownHandler(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
            else if (e.KeyCode == Keys.R)
            {
                _elapsed = 0f;
                _inMainScreen = false;
                _mainFade = 0f;
                InitParticles(55);
                _clock.Restart();
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            _elapsed = (float)_clock.Elapsed.TotalSeconds;

            if (_elapsed >= TotalDuration && !_inMainScreen)
            {
                _inMainScreen = true;
            }

            if (_inMainScreen && _mainFade < 1f)
            {
                _mainFade = Math.Min(1f, _mainFade + 0.03f);
            }

            // Move particulas suavemente para o centro durante o arranque
            float dt = 0.016f;
            for (int i = 0; i < _particles.Count; i++)
            {
                Particle p = _particles[i];
                if (!_inMainScreen)
                {
                    p.Distance -= p.Speed * dt * (0.4f + Clamp01(_elapsed / 2.2f));
                    p.Angle += 0.35f * dt;
                    if (p.Distance < 18f)
                    {
                        p.Distance = 360f + (float)(_rng.NextDouble() * 220f);
                    }
                }
                else
                {
                    p.Angle += 0.12f * dt;
                    p.Distance += 6f * dt;
                    if (p.Distance > 620f)
                    {
                        p.Distance = 140f;
                    }
                }
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            int w = ClientSize.Width;
            int h = ClientSize.Height;
            float cx = w / 2f;
            float cy = h / 2f;

            // 1. Fundo com gradiente radial suave (estilo dark glass)
            DrawRadialBackground(g, w, h, cx, cy, Clamp01(_elapsed / 1.5f));

            // 2. Particulas flutuantes
            DrawParticles(g, cx, cy, Clamp01(_elapsed / 1.0f));

            if (!_inMainScreen)
            {
                DrawIntroAnimation(g, cx, cy);
            }
            else
            {
                DrawMainScreen(g, w, h, cx, cy, _mainFade);
            }

            // Dica discreta no canto inferior
            using (Font hintFont = new Font("Segoe UI", 9f, FontStyle.Regular))
            using (SolidBrush hintBrush = new SolidBrush(Color.FromArgb(90, 180, 200, 230)))
            {
                string hint = "ESC: Sair   |   R: Repetir animacao";
                SizeF hs = g.MeasureString(hint, hintFont);
                g.DrawString(hint, hintFont, hintBrush, cx - hs.Width / 2f, h - 38f);
            }
        }

        private void DrawRadialBackground(Graphics g, int w, int h, float cx, float cy, float intensity)
        {
            g.Clear(Color.FromArgb(6, 9, 16));

            float maxR = (float)Math.Sqrt(cx * cx + cy * cy);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(cx - maxR, cy - maxR, maxR * 2f, maxR * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(path))
                {
                    int alpha = (int)(70 * intensity);
                    pgb.CenterColor = Color.FromArgb(alpha, 20, 48, 86);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, 6, 9, 16) };
                    g.FillEllipse(pgb, cx - maxR, cy - maxR, maxR * 2f, maxR * 2f);
                }
            }
        }

        private void DrawParticles(Graphics g, float cx, float cy, float alphaFactor)
        {
            for (int i = 0; i < _particles.Count; i++)
            {
                Particle p = _particles[i];
                float x = cx + (float)Math.Cos(p.Angle) * p.Distance;
                float y = cy + (float)Math.Sin(p.Angle) * p.Distance;

                int a = (int)(p.Alpha * alphaFactor * (_inMainScreen ? 0.35f : 1f));
                if (a <= 2) continue;

                Color c = p.ColorIndex == 0
                    ? Color.FromArgb(a, 0, 220, 255)
                    : (p.ColorIndex == 1
                        ? Color.FromArgb(a, 145, 95, 255)
                        : Color.FromArgb(a, 230, 245, 255));

                using (SolidBrush b = new SolidBrush(c))
                {
                    g.FillEllipse(b, x - p.Size / 2f, y - p.Size / 2f, p.Size, p.Size);
                }
            }
        }

        private void DrawIntroAnimation(Graphics g, float cx, float cy)
        {
            float t = _elapsed;

            // Fade out nos ultimos 0.6s da intro
            float masterAlpha = 1f;
            if (t > TotalDuration - 0.6f)
            {
                masterAlpha = Clamp01((TotalDuration - t) / 0.6f);
            }

            // Onda de choque quando o emblema encaixa (aos 1.9s)
            if (t > 1.85f && t < 3.2f)
            {
                float st = Clamp01((t - 1.85f) / 1.35f);
                float eased = EaseOutCubic(st);
                float radius = 40f + eased * 260f;
                int a = (int)((1f - st) * 140 * masterAlpha);
                using (Pen p = new Pen(Color.FromArgb(a, 0, 220, 255), 3f * (1f - st) + 0.5f))
                {
                    g.DrawEllipse(p, cx - radius, cy - radius, radius * 2f, radius * 2f);
                }
            }

            // Arcos luminosos a rodar em sentido oposto
            float arcIn = EaseOutCubic(Clamp01((t - 0.2f) / 1.1f));
            if (arcIn > 0f)
            {
                DrawGlowArc(g, cx, cy, 118f, t * 145f, 110f * arcIn, Color.FromArgb((int)(220 * masterAlpha), 0, 215, 255), 3.5f);
                DrawGlowArc(g, cx, cy, 118f, t * 145f + 180f, 85f * arcIn, Color.FromArgb((int)(180 * masterAlpha), 150, 90, 255), 3f);
                DrawGlowArc(g, cx, cy, 142f, -t * 95f, 130f * arcIn, Color.FromArgb((int)(110 * masterAlpha), 220, 240, 255), 1.8f);
            }

            // Emblema hexagonal futurista (prisma em camadas)
            float logoT = Clamp01((t - 0.9f) / 1.2f);
            if (logoT > 0f)
            {
                float scale = 0.2f + 0.8f * EaseOutBack(logoT);
                float rot = (1f - EaseOutCubic(logoT)) * -60f;
                int a = (int)(255 * Clamp01(logoT * 1.4f) * masterAlpha);

                DrawPrismEmblem(g, cx, cy, 62f * scale, rot, a);
            }

            // Titulo e subtitulo a deslizar para cima
            float textT = Clamp01((t - 2.3f) / 0.9f);
            if (textT > 0f)
            {
                float easedText = EaseOutCubic(textT);
                float yOffset = (1f - easedText) * 28f;
                int ta = (int)(255 * easedText * masterAlpha);

                using (Font titleFont = new Font("Segoe UI", 34f, FontStyle.Bold))
                using (Font subFont = new Font("Segoe UI", 12f, FontStyle.Regular))
                {
                    SizeF ts = g.MeasureString(AppTitle, titleFont);
                    float tx = cx - ts.Width / 2f;
                    float ty = cy + 168f + yOffset;

                    // Glow discreto atras do texto
                    using (SolidBrush glow = new SolidBrush(Color.FromArgb((int)(ta * 0.25f), 0, 210, 255)))
                    {
                        g.DrawString(AppTitle, titleFont, glow, tx + 2f, ty + 2f);
                    }
                    using (SolidBrush tb = new SolidBrush(Color.FromArgb(ta, 240, 248, 255)))
                    {
                        g.DrawString(AppTitle, titleFont, tb, tx, ty);
                    }

                    // Barra de luz sob o titulo
                    float barW = 240f * easedText;
                    float barX = cx - barW / 2f;
                    float barY = ty + ts.Height + 2f;
                    using (LinearGradientBrush lgb = new LinearGradientBrush(
                        new PointF(cx - 120f, barY),
                        new PointF(cx + 120f, barY),
                        Color.FromArgb(ta, 0, 220, 255),
                        Color.FromArgb(ta, 150, 90, 255)))
                    using (Pen bp = new Pen(lgb, 2.5f))
                    {
                        g.DrawLine(bp, barX, barY, barX + barW, barY);
                    }

                    SizeF ss = g.MeasureString(AppSubtitle, subFont);
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb((int)(ta * 0.72f), 170, 200, 230)))
                    {
                        g.DrawString(AppSubtitle, subFont, sb, cx - ss.Width / 2f, barY + 12f);
                    }
                }
            }
        }

        private void DrawPrismEmblem(Graphics g, float cx, float cy, float radius, float rotationDeg, int alpha)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(cx, cy);
            g.RotateTransform(rotationDeg);

            PointF[] outer = CreateHexagon(radius);
            PointF[] inner = CreateHexagon(radius * 0.62f);

            // Halo atras do hexagono
            using (Pen glowPen = new Pen(Color.FromArgb((int)(alpha * 0.35f), 0, 210, 255), 10f))
            {
                glowPen.LineJoin = LineJoin.Round;
                g.DrawPolygon(glowPen, outer);
            }

            // Hexagono externo
            using (LinearGradientBrush lgb = new LinearGradientBrush(
                new PointF(-radius, -radius),
                new PointF(radius, radius),
                Color.FromArgb(alpha, 0, 225, 255),
                Color.FromArgb(alpha, 155, 95, 255)))
            using (Pen p = new Pen(lgb, 4f))
            {
                p.LineJoin = LineJoin.Round;
                g.DrawPolygon(p, outer);
            }

            // Cortes internos geometricos (prisma 3D minimalista)
            using (Pen p = new Pen(Color.FromArgb((int)(alpha * 0.9f), 240, 248, 255), 2.5f))
            {
                for (int i = 0; i < 6; i += 2)
                {
                    g.DrawLine(p, outer[i], new PointF(0, 0));
                }
                g.DrawPolygon(p, inner);
            }

            // Nucleo brilhante
            using (SolidBrush coreGlow = new SolidBrush(Color.FromArgb((int)(alpha * 0.45f), 0, 225, 255)))
            {
                g.FillEllipse(coreGlow, -14f, -14f, 28f, 28f);
            }
            using (SolidBrush core = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
            {
                g.FillEllipse(core, -6f, -6f, 12f, 12f);
            }

            g.Restore(state);
        }

        private void DrawMainScreen(Graphics g, int w, int h, float cx, float cy, float fade)
        {
            int a = (int)(255 * fade);
            DrawPrismEmblem(g, cx, cy - 55f, 44f, 0f, (int)(a * 0.9f));

            using (Font f = new Font("Segoe UI", 28f, FontStyle.Bold))
            using (Font sf = new Font("Segoe UI", 12f, FontStyle.Regular))
            {
                SizeF ts = g.MeasureString(AppTitle, f);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(a, 240, 248, 255)))
                {
                    g.DrawString(AppTitle, f, b, cx - ts.Width / 2f, cy + 10f);
                }

                string msg = "Animacao concluida. Podes ligar aqui o teu menu ou interface principal.";
                SizeF ms = g.MeasureString(msg, sf);
                using (SolidBrush sb = new SolidBrush(Color.FromArgb((int)(a * 0.7f), 170, 200, 230)))
                {
                    g.DrawString(msg, sf, sb, cx - ms.Width / 2f, cy + 68f);
                }
            }
        }

        private static void DrawGlowArc(Graphics g, float cx, float cy, float r, float startAngle, float sweepAngle, Color color, float width)
        {
            RectangleF rect = new RectangleF(cx - r, cy - r, r * 2f, r * 2f);

            using (Pen glow = new Pen(Color.FromArgb((int)(color.A * 0.25f), color.R, color.G, color.B), width + 8f))
            {
                glow.StartCap = LineCap.Round;
                glow.EndCap = LineCap.Round;
                g.DrawArc(glow, rect, startAngle, sweepAngle);
            }
            using (Pen core = new Pen(color, width))
            {
                core.StartCap = LineCap.Round;
                core.EndCap = LineCap.Round;
                g.DrawArc(core, rect, startAngle, sweepAngle);
            }
        }

        private static PointF[] CreateHexagon(float radius)
        {
            PointF[] pts = new PointF[6];
            for (int i = 0; i < 6; i++)
            {
                double ang = (Math.PI / 3.0) * i - Math.PI / 2.0;
                pts[i] = new PointF((float)(Math.Cos(ang) * radius), (float)(Math.Sin(ang) * radius));
            }
            return pts;
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float inv = t - 1f;
            return 1f + c3 * inv * inv * inv + c1 * inv * inv;
        }

        private class Particle
        {
            public float Angle;
            public float Distance;
            public float Speed;
            public float Size;
            public int Alpha;
            public int ColorIndex;
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SplashForm());
        }
    }
}