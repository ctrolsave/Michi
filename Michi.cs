// Michi: un gatito de escritorio que usa su teclado y su mouse cuando vos usás los tuyos.
// Las teclas solo se muestran en pantalla: no se guardan ni se mandan a ningún lado.
// Copyright (c) 2026 Ctrl + Save Design Studio. Todos los derechos reservados.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Michi")]
[assembly: AssemblyProduct("Michi")]
[assembly: AssemblyDescription("Gatito de escritorio. Proyecto elaborado por Ctrl + Save Design Studio")]
[assembly: AssemblyCompany("Ctrl + Save Design Studio")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Ctrl + Save Design Studio. Todos los derechos reservados.")]
[assembly: AssemblyVersion("1.2.1.0")]
[assembly: AssemblyFileVersion("1.2.1.0")]

namespace CtrlSave.Michi
{
    static class Programa
    {
        [STAThread]
        static void Main(string[] args)
        {
            // Lo usa build.ps1 para dibujar el ícono del .exe con el mismo gato.
            if (args.Length == 2 && args[0] == "--icono") { Dibujo.GuardarIcono(args[1]); return; }

            if (!CtrlSave.Integridad.Comprobar(Application.ExecutablePath, "Michi")) return;

            if (args.Length > 0 && args[0].ToLowerInvariant() == "--desinstalar")
            {
                Application.EnableVisualStyles();
                Desinstalador.Ejecutar(args.Length > 1 && args[1] == "--silencioso");
                return;
            }

            bool nuevo;
            using (var unico = new System.Threading.Mutex(true, "CtrlSave.Michi.Unico", out nuevo))
            {
                if (!nuevo) return; // ya hay un michi abierto
                try { W.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.Run(new Gatito());
                GC.KeepAlive(unico);
            }
        }
    }

    // ---------------------------------------------------------- Desinstalar
    // Lo llama Windows desde "Aplicaciones instaladas" (Michi.exe --desinstalar).
    static class Desinstalador
    {
        public const string ClaveDesinstalar = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Michi";

        public static void Ejecutar(bool silencioso)
        {
            if (!silencioso && MessageBox.Show("¿Querés desinstalar Michi?", "Michi",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            int yo = System.Diagnostics.Process.GetCurrentProcess().Id;
            foreach (var p in System.Diagnostics.Process.GetProcessesByName("Michi"))
            {
                if (p.Id == yo) continue;
                try { p.Kill(); p.WaitForExit(3000); } catch { }
            }

            try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true)) if (k != null) k.DeleteValue("Michi", false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(ClaveDesinstalar, false); } catch { }
            try
            {
                string ajustes = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Michi");
                if (Directory.Exists(ajustes)) Directory.Delete(ajustes, true);
            }
            catch { }
            try
            {
                string atajo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Michi.lnk");
                if (File.Exists(atajo)) File.Delete(atajo);
            }
            catch { }

            // La carpeta se borra unos segundos después, cuando este programa ya se cerró.
            // Solo se borra la carpeta oficial de instalación, nunca otra.
            string carpeta = Path.GetFullPath(Path.GetDirectoryName(Application.ExecutablePath)).TrimEnd('\\');
            string oficial = Path.GetFullPath(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Michi")).TrimEnd('\\');
            if (string.Equals(carpeta, oficial, StringComparison.OrdinalIgnoreCase)
                && File.Exists(Path.Combine(carpeta, "instalado.txt")))
            {
                var psi = new System.Diagnostics.ProcessStartInfo("cmd.exe",
                    "/c ping 127.0.0.1 -n 4 > nul & rmdir /s /q \"" + carpeta + "\"");
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                System.Diagnostics.Process.Start(psi);
            }
            if (!silencioso)
                MessageBox.Show("Michi se desinstaló.", "Michi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    // ---------------------------------------------------------------- Windows
    static class W
    {
        public delegate IntPtr HookProc(int n, IntPtr w, IntPtr l);

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint hilo);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string nombre);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, IntPtr pid);
        [DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint hilo);
        [DllImport("user32.dll")] public static extern uint MapVirtualKeyEx(uint codigo, uint tipo, IntPtr hkl);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, IntPtr pptDst, ref SIZE tam,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION blend, int flags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bmi, uint uso, out IntPtr bits, IntPtr seccion, uint offset);
    }

    // ---------------------------------------------------------------- Dibujo del gato
    // Todo se dibuja en un espacio de 320 x 315 y después se escala.
    static class Dibujo
    {
        public static readonly Color Negro = Color.FromArgb(255, 14, 14, 17);
        public static readonly SolidBrush BNegro = new SolidBrush(Negro);
        public static readonly Color Lima = Color.FromArgb(255, 200, 240, 60);
        public static readonly Color Borde = Color.FromArgb(240, 250, 250, 250);
        public const float GBorde = 4f; // cuánto sobresale el borde blanco tipo sticker
        public static Piel P = Piel.Todas[0]; // pelaje elegido

        static Pen LapizBorde(float ancho)
        {
            var p = new Pen(Borde, ancho);
            p.LineJoin = LineJoin.Round; p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
            return p;
        }

        public static Pen Redondo(Color c, float ancho)
        {
            var p = new Pen(c, ancho);
            p.LineJoin = LineJoin.Round; p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
            return p;
        }

        public static Color Oscurecer(Color c, float f)
        {
            return Color.FromArgb(c.A, (int)(c.R * f), (int)(c.G * f), (int)(c.B * f));
        }

        public static PointF Lerp(PointF a, PointF b, float f) { return new PointF(a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f); }

        public static GraphicsPath Redondeado(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = Math.Min(r * 2, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // Se dibuja en 3 pasadas para que los bordes queden solo por fuera de todo el gato:
        // 0 = borde blanco tipo sticker, 1 = línea fina (solo pelajes claros), 2 = pelo.
        public const int Pasadas = 3;
        public static void Mancha(Graphics g, int pasada, GraphicsPath p, float redondeo)
        {
            if (pasada == 0) { using (var l = LapizBorde(GBorde * 2 + redondeo)) g.DrawPath(l, p); return; }
            if (pasada == 1)
            {
                if (P.Contorno.A > 0) using (var l = Redondo(P.Contorno, redondeo + 3.5f)) g.DrawPath(l, p);
                return;
            }
            using (var b = new SolidBrush(P.Pelo)) g.FillPath(b, p);
            if (redondeo > 0) using (var l = Redondo(P.Pelo, redondeo)) g.DrawPath(l, p);
        }

        public static void Cola(Graphics g, int pasada, PointF a, PointF c1, PointF c2, PointF b, float grosor)
        {
            if (pasada == 0) { using (var l = LapizBorde(grosor + GBorde * 2)) g.DrawBezier(l, a, c1, c2, b); return; }
            if (pasada == 1)
            {
                if (P.Contorno.A > 0) using (var l = Redondo(P.Contorno, grosor + 3.5f)) g.DrawBezier(l, a, c1, c2, b);
                return;
            }
            using (var l = Redondo(P.Pelo, grosor)) g.DrawBezier(l, a, c1, c2, b);
            if (P.Rayas.A > 0)
                using (var l = new Pen(P.Rayas, grosor)) { l.DashPattern = new[] { 0.4f, 0.75f }; g.DrawBezier(l, a, c1, c2, b); }
        }

        static PointF[] Achicar(PointF[] t, float f)
        {
            var c = new PointF((t[0].X + t[1].X + t[2].X) / 3, (t[0].Y + t[1].Y + t[2].Y) / 3);
            var r = new PointF[t.Length];
            for (int i = 0; i < t.Length; i++) r[i] = Lerp(t[i], c, f);
            return r;
        }

        // Cabeza y orejas. Con mimos (mimo = 1) las orejas se aplastan un poco; enojado (enojo = 1) se van para atrás.
        public static void Cabeza(Graphics g, int pasada, float mimo, float enojo)
        {
            float caida = mimo * 9f;
            float ax = caida * 0.8f + enojo * 16f, ay = caida + enojo * 20f;
            PointF[] oi = { new PointF(80, 110), new PointF(86 - ax, 42 + ay), new PointF(128, 82 + enojo * 6) };
            PointF[] od = { new PointF(200, 110), new PointF(194 + ax, 42 + ay), new PointF(152, 82 + enojo * 6) };
            using (var p = new GraphicsPath()) { p.AddPolygon(oi); p.AddPolygon(od); Mancha(g, pasada, p, 10f); }
            if (pasada == 2 && P.OrejaInt.A > 0)
                using (var b = new SolidBrush(P.OrejaInt)) using (var l = Redondo(P.OrejaInt, 4))
                {
                    var i1 = Achicar(oi, 0.45f); var i2 = Achicar(od, 0.45f);
                    g.FillPolygon(b, i1); g.DrawPolygon(l, i1); g.FillPolygon(b, i2); g.DrawPolygon(l, i2);
                }
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(70, 74, 140, 112);
                Mancha(g, pasada, p, 0);
                if (pasada == 2) MarcasCabeza(g, p);
            }
        }

        // Rayas de atigrado, hocico blanco del tuxedo y la sombrita del mentón.
        static void MarcasCabeza(Graphics g, GraphicsPath cabeza)
        {
            var e = g.Save();
            g.SetClip(cabeza, CombineMode.Intersect);
            if (P.Rayas.A > 0)
                using (var l = Redondo(P.Rayas, 4.5f))
                {
                    g.DrawLine(l, 128, 80, 131, 99); g.DrawLine(l, 140, 76, 140, 98); g.DrawLine(l, 152, 80, 149, 99);
                    float[,] m = { { 68, 124, 87, 129 }, { 68, 137, 86, 139 }, { 71, 150, 85, 149 } };
                    for (int i = 0; i < 3; i++)
                    {
                        g.DrawLine(l, m[i, 0], m[i, 1], m[i, 2], m[i, 3]);
                        g.DrawLine(l, 280 - m[i, 0], m[i, 1], 280 - m[i, 2], m[i, 3]);
                    }
                }
            if (P.Hocico)
                using (var b = new SolidBrush(P.Pecho))
                {
                    g.FillEllipse(b, 111, 143, 58, 44);
                    g.FillPolygon(b, new[] { new PointF(140, 100), new PointF(128, 152), new PointF(152, 152) });
                }
            Color barba = P.Hocico ? P.Pecho : P.Pelo;
            if (barba.R + barba.G + barba.B > 120)
                using (var l = Redondo(Oscurecer(barba, 0.8f), 2.5f)) g.DrawArc(l, 73, 77, 134, 106, 60, 60);
            g.Restore(e);
        }

        // Pecho blanco y rayas del cuerpo.
        public static void MarcasCuerpo(Graphics g, GraphicsPath cuerpo)
        {
            var e = g.Save();
            g.SetClip(cuerpo, CombineMode.Intersect);
            if (P.Pecho.A > 0) using (var b = new SolidBrush(P.Pecho)) g.FillEllipse(b, 106, 168, 68, 84);
            if (P.CorazonPecho)
                using (var c = Corazon(140, 222, 13))
                using (var b = new SolidBrush(P.Pelo)) g.FillPath(b, c);
            if (P.Rayas.A > 0)
                using (var l = Redondo(P.Rayas, 5f))
                {
                    float[,] m = { { 64, 188, 90, 195 }, { 66, 208, 92, 213 }, { 70, 228, 94, 230 } };
                    for (int i = 0; i < 3; i++)
                    {
                        g.DrawLine(l, m[i, 0], m[i, 1], m[i, 2], m[i, 3]);
                        g.DrawLine(l, 280 - m[i, 0], m[i, 1], 280 - m[i, 2], m[i, 3]);
                    }
                }
            g.Restore(e);
        }

        static readonly SolidBrush Brillo = new SolidBrush(Color.FromArgb(210, 255, 255, 255));

        // Ojos, bigotes y cachetes. abierto: 1 = ojos abiertos, 0 = parpadeo.
        public static void Cara(Graphics g, float mimoCabeza, float mimoLomo, float enojo, float abierto, float px, float py, bool dormido)
        {
            float[] ojos = { 112, 168 };
            const float oy = 128;
            bool enojado = enojo > 0.3f;
            bool feliz = mimoCabeza > 0.45f && !enojado;
            using (var lapiz = Redondo(P.Cerrado, 4f))
            using (var bOjo = new SolidBrush(P.Ojo))
            using (var bPelo = new SolidBrush(P.Pelo))
            {
                foreach (float x in ojos)
                {
                    if (feliz) { g.DrawArc(lapiz, x - 12, oy - 6, 24, 20, 200, 140); continue; }   // ^ ^
                    if (dormido && !enojado) { g.DrawArc(lapiz, x - 12, oy - 6, 24, 12, 20, 140); continue; }  // ojos cerrados
                    float a = enojado ? 1 : abierto * (1 - 0.5f * mimoLomo);  // con mimos en el lomo entrecierra los ojos
                    if (a < 0.15f) { g.DrawLine(lapiz, x - 12, oy + 4, x + 12, oy + 4); continue; }
                    float h = 38 * a, arriba = oy - 19 + (38 - h) * 0.75f;
                    float ancho = 11 - 6 * enojo; // enojado: pupila finita
                    using (var ojo = new GraphicsPath())
                    {
                        ojo.AddEllipse(x - 17, arriba, 34, h);
                        g.FillPath(bOjo, ojo);
                        var estado = g.Save();
                        g.SetClip(ojo, CombineMode.Intersect);
                        g.FillEllipse(BNegro, x + px - ancho / 2, oy + py - 12, ancho, 24);
                        g.FillEllipse(Brillo, x + px - 1, oy + py - 9, 4, 4);
                        if (enojo > 0.01f)
                        {
                            // ceño fruncido: el párpado baja en diagonal hacia el centro de la cara
                            float adentro = x < 140 ? 1 : -1;
                            float caida = 20 * enojo;
                            var parpado = new[] {
                                new PointF(x - 20, oy - 22), new PointF(x + 20, oy - 22),
                                new PointF(x + 20, oy - 21 + (adentro > 0 ? caida : caida * 0.25f)),
                                new PointF(x - 20, oy - 21 + (adentro > 0 ? caida * 0.25f : caida)) };
                            g.FillPolygon(bPelo, parpado);
                        }
                        g.Restore(estado);
                    }
                }
            }

            using (var bigote = new Pen(P.Bigote, 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                float[,] b = { { 92, 150, 58, 142 }, { 92, 155, 55, 155 }, { 93, 160, 59, 168 } };
                for (int i = 0; i < 3; i++)
                {
                    g.DrawLine(bigote, b[i, 0], b[i, 1], b[i, 2], b[i, 3]);
                    g.DrawLine(bigote, 280 - b[i, 0], b[i, 1], 280 - b[i, 2], b[i, 3]);
                }
            }

            float rubor = enojado ? 0 : Math.Max(mimoCabeza, mimoLomo * 0.7f);
            if (rubor > 0.02f)
                using (var b = new SolidBrush(Color.FromArgb((int)(150 * rubor), 255, 120, 160)))
                { g.FillEllipse(b, 86, 150, 20, 9); g.FillEllipse(b, 174, 150, 20, 9); }

            if (P.Nariz.A > 0)
                using (var b = new SolidBrush(P.Nariz)) using (var l = Redondo(P.Nariz, 2))
                {
                    var n = new[] { new PointF(135.5f, 147.5f), new PointF(144.5f, 147.5f), new PointF(140, 152) };
                    g.FillPolygon(b, n); g.DrawPolygon(l, n);
                }

            // En las caritas negras la boca va rosadita, como la nariz, para que se note.
            Color cara = P.Hocico ? P.Pecho : P.Pelo;
            bool caraOscura = cara.R + cara.G + cara.B < 200;
            Color labios = caraOscura ? (P.Nariz.A > 0 ? P.Nariz : Color.FromArgb(255, 240, 140, 160)) : P.Detalle;
            using (var boca = Redondo(labios, caraOscura ? 2f : 1.6f))
            {
                if (enojado)
                {
                    // boca abierta bufando, con colmillitos
                    using (var b = new SolidBrush(Color.FromArgb(255, 120, 30, 45)))
                    {
                        g.FillEllipse(b, 133, 154, 14, 10);
                        g.DrawEllipse(boca, 133, 154, 14, 10);
                    }
                    using (var dientes = new SolidBrush(Color.White))
                    {
                        g.FillPolygon(dientes, new[] { new PointF(135.5f, 155.5f), new PointF(138.5f, 155.5f), new PointF(137, 159.5f) });
                        g.FillPolygon(dientes, new[] { new PointF(141.5f, 155.5f), new PointF(144.5f, 155.5f), new PointF(143, 159.5f) });
                    }
                }
                else if (feliz || mimoLomo > 0.45f || P.Nariz.A > 0)
                { g.DrawArc(boca, 133, 152, 7, 6, 0, 180); g.DrawArc(boca, 140, 152, 7, 6, 0, 180); }   // ω
            }
        }

        public static GraphicsPath Corazon(float cx, float cy, float s)
        {
            var p = new GraphicsPath();
            p.AddBezier(cx, cy + s * 0.55f, cx - s * 1.2f, cy - s * 0.2f, cx - s * 0.55f, cy - s * 1.05f, cx, cy - s * 0.45f);
            p.AddBezier(cx, cy - s * 0.45f, cx + s * 0.55f, cy - s * 1.05f, cx + s * 1.2f, cy - s * 0.2f, cx, cy + s * 0.55f);
            p.CloseFigure();
            return p;
        }

        // Ícono: la cabeza del gato.
        public static Bitmap Icono(int n)
        {
            var b = new Bitmap(n, n, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float s = n / 164f;
                g.ScaleTransform(s, s);
                g.TranslateTransform(-58, -32);
                for (int pasada = 0; pasada < Pasadas; pasada++) Cabeza(g, pasada, 0, 0);
                Cara(g, 0, 0, 0, 1, 0, 2, false);
            }
            return b;
        }

        public static void GuardarIcono(string ruta)
        {
            int[] tamanos = { 16, 24, 32, 48, 64, 128, 256 };
            var pngs = new List<byte[]>();
            foreach (int n in tamanos)
                using (var b = Icono(n)) using (var ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); pngs.Add(ms.ToArray()); }
            using (var fs = File.Create(ruta)) using (var w = new BinaryWriter(fs))
            {
                w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)tamanos.Length);
                int offset = 6 + 16 * tamanos.Length;
                for (int i = 0; i < tamanos.Length; i++)
                {
                    byte lado = (byte)(tamanos[i] >= 256 ? 0 : tamanos[i]);
                    w.Write(lado); w.Write(lado); w.Write((byte)0); w.Write((byte)0);
                    w.Write((ushort)1); w.Write((ushort)32); w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (var p in pngs) w.Write(p);
            }
        }
    }

    // ---------------------------------------------------------------- Pelajes
    class Piel
    {
        public string Nombre;
        public Color Pelo, Contorno, Pecho, Rayas, Ojo, Cerrado, Bigote, Detalle, Nariz, OrejaInt;
        public bool Hocico; // hocico blanco (tuxedo)
        public bool CorazonPecho; // manchita negra en forma de corazón en el pecho
        public Color Patas { get { return Pecho.A > 0 ? Pecho : Pelo; } }

        static Color C(int r, int g, int b) { return Color.FromArgb(255, r, g, b); }

        public static readonly Piel[] Todas =
        {
            new Piel { Nombre = "Paty Marie (Blanca)", Pelo = C(248, 248, 246), Contorno = C(72, 72, 84), Ojo = C(200, 222, 118),
                Cerrado = C(72, 72, 84), Bigote = C(150, 150, 162), Detalle = C(90, 90, 100), Nariz = C(245, 150, 168), OrejaInt = C(250, 192, 198) },
            new Piel { Nombre = "Agatha (Naranja con blanco)", Pelo = C(240, 150, 62), Rayas = C(196, 98, 32), Pecho = C(248, 246, 240), Hocico = true,
                Ojo = C(150, 210, 80), Cerrado = C(95, 48, 22), Bigote = C(255, 250, 240), Detalle = C(110, 55, 28), Nariz = C(236, 120, 140), OrejaInt = C(250, 178, 170) },
            new Piel { Nombre = "Samantha (Negra)", Pelo = C(14, 14, 17), Ojo = C(200, 240, 60), Cerrado = C(200, 240, 60),
                Bigote = Color.FromArgb(230, 225, 225, 225), Detalle = Color.FromArgb(220, 240, 240, 240), Nariz = C(240, 140, 160) },
            new Piel { Nombre = "Mephisto (Tuxedo)", Pelo = C(14, 14, 17), Pecho = C(246, 246, 242), Hocico = true, CorazonPecho = true, Ojo = C(232, 214, 70),
                Cerrado = C(232, 214, 70), Bigote = C(165, 165, 172), Detalle = C(70, 70, 76), Nariz = C(240, 140, 160) },
            new Piel { Nombre = "Lucifer (Gris pecho blanco)", Pelo = C(118, 124, 134), Pecho = C(246, 246, 242), Ojo = C(218, 202, 72),
                Cerrado = C(40, 42, 48), Bigote = C(250, 250, 250), Detalle = C(44, 46, 52), Nariz = C(228, 140, 156), OrejaInt = C(236, 172, 180) },
            new Piel { Nombre = "Anvorgueso (Tuxedo carita negra)", Pelo = C(14, 14, 17), Pecho = C(246, 246, 242), Ojo = C(232, 214, 70),
                Cerrado = C(232, 214, 70), Bigote = C(235, 235, 240), Detalle = C(70, 70, 76), Nariz = C(240, 140, 160) },
            new Piel { Nombre = "Tigrito (Marrón atigrado)", Pelo = C(132, 94, 62), Rayas = C(68, 45, 28), Ojo = C(156, 206, 84),
                Cerrado = C(52, 32, 20), Bigote = C(250, 246, 238), Detalle = C(52, 32, 20), Nariz = C(204, 122, 112), OrejaInt = C(222, 164, 152) },
            new Piel { Nombre = "Naranjoso (Naranja atigrado)", Pelo = C(240, 150, 62), Rayas = C(196, 98, 32), Ojo = C(150, 210, 80),
                Cerrado = C(95, 48, 22), Bigote = C(255, 250, 240), Detalle = C(110, 55, 28), Nariz = C(236, 120, 140), OrejaInt = C(250, 178, 170) },
        };
    }

    // Teclita que sale flotando
    class Tapita { public string texto; public float x, y, vx, vy, rot, vrot, ancho; public double nace; }

    // Corazones, "prrr" y "z"
    class Particula { public int tipo; public float x, y, vy, semilla, tam; public double nace, vida; }

    // Cuánto suena la salida de audio de Windows (0 a 1), con el medidor de Core Audio.
    // Solo lee el nivel de volumen: no graba ni escucha lo que suena.
    static class Audio
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerador { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flujo, int estados, out IntPtr lista);
            [PreserveSig] int GetDefaultAudioEndpoint(int flujo, int rol, out IMMDevice disp);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr param, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float pico);
        }

        static IMMDeviceEnumerator enumerador;
        static IAudioMeterInformation medidor;
        static DateTime proxBusqueda;

        public static float Pico()
        {
            try
            {
                // Cada tanto vuelve a pedir el dispositivo por defecto, por si cambiaste de parlantes a auriculares.
                if (medidor == null || DateTime.Now > proxBusqueda)
                {
                    proxBusqueda = DateTime.Now.AddSeconds(5);
                    if (enumerador == null) enumerador = (IMMDeviceEnumerator)new Enumerador();
                    IMMDevice disp;
                    medidor = null;
                    if (enumerador.GetDefaultAudioEndpoint(0 /* salida */, 1 /* multimedia */, out disp) != 0 || disp == null) return 0;
                    Guid iid = typeof(IAudioMeterInformation).GUID; object o;
                    if (disp.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) return 0;
                    medidor = (IAudioMeterInformation)o;
                }
                float p;
                if (medidor.GetPeakValue(out p) != 0) { medidor = null; return 0; }
                return p;
            }
            catch { medidor = null; return 0; }
        }
    }

    // ---------------------------------------------------------------- La ventana
    class Gatito : Form
    {
        const float DW = 320, DH = 315;
        // Teclado chiquito: 4 filas x 12 columnas
        const float KX = 44, KY = 245, KW = 14.5f, KH = 12f, KG = 2.2f;
        static readonly PointF HombroI = new PointF(110, 198), HombroD = new PointF(178, 200);
        static readonly PointF DescansoI = new PointF(100, 256);
        // Patitas metidas abajo del pecho, como pan.
        static readonly PointF MetidaI = new PointF(116, 236), MetidaD = new PointF(166, 238);

        float escala = 0.8f, dpi = 1f;
        IntPtr memDC, dib, bits;
        Bitmap lienzo; Graphics gl; int bw, bh;

        readonly System.Diagnostics.Stopwatch reloj = System.Diagnostics.Stopwatch.StartNew();
        Timer timer;
        double t, ultimoDibujo, ultimaActividad, ultimoMovMouse = -9, ultimaTecla = -9, proxPurga;
        Point cursorPrevio;
        float mx, my;                 // cuánto se corrió el mouse del gato
        bool btnIzq, btnDer;
        float ojoX, ojoY;             // pupilas

        static readonly PointF DescansoD = new PointF(184, 258);
        PointF pataI = DescansoI, pataD = DescansoD, teclaI, teclaD;
        double tiempoI = -9, tiempoD = -9, ultimoClic = -9; float golpeI, golpeD; bool alterna, pataEnMouse;
        // Zarpazos al puntero cuando pasa cerca y no le hacés mimos.
        double zarpazoDesde = -9, proxZarpazo; bool zarpazoDer, zarpazoPego, cercaAntes;
        const double ZPrepara = 0.17, ZPega = 0.25, ZSuelta = 0.36;
        // Despedida al salir: tira el teclado y el mouse y se va caminando por el costado.
        // Pan dormido (sueno 0 a 1) y música con auriculares (musica 0 a 1).
        float sueno, musica, pulso; double proxAudio, sonandoDesde = -9, ultimoSonido = -9, proxNota;
        bool saliendo; double saleDesde; float salX, salVel; int salDir = 1; Rectangle salMonitor;
        const double TSube = 0.22, TPega = 0.34, TAcomoda = 0.55, TCamina = 0.8;
        readonly Dictionary<int, double> brillo = new Dictionary<int, double>();
        readonly List<Tapita> tapitas = new List<Tapita>();
        readonly List<Particula> particulas = new List<Particula>();
        readonly HashSet<uint> apretadas = new HashSet<uint>();

        double mimoCabezaHasta = -9, mimoLomoHasta = -9, enojoHasta = -9, proxCorazon, proxZ, proxBufido;
        float ph, pb, pe; int mimando; int zonaCursor = -1;
        int piel;
        double proxParpadeo = 3, parpadeoDesde = -9;
        readonly Random rnd = new Random();

        W.HookProc hookDelegado; IntPtr hook;
        NotifyIcon bandeja; ContextMenuStrip menu;
        Font fuente, fuenteChica, fuenteSimbolo; FontFamily familia;
        readonly StringFormat centrado = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        bool verTeclas = true, verLetras = true, encima = true;
        readonly string archivoAjustes = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Michi", "ajustes.txt");

        public Gatito()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = "Michi";
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;

            fuente = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Pixel);
            fuenteChica = new Font("Segoe UI", 9.5f, FontStyle.Bold, GraphicsUnit.Pixel);
            fuenteSimbolo = new Font("Segoe UI Symbol", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            familia = new FontFamily("Segoe UI");

            Point? pos = CargarAjustes();
            Dibujo.P = Piel.Todas[piel];
            CrearLienzo();
            Location = pos ?? Esquina();
            if (!EnPantalla()) Location = Esquina();
            TopMost = encima;

            ArmarMenu();
            ContextMenuStrip = menu;
            bandeja = new NotifyIcon { Text = "Michi", Visible = true, ContextMenuStrip = menu };
            ActualizarIcono();
            bandeja.DoubleClick += delegate { Location = Esquina(); Dibujar(); Guardar(); };

            hookDelegado = AlTeclado;
            hook = W.SetWindowsHookEx(13 /* WH_KEYBOARD_LL */, hookDelegado, W.GetModuleHandle(null), 0);

            cursorPrevio = System.Windows.Forms.Cursor.Position;
            timer = new Timer { Interval = 16 };
            timer.Tick += Tic;
            timer.Start();
        }

        // El ícono de la bandeja muestra la cabeza con el pelaje elegido.
        void ActualizarIcono()
        {
            Icon viejo = bandeja.Icon;
            using (var b = Dibujo.Icono(32)) bandeja.Icon = Icon.FromHandle(b.GetHicon());
            if (viejo != null) { W.DestroyIcon(viejo.Handle); viejo.Dispose(); }
        }

        void CambiarPiel(int i)
        {
            piel = i;
            Dibujo.P = Piel.Todas[i];
            ActualizarIcono();
            Dibujar();
            Guardar();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                // capas con transparencia, fuera de Alt+Tab y sin robar el foco al hacerle clic
                cp.ExStyle |= 0x80000 | 0x80 | 0x08000000;
                return cp;
            }
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnShown(EventArgs e) { base.OnShown(e); Dibujar(); }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            if (hook != IntPtr.Zero) W.UnhookWindowsHookEx(hook);
            bandeja.Visible = false; bandeja.Dispose();
            Guardar();
            base.OnFormClosed(e);
        }

        // ------------------------------------------------ lienzo con transparencia por píxel
        void CrearLienzo()
        {
            LiberarLienzo();
            float s = escala * dpi;
            bw = (int)Math.Ceiling(DW * s); bh = (int)Math.Ceiling(DH * s);
            var bi = new W.BITMAPINFOHEADER { biSize = 40, biWidth = bw, biHeight = -bh, biPlanes = 1, biBitCount = 32 };
            IntPtr pantalla = W.GetDC(IntPtr.Zero);
            memDC = W.CreateCompatibleDC(pantalla);
            dib = W.CreateDIBSection(pantalla, ref bi, 0, out bits, IntPtr.Zero, 0);
            W.ReleaseDC(IntPtr.Zero, pantalla);
            W.SelectObject(memDC, dib);
            lienzo = new Bitmap(bw, bh, bw * 4, PixelFormat.Format32bppPArgb, bits);
            gl = Graphics.FromImage(lienzo);
            gl.SmoothingMode = SmoothingMode.AntiAlias;
            gl.PixelOffsetMode = PixelOffsetMode.HighQuality;
            gl.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            Size = new Size(bw, bh);
        }

        void LiberarLienzo()
        {
            if (gl != null) { gl.Dispose(); gl = null; }
            if (lienzo != null) { lienzo.Dispose(); lienzo = null; }
            if (dib != IntPtr.Zero) { W.DeleteObject(dib); dib = IntPtr.Zero; }
            if (memDC != IntPtr.Zero) { W.DeleteDC(memDC); memDC = IntPtr.Zero; }
        }

        void Dibujar()
        {
            if (gl == null || !IsHandleCreated) return;
            gl.ResetTransform();
            gl.ResetClip();
            gl.Clear(Color.Transparent);
            float s = escala * dpi;
            gl.ScaleTransform(s, s);
            // Al irse desaparece justo en el borde de su pantalla, sin asomarse en el monitor de al lado.
            if (saliendo) gl.SetClip(new RectangleF((salMonitor.Left - Left) / s, -100, salMonitor.Width / s, DH + 200));
            Escena(gl);
            gl.Flush();
            var tam = new W.SIZE { cx = bw, cy = bh };
            var origen = new W.POINT();
            var mezcla = new W.BLENDFUNCTION { BlendOp = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
            IntPtr pantalla = W.GetDC(IntPtr.Zero);
            W.UpdateLayeredWindow(Handle, pantalla, IntPtr.Zero, ref tam, memDC, ref origen, 0, ref mezcla, 2);
            W.ReleaseDC(IntPtr.Zero, pantalla);
        }

        // ------------------------------------------------ animación
        static float Acercar(float v, float objetivo, float paso)
        {
            return v < objetivo ? Math.Min(objetivo, v + paso) : Math.Max(objetivo, v - paso);
        }

        void Tic(object sender, EventArgs e)
        {
            double ahora = reloj.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(0.1, ahora - t);
            t = ahora;
            if (saliendo) { TicSalida(dt); return; }

            // El mouse del gato sigue el movimiento de tu mouse y vuelve solo al centro.
            Point c = System.Windows.Forms.Cursor.Position;
            int dx = c.X - cursorPrevio.X, dy = c.Y - cursorPrevio.Y;
            cursorPrevio = c;
            if (dx != 0 || dy != 0) { ultimaActividad = t; ultimoMovMouse = t; }
            float k = 0.05f / dpi;
            mx = Math.Max(-14, Math.Min(14, mx + dx * k));
            my = Math.Max(-9, Math.Min(9, my + dy * k));
            float amortigua = Math.Min(1f, dt * 5f);
            mx -= mx * amortigua; my -= my * amortigua;

            bool bi = (W.GetAsyncKeyState(1) & 0x8000) != 0, bd = (W.GetAsyncKeyState(2) & 0x8000) != 0;
            if ((bi && !btnIzq) || (bd && !btnDer)) { golpeD = 1; ultimaActividad = t; ultimoClic = t; }
            btnIzq = bi; btnDer = bd;

            // Si se perdió el "soltar" de alguna tecla (por ejemplo al bloquear la PC), la libero.
            if (t > proxPurga)
            {
                proxPurga = t + 0.5;
                var sueltas = new List<uint>();
                foreach (uint vk in apretadas) if ((W.GetAsyncKeyState((int)vk) & 0x8000) == 0) sueltas.Add(vk);
                foreach (uint vk in sueltas) apretadas.Remove(vk);
            }

            // Mimos y enojo
            bool enojado = t < enojoHasta;
            bool cabeza = !enojado && t < mimoCabezaHasta, lomo = !enojado && t < mimoLomoHasta;
            ph = Acercar(ph, cabeza ? 1 : 0, dt * 6);
            pb = Acercar(pb, lomo ? 1 : 0, dt * 6);
            pe = Acercar(pe, enojado ? 1 : 0, dt * 8);
            if ((cabeza || lomo) && t > proxCorazon) { Corazon(cabeza); proxCorazon = t + 0.45; }
            if (enojado && t > proxBufido) { Particula(3, 40 + (float)(rnd.NextDouble() * 12), 112); proxBufido = t + 0.6; }

            // Música: si la PC suena un rato seguido, se pone los auriculares y mueve la cabeza.
            if (t > proxAudio)
            {
                proxAudio = t + 0.08;
                float pico = Audio.Pico();
                if (pico > 0.015f) { if (t - ultimoSonido > 1.5) sonandoDesde = t; ultimoSonido = t; }
                pulso = Math.Max(pulso * 0.6f, Math.Min(1f, pico * 2.5f));
            }
            bool conMusica = t - ultimoSonido < 1.5 && t - sonandoDesde > 1.2;
            musica = Acercar(musica, conMusica ? 1 : 0, dt * 3);
            if (conMusica) ultimaActividad = t; // escuchando música no se duerme
            if (musica > 0.9f && t > proxNota) { Particula(5, rnd.NextDouble() < 0.5 ? 50 : 222, 96); proxNota = t + 0.9 + rnd.NextDouble() * 0.8; }

            bool dormido = t - ultimaActividad > 60 && !cabeza && !lomo && !enojado;
            // Dormido: primero se hace un pan (patitas adentro) y después se recuesta de costado.
            sueno = Acercar(sueno, dormido ? 1 : 0, dt * (dormido ? 0.5f : 4f));
            if (dormido && sueno > 0.7f && t > proxZ) { Particula(2, 196 + 30 * sueno, 104 + 40 * sueno); proxZ = t + 1.1; }

            if (t > proxParpadeo) { parpadeoDesde = t; proxParpadeo = t + 2.5 + rnd.NextDouble() * 4; }

            // Patitas
            golpeI = Math.Max(0, golpeI - dt * 9); golpeD = Math.Max(0, golpeD - dt * 9);
            PointF objI = t - tiempoI < 0.7 ? teclaI : (sueno > 0 ? MetidaI : DescansoI);
            // La pata derecha va al mouse solo mientras lo usás; si no, descansa sobre el teclado.
            bool escribeD = t - tiempoD < 0.7;
            pataEnMouse = t - ultimoMovMouse < 1.5 || t - ultimoClic < 1.5 || btnIzq || btnDer;
            PointF objD = escribeD ? teclaD : (pataEnMouse ? new PointF(278 + mx, 268 + my) : (sueno > 0 ? MetidaD : DescansoD));
            float f = Math.Min(1f, dt * 22);
            pataI = Dibujo.Lerp(pataI, objI, f);
            pataD = Dibujo.Lerp(pataD, objD, escribeD ? f : Math.Min(1f, dt * 16));

            // Zarpazo: si el puntero anda cerca y no le estás haciendo mimos, le pega con la pata de ese lado.
            {
                float s0 = escala * dpi;
                float px = (c.X - Left) / s0, py = (c.Y - Top) / s0;
                float ex = (px - 140) / 190f, ey = (py - 165) / 170f;
                bool cerca = ex * ex + ey * ey < 1;
                bool mimos = mimando != 0 || btnIzq || btnDer || t < Math.Max(mimoCabezaHasta, mimoLomoHasta) + 1.2;
                if (cerca && !cercaAntes) proxZarpazo = Math.Max(proxZarpazo, t + 0.3);
                cercaAntes = cerca;
                double ez = t - zarpazoDesde;
                if (ez < ZSuelta && mimos) { zarpazoDesde = -9; ez = 9; }
                // Si dejás el puntero quieto un rato, pierde el interés.
                if (ez >= ZSuelta && cerca && !mimos && t - ultimoMovMouse < 2.5 && t > proxZarpazo)
                {
                    zarpazoDesde = t; ez = 0; zarpazoDer = px > 140; zarpazoPego = false;
                    proxZarpazo = t + 0.6 + rnd.NextDouble() * 0.7;
                }
                if (ez < ZSuelta)
                {
                    PointF h = zarpazoDer ? HombroD : HombroI;
                    PointF meta = Alcance(h, new PointF(px, py));
                    PointF prepara = new PointF(h.X + (zarpazoDer ? 16 : -16), h.Y - 34);
                    PointF actual = zarpazoDer ? pataD : pataI, p;
                    if (ez < ZPrepara) p = Dibujo.Lerp(actual, prepara, Math.Min(1f, dt * 20));
                    else if (ez < ZPega)
                    {
                        float u = (float)((ez - ZPrepara) / (ZPega - ZPrepara));
                        p = Dibujo.Lerp(prepara, meta, 1 - (1 - u) * (1 - u));
                    }
                    else
                    {
                        p = meta;
                        if (!zarpazoPego) { zarpazoPego = true; Particula(4, meta.X, meta.Y); }
                    }
                    if (zarpazoDer) pataD = p; else pataI = p;
                    ultimaActividad = t;
                }
            }

            // Pupilas: miran al puntero, o al teclado si estás escribiendo sin mover el mouse.
            float objOX, objOY;
            if (t - ultimaTecla < 1.2 && t - ultimoMovMouse > 0.8)
            {
                PointF p = t - tiempoI < t - tiempoD ? pataI : pataD;
                objOX = Math.Max(-6, Math.Min(6, (p.X - 140) / 15f)); objOY = 6;
            }
            else
            {
                float s = escala * dpi;
                float vx = c.X - (Left + 140 * s), vy = c.Y - (Top + 128 * s);
                float d = (float)Math.Sqrt(vx * vx + vy * vy);
                objOX = 0; objOY = 0;
                if (d > 1) { float cerca = Math.Min(1, d / (250 * dpi)); objOX = vx / d * 6 * cerca; objOY = vy / d * 6 * cerca; }
            }
            float fo = Math.Min(1f, dt * 12);
            ojoX += (objOX - ojoX) * fo; ojoY += (objOY - ojoY) * fo;

            // Teclitas y partículas
            for (int i = tapitas.Count - 1; i >= 0; i--)
            {
                var tp = tapitas[i];
                if (t - tp.nace > 1.25) { tapitas.RemoveAt(i); continue; }
                tp.x += tp.vx * dt; tp.y += tp.vy * dt; tp.vy *= 1 - dt * 0.9f; tp.rot += tp.vrot * dt;
            }
            for (int i = particulas.Count - 1; i >= 0; i--)
            {
                var p = particulas[i];
                if (t - p.nace > p.vida) { particulas.RemoveAt(i); continue; }
                if (p.tipo == 4) continue; // el golpe del zarpazo queda quieto
                p.y += p.vy * dt;
                p.x += (float)Math.Sin((t - p.nace) * 3 + p.semilla) * 12 * dt + (p.tipo == 2 ? 14 * dt : 0);
            }

            // Cuando no pasa nada dibuja menos veces por segundo para gastar menos.
            bool movido = t - ultimaActividad < 2 || tapitas.Count > 0 || ph > 0 || pb > 0 || pe > 0 || t - parpadeoDesde < 0.2
                || (sueno > 0 && sueno < 1) || musica > 0;
            double intervalo = dormido ? 0.066 : (movido ? 0 : 0.05);
            if (t - ultimoDibujo >= intervalo) { Dibujar(); ultimoDibujo = t; }
        }

        // ------------------------------------------------ despedida
        void Despedirse()
        {
            if (saliendo) return;
            Guardar();
            saliendo = true; saleDesde = t;
            bandeja.Visible = false;
            tapitas.Clear(); particulas.Clear();
            mimando = 0; zarpazoDesde = -9; mimoCabezaHasta = mimoLomoHasta = enojoHasta = -9;
            Cursor = Cursors.Default;
            // Se va por el costado más cercano de la pantalla donde está, esté donde esté.
            salMonitor = Screen.FromPoint(new Point(Left + bw / 2, Top + bh / 2)).Bounds;
            int centro = Left + (int)(140 * escala * dpi);
            salDir = centro >= salMonitor.Left + salMonitor.Width / 2 ? 1 : -1;
            salX = Left;
            float dist = salDir > 0 ? salMonitor.Right - Left : Right - salMonitor.Left;
            salVel = Math.Max(320 * dpi, dist / 3.2f); // aunque esté lejos del borde, no tarda más de unos segundos
        }

        // Fase de la caminata (0 si todavía no arrancó) y cuánto ya está en pose de caminar (0 a 1).
        void Caminata(out float fase, out float k)
        {
            fase = 0; k = 0;
            if (!saliendo) return;
            double tw = t - saleDesde - TCamina;
            if (tw <= 0) return;
            fase = (float)(tw * 10); k = (float)Math.Min(1, tw / 0.25);
        }

        void TicSalida(float dt)
        {
            ultimaActividad = t;
            double tau = t - saleDesde;
            ph = Acercar(ph, 0, dt * 6); pb = Acercar(pb, 0, dt * 6); pe = Acercar(pe, 0, dt * 8);
            mx -= mx * Math.Min(1f, dt * 5f); my -= my * Math.Min(1f, dt * 5f);
            PointF arribaI = new PointF(92, 194), arribaD = new PointF(190, 194);
            PointF pegaI = new PointF(58, 270), pegaD = new PointF(296, 274);
            PointF objI, objD; float f;
            if (tau < TSube) { objI = arribaI; objD = arribaD; f = Math.Min(1f, dt * 18); }
            else if (tau < TPega)
            {
                // manotazo para afuera: la izquierda barre el teclado y la derecha el mouse
                float u = (float)((tau - TSube) / (TPega - TSube)); u = 1 - (1 - u) * (1 - u);
                objI = Dibujo.Lerp(arribaI, pegaI, u); objD = Dibujo.Lerp(arribaD, pegaD, u); f = 1;
            }
            else if (tau < TAcomoda) { objI = pegaI; objD = pegaD; f = 1; }
            else
            {
                float fase, k; Caminata(out fase, out k);
                float sn = (float)Math.Sin(fase), cs = (float)Math.Cos(fase);
                objI = new PointF(112 + salDir * cs * 7, 284 - Math.Max(0, sn) * 13);
                objD = new PointF(168 - salDir * cs * 7, 284 - Math.Max(0, -sn) * 13);
                f = Math.Min(1f, dt * (tau < TCamina ? 10 : 25));
            }
            pataI = Dibujo.Lerp(pataI, objI, f);
            pataD = Dibujo.Lerp(pataD, objD, f);

            // Mira el teclado mientras lo tira y después para donde camina.
            float fo = Math.Min(1f, dt * 10);
            ojoX += ((tau < TCamina ? 0 : salDir * 6) - ojoX) * fo;
            ojoY += ((tau < TCamina ? 5 : 0) - ojoY) * fo;

            if (tau >= TCamina)
            {
                float tw = (float)(tau - TCamina);
                salX += salDir * salVel * Math.Min(1f, 0.15f + tw / 0.4f) * dt;
                Location = new Point((int)Math.Round(salX), Top);
                if (salDir > 0 ? salX >= salMonitor.Right : salX + bw <= salMonitor.Left) { Close(); return; }
            }
            Dibujar();
        }

        // Teclado y mouse volando después del manotazo.
        void Tirados(Graphics g, bool raton)
        {
            double tv = saliendo ? t - saleDesde - TPega : -1;
            if (tv > 1.2) return;
            var e = g.Save();
            if (tv > 0)
            {
                float u = (float)tv;
                if (raton)
                {
                    g.TranslateTransform(150 * u, -170 * u + 950 * u * u);
                    g.TranslateTransform(286, 277); g.RotateTransform(320 * u); g.TranslateTransform(-286, -277);
                }
                else
                {
                    g.TranslateTransform(-130 * u, -110 * u + 950 * u * u);
                    g.TranslateTransform(143, 272); g.RotateTransform(-70 * u); g.TranslateTransform(-143, -272);
                }
            }
            if (raton) DibujarRaton(g); else DibujarTeclado(g);
            g.Restore(e);
        }

        // Al caminar rebota un poquito y se inclina hacia donde va.
        void Andar(Graphics g, float fase, float k)
        {
            if (k <= 0) return;
            g.TranslateTransform(0, -Math.Abs((float)Math.Sin(fase)) * 4 * k);
            g.TranslateTransform(140, 272); g.RotateTransform(salDir * 4 * k); g.TranslateTransform(-140, -272);
        }

        bool Zarpando(bool derecha) { return t - zarpazoDesde < ZSuelta && zarpazoDer == derecha; }

        // Hasta dónde llega la pata desde el hombro, sin salirse del dibujo.
        static PointF Alcance(PointF h, PointF a)
        {
            const float largo = 118;
            float vx = a.X - h.X, vy = a.Y - h.Y, d = (float)Math.Sqrt(vx * vx + vy * vy);
            if (d > largo) { vx *= largo / d; vy *= largo / d; }
            return new PointF(Math.Max(16, Math.Min(DW - 16, h.X + vx)), Math.Max(14, Math.Min(DH - 12, h.Y + vy)));
        }

        void Corazon(bool cabeza)
        {
            int tipo = rnd.NextDouble() < 0.3 ? 1 : 0;
            if (cabeza) Particula(tipo, 140 + (float)(rnd.NextDouble() * 70 - 35), 68);
            else Particula(tipo, 150 + (float)(rnd.NextDouble() * 70 - 25), 165);
        }

        void Particula(int tipo, float x, float y)
        {
            particulas.Add(new Particula
            {
                tipo = tipo, x = x, y = y, vy = tipo == 2 ? -20 : (tipo == 3 ? -30 : (tipo == 4 ? 0 : -38)), nace = t,
                vida = tipo == 2 ? 2.4 : (tipo == 3 ? 0.9 : (tipo == 4 ? 0.28 : 1.6)), semilla = (float)(rnd.NextDouble() * 6.28), tam = 7 + (float)rnd.NextDouble() * 3
            });
            if (particulas.Count > 30) particulas.RemoveAt(0);
        }

        // ------------------------------------------------ teclado global
        IntPtr AlTeclado(int n, IntPtr w, IntPtr l)
        {
            if (n >= 0)
            {
                int msg = w.ToInt32();
                uint vk = (uint)Marshal.ReadInt32(l);
                if (msg == 0x100 || msg == 0x104) { if (apretadas.Add(vk)) { try { AlApretar(vk); } catch { } } }
                else if (msg == 0x101 || msg == 0x105) apretadas.Remove(vk);
            }
            return W.CallNextHookEx(hook, n, w, l);
        }

        static float ColX(int c) { return KX + c * (KW + KG); }
        static float FilaY(int f) { return KY + f * (KH + KG); }

        void AlApretar(uint vk)
        {
            if (saliendo) return;
            ultimaActividad = t; ultimaTecla = t;
            int fila, col;
            Posicion(vk, out fila, out col);
            bool espacio = fila == 3 && col >= 3 && col <= 8;
            PointF centro;
            // El teclado está girado hacia el gato: la barra espaciadora le queda cerca (fila de arriba).
            if (espacio) { col = 3; centro = new PointF((ColX(3) + ColX(8) + KW) / 2, FilaY(0) + KH / 2); }
            else centro = new PointF(ColX(11 - col) + KW / 2, FilaY(3 - fila) + KH / 2);
            brillo[fila * 12 + col] = t;

            bool izquierda = espacio ? (alterna = !alterna) : col >= 6;
            if (izquierda) { teclaI = centro; tiempoI = t; golpeI = 1; }
            else { teclaD = centro; tiempoD = t; golpeD = 1; }

            if (!verTeclas) return;
            string texto = verLetras ? Etiqueta(vk) : "";
            tapitas.Add(new Tapita
            {
                texto = texto, x = centro.X, y = centro.Y - 16, nace = t,
                vx = (float)(rnd.NextDouble() * 44 - 22), vy = -(float)(65 + rnd.NextDouble() * 30),
                rot = (float)(rnd.NextDouble() * 24 - 12), vrot = (float)(rnd.NextDouble() * 30 - 15),
                ancho = texto.Length <= 1 ? 22 : 12 + 6.5f * texto.Length
            });
            if (tapitas.Count > 24) tapitas.RemoveAt(0);
        }

        // Dónde cae cada tecla en el tecladito del gato (distribución española/latinoamericana).
        static void Posicion(uint vk, out int f, out int c)
        {
            const string r0 = "QWERTYUIOP", r1 = "ASDFGHJKL", r2 = "ZXCVBNM";
            if (vk >= 'A' && vk <= 'Z')
            {
                char ch = (char)vk; int i;
                if ((i = r0.IndexOf(ch)) >= 0) { f = 0; c = i; return; }
                if ((i = r1.IndexOf(ch)) >= 0) { f = 1; c = i; return; }
                f = 2; c = r2.IndexOf(ch) + 1; return;
            }
            if (vk >= '0' && vk <= '9') { f = 0; c = vk == '0' ? 9 : (int)(vk - '1'); return; }
            if (vk >= 0x60 && vk <= 0x69) { f = (int)((vk - 0x60) % 3); c = 9 + (int)((vk - 0x60) % 3); return; }
            switch (vk)
            {
                case 0x1B: case 0x09: f = 0; c = 0; return;            // Esc, Tab
                case 0x08: f = 0; c = 11; return;                       // borrar
                case 0xBA: case 0xBB: case 0xDB: f = 0; c = 10; return;
                case 0x14: f = 1; c = 0; return;                        // Bloq Mayús
                case 0xC0: f = 1; c = 9; return;                        // Ñ
                case 0xDE: case 0xDD: case 0xBF: f = 1; c = 10; return;
                case 0x0D: f = 1; c = 11; return;                       // Enter
                case 0x10: case 0xA0: case 0xE2: f = 2; c = 0; return;
                case 0xBC: f = 2; c = 8; return;
                case 0xBE: f = 2; c = 9; return;
                case 0xBD: case 0x26: f = 2; c = 10; return;
                case 0xA1: f = 2; c = 11; return;
                case 0x11: case 0xA2: f = 3; c = 0; return;
                case 0x5B: case 0x5C: f = 3; c = 1; return;
                case 0x12: case 0xA4: f = 3; c = 2; return;
                case 0x20: f = 3; c = 3; return;                        // espacio
                case 0xA5: case 0x25: f = 3; c = 9; return;
                case 0x28: f = 3; c = 10; return;
                case 0xA3: case 0x27: f = 3; c = 11; return;
            }
            f = (int)(vk % 3); c = (int)((vk * 7) % 12);
        }

        static string Etiqueta(uint vk)
        {
            switch (vk)
            {
                case 0x08: return "⌫"; case 0x09: return "Tab"; case 0x0D: return "⏎"; case 0x1B: return "Esc";
                case 0x20: return "␣"; case 0x14: return "⇪";
                case 0x10: case 0xA0: case 0xA1: return "⇧";
                case 0x11: case 0xA2: case 0xA3: return "Ctrl";
                case 0x12: case 0xA4: return "Alt"; case 0xA5: return "AltGr";
                case 0x5B: case 0x5C: return "⊞"; case 0x5D: return "☰";
                case 0x25: return "←"; case 0x26: return "↑"; case 0x27: return "→"; case 0x28: return "↓";
                case 0x2E: return "Supr"; case 0x2D: return "Ins"; case 0x24: return "Inicio"; case 0x23: return "Fin";
                case 0x21: return "RePág"; case 0x22: return "AvPág"; case 0x2C: return "ImpPt";
                case 0x6A: return "*"; case 0x6B: return "+"; case 0x6D: return "-"; case 0x6E: return "."; case 0x6F: return "/";
            }
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            if (vk >= 0x60 && vk <= 0x69) return ((char)('0' + vk - 0x60)).ToString();
            try
            {
                // La letra según la distribución de teclado de la ventana donde estás escribiendo (así sale la Ñ).
                IntPtr hkl = W.GetKeyboardLayout(W.GetWindowThreadProcessId(W.GetForegroundWindow(), IntPtr.Zero));
                uint ch = W.MapVirtualKeyEx(vk, 2, hkl) & 0xFFFF;
                if (ch >= 32) return char.ToUpper((char)ch).ToString();
            }
            catch { }
            return "•";
        }

        // ------------------------------------------------ escena
        void Escena(Graphics g)
        {
            float respira = (float)Math.Sin(t * 2.2) * 1.5f;
            bool dormido = t - ultimaActividad > 60 && ph == 0 && pb == 0 && pe == 0;
            float abierto = 1;
            double dp = (t - parpadeoDesde) / 0.16;
            if (dp >= 0 && dp < 1) abierto = (float)Math.Abs(dp * 2 - 1);

            // Cola: se mueve despacito; con mimos en el lomo se levanta y tiembla, como los gatos de verdad.
            float vaiven = (float)Math.Sin(t * 1.6) * 6f;
            float tiembla = pb * (float)Math.Sin(t * 28) * 2.5f;
            PointF ca = new PointF(195, 242);
            PointF c1 = Dibujo.Lerp(new PointF(248, 262), new PointF(236, 240), pb);
            PointF c2 = Dibujo.Lerp(new PointF(258, 208), new PointF(222, 160), pb);
            PointF punta = Dibujo.Lerp(new PointF(266 + vaiven, 180), new PointF(232 + tiembla, 110), pb);
            // Enojado: cola esponjada y latigueando.
            punta.X += (float)Math.Sin(t * 14) * 10 * pe;
            float grosorCola = 15 + 9 * pe;

            float giro = ph * 6f * (float)Math.Sin(t * 4.5);
            float fase, kc; Caminata(out fase, out kc);
            giro += salDir * 7 * kc;
            // Sueño: primera mitad se hace pan, segunda mitad se recuesta de costado.
            float pan = Math.Min(1, sueno * 2), costado = Math.Max(0, sueno * 2 - 1);
            costado = costado * costado * (3 - 2 * costado);
            dormido = dormido || sueno > 0.4f;
            // Música: cabecea al ritmo y se balancea de lado a lado.
            float cabeceo = musica * (3 + 5 * pulso) * Math.Abs((float)Math.Sin(t * Math.PI * 2));
            giro += musica * 7 * (float)Math.Sin(t * Math.PI) - 26 * costado;
            float cabX = -8 * costado, cabY = 14 * pan + 12 * costado + cabeceo;

            bool escribeI = t - tiempoI < 0.7, escribeD = t - tiempoD < 0.7;
            PointF pi = (Zarpando(false) || saliendo) ? pataI : new PointF(pataI.X, pataI.Y + (escribeI ? -6 + 7 * golpeI : 0));
            PointF pd = (Zarpando(true) || saliendo) ? pataD : new PointF(pataD.X, pataD.Y + (escribeD ? -6 + 7 * golpeD : (pataEnMouse ? -4 + 2 * golpeD : 0)));
            bool metidas = pan > 0.5f && !escribeI && !escribeD && !pataEnMouse;

            var ea = g.Save();
            Andar(g, fase, kc);
            Recostar(g, costado);
            // Como pan, las patitas quedan escondidas abajo del cuerpo.
            if (metidas) { Brazo(g, HombroI, pi); Brazo(g, HombroD, pd); }
            if (kc > 0)
            {
                // Patas de atrás: asoman abajo del cuerpo y pisan en diagonal con las de adelante.
                float sn = (float)Math.Sin(fase), cs = (float)Math.Cos(fase);
                PointF cadI = new PointF(92, 250), cadD = new PointF(188, 250);
                Brazo(g, cadI, Dibujo.Lerp(cadI, new PointF(86 - salDir * cs * 6, 282 - Math.Max(0, -sn) * 10), kc));
                Brazo(g, cadD, Dibujo.Lerp(cadD, new PointF(194 + salDir * cs * 6, 282 - Math.Max(0, sn) * 10), kc));
            }
            for (int pasada = 0; pasada < Dibujo.Pasadas; pasada++)
            {
                Dibujo.Cola(g, pasada, ca, c1, c2, punta, grosorCola);
                using (var p = new GraphicsPath())
                {
                    p.AddEllipse(65 - 3 * pe - 9 * pan, 148 - 4 * pb - 3 * pe - respira + 16 * pan, 150 + 6 * pe + 18 * pan, 124 + 3 * pe + respira - 16 * pan);
                    Dibujo.Mancha(g, pasada, p, 0);
                    if (pasada == 2) Dibujo.MarcasCuerpo(g, p);
                }
                var e = g.Save();
                PonerCabeza(g, giro, cabX, cabY);
                Dibujo.Cabeza(g, pasada, ph, pe);
                g.Restore(e);
            }
            var ec = g.Save();
            PonerCabeza(g, giro, cabX, cabY);
            Dibujo.Cara(g, ph, pb, pe, abierto, ojoX, ojoY, dormido);
            if (musica > 0) Auriculares(g, musica);
            g.Restore(ec);

            g.Restore(ea);
            Tirados(g, false);
            Tirados(g, true);
            ea = g.Save();
            Andar(g, fase, kc);
            Recostar(g, costado);
            if (!metidas) { Brazo(g, HombroI, pi); Brazo(g, HombroD, pd); }
            g.Restore(ea);

            foreach (var p in particulas) DibujarParticula(g, p);
            foreach (var tp in tapitas) DibujarTapita(g, tp);
        }

        static void PonerCabeza(Graphics g, float grados, float dx, float dy)
        {
            g.TranslateTransform(dx, dy);
            GirarCabeza(g, grados);
        }

        // Dormido de costado: se inclina todo el gato apoyándose a un lado.
        static void Recostar(Graphics g, float costado)
        {
            if (costado <= 0) return;
            g.TranslateTransform(0, 8 * costado);
            g.TranslateTransform(140, 272); g.RotateTransform(-14 * costado); g.TranslateTransform(-140, -272);
        }

        // Auriculares lima del estudio; aparecen bajando desde arriba (a = 0 a 1).
        static void Auriculares(Graphics g, float a)
        {
            int al = (int)(255 * Math.Min(1, a * 1.5f));
            var e = g.Save();
            g.TranslateTransform(0, (1 - a) * -40);
            using (var l = new Pen(Color.FromArgb(al, Dibujo.Borde), 13)) g.DrawArc(l, 62, 52, 156, 150, 180, 180);
            using (var l = new Pen(Color.FromArgb(al, 40, 40, 46), 8)) g.DrawArc(l, 62, 52, 156, 150, 180, 180);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? 52 : 206;
                using (var p = Dibujo.Redondeado(x, 106, 22, 44, 10))
                {
                    using (var l = new Pen(Color.FromArgb(al, Dibujo.Borde), 5)) g.DrawPath(l, p);
                    using (var b = new SolidBrush(Color.FromArgb(al, Dibujo.Lima))) g.FillPath(b, p);
                }
                using (var p = Dibujo.Redondeado(x + (i == 0 ? 14 : 2), 112, 6, 32, 3))
                using (var b = new SolidBrush(Color.FromArgb(al, 40, 40, 46))) g.FillPath(b, p);
            }
            g.Restore(e);
        }

        static void GirarCabeza(Graphics g, float grados)
        {
            g.TranslateTransform(140, 178); g.RotateTransform(grados); g.TranslateTransform(-140, -178);
        }

        static void Brazo(Graphics g, PointF hombro, PointF pata)
        {
            const float grosor = 19;
            PointF medio = Dibujo.Lerp(hombro, pata, 0.35f);
            using (var l = new Pen(Dibujo.Borde, grosor + Dibujo.GBorde * 2) { StartCap = LineCap.Flat, EndCap = LineCap.Round })
                g.DrawLine(l, medio, pata);
            using (var l = new Pen(Dibujo.Borde, Dibujo.GBorde * 2)) g.DrawEllipse(l, pata.X - 13, pata.Y - 9, 26, 18);
            Piel P = Dibujo.P;
            if (P.Contorno.A > 0)
            {
                using (var l = Dibujo.Redondo(P.Contorno, grosor + 3.5f)) { l.StartCap = LineCap.Flat; g.DrawLine(l, medio, pata); }
                using (var l = new Pen(P.Contorno, 3.5f)) g.DrawEllipse(l, pata.X - 13, pata.Y - 9, 26, 18);
            }
            using (var l = Dibujo.Redondo(P.Pelo, grosor)) g.DrawLine(l, hombro, pata);
            if (P.Rayas.A > 0)
                using (var l = new Pen(P.Rayas, grosor - 2)) { l.DashPattern = new[] { 0.35f, 0.6f }; g.DrawLine(l, Dibujo.Lerp(hombro, pata, 0.4f), Dibujo.Lerp(hombro, pata, 0.8f)); }
            using (var b = new SolidBrush(P.Patas)) g.FillEllipse(b, pata.X - 13, pata.Y - 9, 26, 18);
            if (P.Patas != P.Pelo && P.Contorno.A == 0)
                using (var l = new Pen(Color.FromArgb(255, 170, 170, 175), 1.5f)) g.DrawEllipse(l, pata.X - 13, pata.Y - 9, 26, 18);
        }

        static readonly Color TeclaCara = Color.FromArgb(255, 247, 246, 240), TeclaLado = Color.FromArgb(255, 192, 192, 186);
        static readonly Color NaranjaCara = Color.FromArgb(255, 247, 176, 36), NaranjaLado = Color.FromArgb(255, 196, 128, 18);

        static Color Mezclar(Color a, Color b, float f)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * f), (int)(a.G + (b.G - a.G) * f), (int)(a.B + (b.B - a.B) * f));
        }

        void DibujarTeclado(Graphics g)
        {
            using (var p = Dibujo.Redondeado(34, 237, 218, 70, 9))
            {
                using (var l = new Pen(Dibujo.Borde, 3.5f)) g.DrawPath(l, p);
                using (var b = new SolidBrush(Color.FromArgb(255, 30, 30, 35))) g.FillPath(b, p);
            }
            for (int f = 0; f < 4; f++)
                for (int c = 0; c < 12; c++)
                {
                    if (f == 3 && c > 3 && c <= 8) continue; // la barra espaciadora ocupa esas
                    // Girado 180°: la fila del espacio queda arriba, pegada al gato.
                    bool barra = f == 3 && c == 3;
                    float x = barra ? ColX(3) : ColX(11 - c), y = FilaY(3 - f), w = barra ? ColX(8) + KW - x : KW;
                    float luz = 0; double cuando;
                    if (brillo.TryGetValue(f * 12 + c, out cuando)) luz = Math.Max(0, 1 - (float)(t - cuando) / 0.3f);
                    bool naranja = (f == 1 && c == 11) || (f == 3 && c == 11);
                    Color cara = Mezclar(naranja ? NaranjaCara : TeclaCara, Dibujo.Lima, luz * 0.75f);
                    float hunde = 1.6f * luz;
                    using (var lado = Dibujo.Redondeado(x, y + 1.6f, w, KH - 1.6f, 2.5f))
                    using (var b = new SolidBrush(naranja ? NaranjaLado : TeclaLado)) g.FillPath(b, lado);
                    using (var arriba = Dibujo.Redondeado(x, y + hunde, w, KH - 1.6f, 2.5f))
                    using (var b = new SolidBrush(cara)) g.FillPath(b, arriba);
                }
        }

        void DibujarRaton(Graphics g)
        {
            using (var p = Dibujo.Redondeado(258, 246, 56, 62, 10))
            {
                using (var l = new Pen(Dibujo.Borde, 3.5f)) g.DrawPath(l, p);
                using (var b = new SolidBrush(Color.FromArgb(255, 42, 42, 48))) g.FillPath(b, p);
            }
            float cx = 285 + mx, cy = 277 + my;
            using (var cuerpo = new GraphicsPath())
            {
                cuerpo.AddEllipse(cx - 12, cy - 17, 24, 34);
                using (var b = new SolidBrush(TeclaCara)) g.FillPath(b, cuerpo);
                var e = g.Save();
                g.SetClip(cuerpo, CombineMode.Intersect);
                // Girado 180° como lo usaría el gato: los botones miran para afuera (abajo)
                // y, vistos desde acá, el izquierdo queda a la derecha.
                using (var b = new SolidBrush(Color.FromArgb(255, 200, 200, 194)))
                {
                    if (btnIzq) g.FillRectangle(b, cx, cy + 5, 12, 12);
                    if (btnDer) g.FillRectangle(b, cx - 12, cy + 5, 12, 12);
                }
                using (var l = new Pen(Color.FromArgb(255, 150, 150, 146), 1.2f))
                { g.DrawLine(l, cx, cy + 5, cx, cy + 17); g.DrawLine(l, cx - 12, cy + 5, cx + 12, cy + 5); }
                g.Restore(e);
                using (var b = new SolidBrush(Color.FromArgb(255, 60, 60, 66))) g.FillRectangle(b, cx - 1.5f, cy + 8, 3, 6);
                using (var l = new Pen(Color.FromArgb(255, 70, 70, 78), 1.4f)) g.DrawPath(l, cuerpo);
            }
        }

        void DibujarTapita(Graphics g, Tapita k)
        {
            float edad = (float)(t - k.nace);
            const float vida = 1.25f;
            float alfa = edad < vida - 0.45f ? 1 : Math.Max(0, (vida - edad) / 0.45f);
            float pop = edad < 0.14f ? 0.6f + 0.55f * (edad / 0.14f) : (edad < 0.24f ? 1.15f - 0.15f * ((edad - 0.14f) / 0.1f) : 1f);
            int a = (int)(255 * alfa);
            if (a <= 0) return;
            var e = g.Save();
            g.TranslateTransform(k.x, k.y); g.RotateTransform(k.rot); g.ScaleTransform(pop, pop);
            float w = k.ancho, h = 22;
            using (var sombra = Dibujo.Redondeado(-w / 2, -h / 2 + 3, w, h, 5))
            using (var b = new SolidBrush(Color.FromArgb(a, 150, 155, 165))) g.FillPath(b, sombra);
            using (var cara = Dibujo.Redondeado(-w / 2, -h / 2, w, h, 5))
            {
                using (var b = new SolidBrush(Color.FromArgb(a, 255, 255, 255))) g.FillPath(b, cara);
                using (var l = new Pen(Color.FromArgb(a, 70, 74, 84), 1.3f)) g.DrawPath(l, cara);
            }
            if (k.texto.Length > 0)
            {
                bool simbolo = false;
                foreach (char ch in k.texto) if (ch > 0x2000) simbolo = true;
                Font fu = simbolo ? fuenteSimbolo : (k.texto.Length > 2 ? fuenteChica : fuente);
                using (var b = new SolidBrush(Color.FromArgb(a, 30, 30, 34)))
                    g.DrawString(k.texto, fu, b, new RectangleF(-w / 2, -h / 2 - 0.5f, w, h), centrado);
            }
            g.Restore(e);
        }

        void DibujarParticula(Graphics g, Particula p)
        {
            float edad = (float)(t - p.nace), resto = (float)p.vida - edad;
            if (p.tipo == 4)
            {
                // Rayitas de golpe alrededor de donde pegó la pata.
                int ag = (int)(255 * Math.Max(0, Math.Min(1, resto / 0.15f)));
                float r1 = 14 + edad * 40, r2 = r1 + 7;
                for (int i = 0; i < 6; i++)
                {
                    double ang = p.semilla + i * Math.PI / 3;
                    float cs = (float)Math.Cos(ang), sn = (float)Math.Sin(ang);
                    PointF a1 = new PointF(p.x + cs * r1, p.y + sn * r1), a2 = new PointF(p.x + cs * r2, p.y + sn * r2);
                    using (var l = new Pen(Color.FromArgb(ag * 230 / 255, 255, 255, 255), 5f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(l, a1, a2);
                    using (var l = new Pen(Color.FromArgb(ag, NaranjaCara), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(l, a1, a2);
                }
                return;
            }
            int a = (int)(255 * Math.Max(0, Math.Min(1, Math.Min(edad / 0.15f, resto / 0.6f))));
            if (a <= 0) return;
            if (p.tipo == 0)
            {
                float s = p.tam * Math.Min(1, 0.5f + edad * 3);
                using (var c = Dibujo.Corazon(p.x, p.y, s))
                {
                    using (var l = new Pen(Color.FromArgb(a * 230 / 255, 255, 255, 255), 2.5f) { LineJoin = LineJoin.Round }) g.DrawPath(l, c);
                    using (var b = new SolidBrush(Color.FromArgb(a, 255, 104, 158))) g.FillPath(b, c);
                }
                return;
            }
            if (p.tipo == 5)
            {
                // Notita musical
                using (var camino = new GraphicsPath())
                {
                    camino.AddString(p.semilla > 3.14f ? "♪" : "♫", fuenteSimbolo.FontFamily, 0, 20, new PointF(p.x - 10, p.y - 12), StringFormat.GenericDefault);
                    using (var l = new Pen(Color.FromArgb(a * 230 / 255, 255, 255, 255), 4f) { LineJoin = LineJoin.Round }) g.DrawPath(l, camino);
                    using (var b = new SolidBrush(Color.FromArgb(a, 40, 40, 46))) g.FillPath(b, camino);
                }
                return;
            }
            string texto = p.tipo == 1 ? "prrr" : (p.tipo == 3 ? "hss!" : "Z");
            float tam = p.tipo == 1 ? 13 : (p.tipo == 3 ? 15 : 20 + edad * 9);
            Color color = p.tipo == 1 ? Color.FromArgb(255, 255, 104, 158)
                        : (p.tipo == 3 ? Color.FromArgb(255, 230, 60, 60) : Color.FromArgb(255, 120, 140, 230));
            using (var camino = new GraphicsPath())
            {
                camino.AddString(texto, familia, (int)(FontStyle.Bold | FontStyle.Italic), tam, new PointF(p.x - 12, p.y - 8), StringFormat.GenericDefault);
                using (var l = new Pen(Color.FromArgb(a * 230 / 255, 255, 255, 255), p.tipo == 2 ? 4f : 3f) { LineJoin = LineJoin.Round }) g.DrawPath(l, camino);
                using (var b = new SolidBrush(Color.FromArgb(a, color))) g.FillPath(b, camino);
            }
        }

        // ------------------------------------------------ mouse sobre el gato
        // 1 = cabeza, 2 = lomo, 3 = cola, 0 = el resto (de ahí se arrastra)
        int Zona(Point cliente)
        {
            float s = escala * dpi, x = cliente.X / s, y = cliente.Y / s;
            float hx = (x - 140) / 72f, hy = (y - 130) / 58f;
            if (hx * hx + hy * hy <= 1) return 1;
            if (y >= 38 && y < 112 && x >= 76 && x <= 204) return 1; // orejas
            if (y < 236)
            {
                float bx = (x - 140) / 77f, by = (y - 208) / 64f;
                if (bx * bx + by * by <= 1) return 2;
                if (x > 195 && x < 280 && y > 100) return 3; // cola
            }
            return 0;
        }

        void Mimar(int zona)
        {
            if (zona == 1) mimoCabezaHasta = t + 1.3; else mimoLomoHasta = t + 1.3;
            ultimaActividad = t;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || saliendo) return;
            int z = Zona(e.Location);
            if (z == 0)
            {
                // arrastrar la ventana
                W.ReleaseCapture();
                W.SendMessage(Handle, 0xA1 /* WM_NCLBUTTONDOWN */, (IntPtr)2 /* HTCAPTION */, IntPtr.Zero);
                Guardar();
                return;
            }
            if (z == 3)
            {
                // Tocarle la cola no le gusta nada.
                enojoHasta = t + 1.6;
                mimoCabezaHasta = mimoLomoHasta = -9;
                ultimaActividad = t;
                Particula(3, 44, 112); proxBufido = t + 0.6;
                return;
            }
            if (t < enojoHasta) return; // enojado no quiere mimos
            mimando = z;
            Mimar(z);
            Corazon(z == 1);
            proxCorazon = t + 0.3;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int z = Zona(e.Location);
            if (z != zonaCursor) { zonaCursor = z; Cursor = z == 0 ? Cursors.SizeAll : Cursors.Hand; }
            // Solo hay mimos haciendo clic (y arrastrando con el botón apretado), no al pasar por arriba.
            if (mimando != 0 && (z == 1 || z == 2) && e.Button == MouseButtons.Left && t >= enojoHasta) Mimar(z);
        }

        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); mimando = 0; }

        // ------------------------------------------------ menú, bandeja y ajustes
        static void AbrirWeb(string url)
        {
            try { System.Diagnostics.Process.Start(url); } catch { }
        }

        void ArmarMenu()
        {
            menu = new ContextMenuStrip();
            var tamano = new ToolStripMenuItem("Tamaño");
            var opciones = new[] { Tuple.Create("Chico", 0.6f), Tuple.Create("Mediano", 0.8f), Tuple.Create("Grande", 1.05f), Tuple.Create("Enorme", 1.4f) };
            foreach (var o in opciones)
            {
                float valor = o.Item2;
                var item = new ToolStripMenuItem(o.Item1) { Tag = valor };
                item.Click += delegate { CambiarEscala(valor); };
                tamano.DropDownItems.Add(item);
            }
            var pelaje = new ToolStripMenuItem("Pelaje");
            for (int i = 0; i < Piel.Todas.Length; i++)
            {
                int n = i;
                var item = new ToolStripMenuItem(Piel.Todas[i].Nombre) { Tag = n };
                item.Click += delegate { CambiarPiel(n); };
                pelaje.DropDownItems.Add(item);
            }
            var teclas = new ToolStripMenuItem("Teclitas flotantes");
            teclas.Click += delegate { verTeclas = !verTeclas; Guardar(); };
            var letras = new ToolStripMenuItem("Mostrar las letras (sacalo para escribir contraseñas)");
            letras.Click += delegate { verLetras = !verLetras; Guardar(); };
            var arriba = new ToolStripMenuItem("Siempre encima de las ventanas");
            arriba.Click += delegate { encima = !encima; TopMost = encima; Guardar(); };
            var inicio = new ToolStripMenuItem("Abrir al iniciar Windows");
            inicio.Click += delegate { ConWindows = !ConWindows; };
            var esquina = new ToolStripMenuItem("Volver a la esquina");
            esquina.Click += delegate { Location = Esquina(); Dibujar(); Guardar(); };
            var donar = new ToolStripMenuItem("Donar a Ctrl + Save Design Studio ♥");
            donar.DropDownItems.Add("Cafecito (pesos, Mercado Pago)", null, delegate { AbrirWeb("https://cafecito.app/controlsave"); });
            donar.DropDownItems.Add("Ko-fi (dólares, PayPal)", null, delegate { AbrirWeb("https://ko-fi.com/controlsave"); });
            var firma = new ToolStripMenuItem("Proyecto elaborado por Ctrl + Save Design Studio") { Enabled = false };
            var salir = new ToolStripMenuItem("Salir");
            salir.Click += delegate { Despedirse(); };

            menu.Items.AddRange(new ToolStripItem[] { tamano, pelaje, teclas, letras, arriba, inicio, esquina, new ToolStripSeparator(), donar, firma, salir });
            menu.Opening += delegate
            {
                foreach (ToolStripMenuItem i in tamano.DropDownItems) i.Checked = Math.Abs((float)i.Tag - escala) < 0.01f;
                foreach (ToolStripMenuItem i in pelaje.DropDownItems) i.Checked = (int)i.Tag == piel;
                teclas.Checked = verTeclas; letras.Checked = verLetras; letras.Enabled = verTeclas;
                arriba.Checked = encima; inicio.Checked = ConWindows;
            };
        }

        void CambiarEscala(float nueva)
        {
            int derecha = Right, abajo = Bottom;
            escala = nueva;
            CrearLienzo();
            Location = new Point(derecha - bw, abajo - bh);
            if (!EnPantalla()) Location = Esquina();
            Dibujar();
            Guardar();
        }

        Point Esquina()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            return new Point(wa.Right - bw - 8, wa.Bottom - bh);
        }

        bool EnPantalla()
        {
            var centro = new Point(Left + bw / 2, Top + bh / 2);
            foreach (var s in Screen.AllScreens) if (s.WorkingArea.Contains(centro)) return true;
            return false;
        }

        const string ClaveInicio = @"Software\Microsoft\Windows\CurrentVersion\Run";
        bool ConWindows
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(ClaveInicio)) return k != null && k.GetValue("Michi") != null; }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(ClaveInicio))
                {
                    if (value) k.SetValue("Michi", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("Michi", false);
                }
            }
        }

        Point? CargarAjustes()
        {
            try
            {
                if (!File.Exists(archivoAjustes)) return null;
                var v = new Dictionary<string, string>();
                foreach (string linea in File.ReadAllLines(archivoAjustes))
                {
                    int i = linea.IndexOf('=');
                    if (i > 0) v[linea.Substring(0, i).Trim()] = linea.Substring(i + 1).Trim();
                }
                string s;
                var inv = CultureInfo.InvariantCulture;
                if (v.TryGetValue("escala", out s)) { float e; if (float.TryParse(s, NumberStyles.Float, inv, out e) && e >= 0.3f && e <= 3f) escala = e; }
                if (v.TryGetValue("teclas", out s)) verTeclas = s == "1";
                if (v.TryGetValue("letras", out s)) verLetras = s == "1";
                if (v.TryGetValue("encima", out s)) encima = s == "1";
                if (v.TryGetValue("piel", out s)) { int n; if (int.TryParse(s, out n) && n >= 0 && n < Piel.Todas.Length) piel = n; }
                int x, y;
                if (v.ContainsKey("x") && v.ContainsKey("y") && int.TryParse(v["x"], out x) && int.TryParse(v["y"], out y)) return new Point(x, y);
            }
            catch { }
            return null;
        }

        void Guardar()
        {
            if (saliendo) return; // ya se guardó antes de irse; no guardar la posición fuera de pantalla
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(archivoAjustes));
                File.WriteAllLines(archivoAjustes, new[]
                {
                    "x=" + Left, "y=" + Top, "escala=" + escala.ToString(CultureInfo.InvariantCulture),
                    "teclas=" + (verTeclas ? "1" : "0"), "letras=" + (verLetras ? "1" : "0"), "encima=" + (encima ? "1" : "0"),
                    "piel=" + piel
                });
            }
            catch { }
        }
    }
}
