using Microsoft.Win32;
using Sepanta;
using Sepanta_Base_Plate;
using SkiaSharp;
using SkiaSharp.Views.Desktop;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static Sepanta.AccessReader;
using static Sepanta.Utils;

namespace Sepanta_Base_Plate_WPF
{
    public partial class MainWindow : Window
    {
        #region Fields

        private string forceUnit = "";
        private string lengthUnit = "mm";

        private Dictionary<string, int> columnsDict;
        private (double M_Plx, double M_Ply) Mpl;
        private ColumnSection ColumnSection = new ColumnSection();
        private readonly BasePlate BasePlate = new BasePlate();
        private BasePlate.CalculationResult CalculationResult = new BasePlate.CalculationResult();
        private static readonly double[] steelThicknesses =
        { 6, 8, 10, 12, 15, 20, 25, 30, 35, 40, 45, 50, 55, 60, 65, 70, 75, 80, 85, 90, 95, 100};

        private bool isCalculated = false;

        private float zoom = 1.0f;
        private float offsetX = 0f;
        private float offsetY = 0f;

        private bool isPanning = false; //consider

        private ImagePopup popup;

        private SKRect btnZoomIn;
        private SKRect btnZoomOut;
        private SKRect btnReset;
        private SKPoint lastMousePoint; //consider
        private SKPaint paintButton;  //consider
        private SKBitmap iconZoomIn;
        private SKBitmap iconZoomOut;
        private SKBitmap iconReset;

        #endregion

        public MainWindow()
        {
            InitializeComponent();
            InitializeButtons();
            InitializePaints();
            LoadIcons();
            SetupPopups();

            skControl.PaintSurface += Draw;

            txtLength.TextChanged += Redraw;
            txtWidth.TextChanged += Redraw;
            txtEx.TextChanged += Redraw;
            txtEy.TextChanged += Redraw;
            comboNb.SelectionChanged += (s, e) => Redraw(s, e);
            numericUpDownM.ValueChanged += (s, e) => Redraw(s, e);
            numericUpDownN.ValueChanged += (s, e) => Redraw(s, e);

            txtd.TextChanged += Redraw;
            comboAngle.SelectionChanged += (s, e) => Redraw(s, e);


            skControl.MouseDown += ZoomHandler;
            skControl.MouseWheel += SkControl_MouseWheel;
            skControl.MouseDown += SkControl_MouseDown;
            skControl.MouseMove += SkControl_MouseMove;
            skControl.MouseUp += SkControl_MouseUp;

            txtFilePath.IsReadOnly = true;
            txtResult.IsReadOnly = true;
            buttonNote.IsEnabled = false;

        }

        #region SkiaSharp

        private void InitializeButtons()
        {
            btnZoomIn = new SKRect(5, 5, 45, 45);
            btnZoomOut = new SKRect(50, 5, 90, 45);
            btnReset = new SKRect(95, 5, 135, 45);
        }

        private void InitializePaints()
        {
            paintButton = new SKPaint
            {
                Color = SKColors.LightGray,
                IsAntialias = true,
                Style = SKPaintStyle.Fill
            };
        }

        private void LoadIcons()
        {
            // مسیر دایرکتوری اجرا + فولدر Images
            string resPath = Path.Combine(AppContext.BaseDirectory, "Images");

            // بارگذاری آیکون‌ها
            using (var stream = File.OpenRead(Path.Combine(resPath, "zoom_in.png")))
                iconZoomIn = SKBitmap.Decode(stream);

            using (var stream = File.OpenRead(Path.Combine(resPath, "zoom_out.png")))
                iconZoomOut = SKBitmap.Decode(stream);

            using (var stream = File.OpenRead(Path.Combine(resPath, "reset.png")))
                iconReset = SKBitmap.Decode(stream);
        }

        // بررسی دقیق و مفهومی در آینده انجام شود
        private void ZoomHandler(object sender, MouseEventArgs e)
        {
            // مختصات موس نسبت به skControl
            var pos = e.GetPosition(skControl);
            var point = new SKPoint((float)pos.X, (float)pos.Y);

            // چک می‌کنیم موس داخل کدام دکمه است
            if (btnZoomIn.Contains(point))
            {
                zoom *= 1.1f;  // زوم +10%
                skControl.InvalidateVisual();
            }
            else if (btnZoomOut.Contains(point))
            {
                zoom /= 1.1f;  // زوم -10%
                skControl.InvalidateVisual();
            }
            else if (btnReset.Contains(point))
            {
                zoom = 1.0f;
                offsetX = 0;
                offsetY = 0;
                skControl.InvalidateVisual();
            }
        }

        private void SkControl_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            float oldZoom = zoom;

            if (e.Delta > 0)
                zoom *= 1.1f; // زوم +10%
            else
                zoom /= 1.1f; // زوم -10%

            // مختصات موس نسبت به skControl
            var pos = e.GetPosition(skControl);
            float mouseX = (float)pos.X;
            float mouseY = (float)pos.Y;

            // زوم حول موس
            offsetX -= (mouseX / oldZoom - mouseX / zoom);
            offsetY -= (mouseY / oldZoom - mouseY / zoom);

            skControl.InvalidateVisual();
        }

        private void SkControl_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var pos = e.GetPosition(skControl);
            var point = new SKPoint((float)pos.X, (float)pos.Y);

            // چک دکمه‌ها
            if (btnZoomIn.Contains(point))
            {
                zoom *= 1.1f;
                skControl.InvalidateVisual();
                return;
            }
            else if (btnZoomOut.Contains(point))
            {
                zoom /= 1.1f;
                skControl.InvalidateVisual();
                return;
            }
            else if (btnReset.Contains(point))
            {
                zoom = 1.0f;
                offsetX = 0;
                offsetY = 0;
                skControl.InvalidateVisual();
                return;
            }

            // شروع Pan
            isPanning = true;
            lastMousePoint = point;
        }

        private void SkControl_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isPanning) return;

            var pos = e.GetPosition(skControl);
            var point = new SKPoint((float)pos.X, (float)pos.Y);

            offsetX += (point.X - lastMousePoint.X) / zoom;
            offsetY += (point.Y - lastMousePoint.Y) / zoom;

            lastMousePoint = point;
            skControl.InvalidateVisual();
        }

        private void SkControl_MouseUp(object sender, MouseEventArgs e)
        {
            isPanning = false;
        }

        #endregion

        private Window imagePopupWindow; // فقط یک بار در کلاس

        private void SetupPopups()
        {
            AttachPopup(txtLength, "B.png");
            AttachPopup(txtWidth, "D.png");
            AttachPopup(txtEx, "ex.png");
            AttachPopup(txtEy, "ey.png");
            AttachPopup(txtC, "Foundation.png");
        }

        private void AttachPopup(FrameworkElement ctrl, string imageName)
        {
            ctrl.MouseEnter += (s, e) =>
            {
                imagePopupWindow = new Window
                {
                    Width = 200,
                    Height = 200,
                    WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize,
                    ShowInTaskbar = false,
                    Topmost = true,
                    Content = new Image
                    {
                        Source = new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory, "Images", imageName))),
                        Stretch = System.Windows.Media.Stretch.Uniform
                    }
                };

                // تبدیل مختصات به screen
                var screenPoint = ctrl.PointToScreen(new Point(ctrl.ActualWidth, 0));

                imagePopupWindow.Left = screenPoint.X;
                imagePopupWindow.Top = screenPoint.Y;

                imagePopupWindow.Show();
            };

            ctrl.MouseLeave += (s, e) =>
            {
                imagePopupWindow?.Close();
                imagePopupWindow = null;
            };
        }

        private void ComboColumn_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFilePath.Text)) return;

            string label = comboColumn.Text; // یا comboColumn.SelectedItem?.ToString()
            if (string.IsNullOrWhiteSpace(label)) return;

            if (!columnsDict.TryGetValue(label, out int uniqueName))
                return;

            string sectionName = GetSectionName(txtFilePath.Text, uniqueName);
            if (string.IsNullOrWhiteSpace(sectionName))
            {
                labelh.Content = "";
                labelb.Content = "";
                labeltf.Content = "";
                labeltw.Content = "";
                ColumnSection = null;
                return;
            }

            ColumnSection = GetSectionProp(txtFilePath.Text, sectionName);
            if (ColumnSection != null)
            {
                double h_cm = ConvertTo_cm(ColumnSection.H, lengthUnit);
                double b_cm = ConvertTo_cm(ColumnSection.B, lengthUnit);
                double tf_cm = ConvertTo_cm(ColumnSection.Tf, lengthUnit);
                double tw_cm = ConvertTo_cm(ColumnSection.Tw, lengthUnit);

                labelh.Content = $"h= {h_cm} cm";
                labelb.Content = $"b= {b_cm} cm";
                labeltf.Content = $"tf= {tf_cm} cm";
                labeltw.Content = $"tw= {tw_cm} cm";

                // دوباره بکش
                skControl.InvalidateVisual();
            }
            else
            {
                labelh.Content = "";
                labelb.Content = "";
                labeltf.Content = "";
                labeltw.Content = "";
                ColumnSection = null;
            }
        }

        private void CheckBoxSimple_Checked(object sender, RoutedEventArgs e)
        {
            if (checkBoxSimple.IsChecked == true)
                checkBoxFixed.IsChecked = false;
        }

        private void CheckBoxFixed_Checked(object sender, RoutedEventArgs e)
        {
            if (checkBoxFixed.IsChecked == true)
                checkBoxSimple.IsChecked = false;
        }

        private void Redraw(object sender, RoutedEventArgs e)
        {
            skControl.InvalidateVisual();
        }

        private void DrawToolbar(SKCanvas canvas)
        {
            // رسم مستطیل دکمه‌ها
            canvas.DrawRect(btnZoomIn, paintButton);
            canvas.DrawRect(btnZoomOut, paintButton);
            canvas.DrawRect(btnReset, paintButton);

            // رسم آیکون‌ها
            if (iconZoomIn != null)
                canvas.DrawBitmap(iconZoomIn, btnZoomIn);

            if (iconZoomOut != null)
                canvas.DrawBitmap(iconZoomOut, btnZoomOut);

            if (iconReset != null)
                canvas.DrawBitmap(iconReset, btnReset);
        }

        private void DrawBasePlate(SKCanvas canvas, SKImageInfo info)
        {

            float.TryParse(txtLength.Text, out float length);
            float.TryParse(txtWidth.Text, out float width);

            if (length <= 0 || width <= 0)
            {
                return;
            }

            DrawingParams p = DrawingParams.CalculateDrawingParams(length, width, info);

            float rectWidth = length * p.Scale;
            float rectHeight = width * p.Scale;

            var fillPaint = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                Color = SKColors.LightSlateGray,
                IsAntialias = true
            };

            var borderPaint = new SKPaint
            {
                Color = SKColors.Black,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1,
                IsAntialias = true
            };

            canvas.DrawRect(p.StartX, p.StartY, rectWidth, rectHeight, fillPaint);

            canvas.DrawRect(p.StartX, p.StartY, rectWidth, rectHeight, borderPaint);
        }

        private void DrawColumnSection(SKCanvas canvas, SKImageInfo info)
        {
            if (ColumnSection.H == 0) return;

            float.TryParse(txtLength.Text, out float length);
            float.TryParse(txtWidth.Text, out float width);
            float.TryParse(txtEx.Text, out float ex);
            float.TryParse(txtEy.Text, out float ey);

            DrawingParams p = DrawingParams.CalculateDrawingParams(length, width, info);

            float H = (float)ConvertTo_cm(ColumnSection.H, lengthUnit);
            float B = (float)ConvertTo_cm(ColumnSection.B, lengthUnit);
            float Hin = (float)(ConvertTo_cm(ColumnSection.H, lengthUnit) - 2 * ConvertTo_cm(ColumnSection.Tf, lengthUnit));
            float Bin = (float)(ConvertTo_cm(ColumnSection.B, lengthUnit) - 2 * ConvertTo_cm(ColumnSection.Tw, lengthUnit));

            // گرفتن ex و ey از TextBox

            float rectWidth = B * p.Scale;
            float rectHeight = H * p.Scale;

            // مرکز صفحه + جابجایی Ex و Ey
            float columnCenterX = p.CenterX + ex * p.Scale;
            float columnCenterY = p.CenterY - ey * p.Scale;

            float left = columnCenterX - rectWidth / 2f;
            float top = columnCenterY - rectHeight / 2f;

            // براش‌ها
            var paintOuter = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                Color = SKColors.SteelBlue
            };

            var paintInner = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                Color = SKColors.LightSlateGray
            };

            var border = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                Color = SKColors.Black,
                StrokeWidth = 2
            };

            // 🔹 مستطیل بیرونی
            canvas.DrawRect(left, top, rectWidth, rectHeight, paintOuter);

            if (Hin > 0 && Bin > 0)
            {
                float innerWidth = Bin * p.Scale;
                float innerHeight = Hin * p.Scale;

                float innerLeft = columnCenterX - innerWidth / 2f;
                float innerTop = columnCenterY - innerHeight / 2f;

                canvas.DrawRect(innerLeft, innerTop, innerWidth, innerHeight, paintInner);
                canvas.DrawRect(innerLeft, innerTop, innerWidth, innerHeight, border);
            }

            canvas.DrawRect(left, top, rectWidth, rectHeight, border);
        }

        private void DrawAngles(SKCanvas canvas, SKImageInfo info)
        {
            if (ColumnSection.H == 0) return;

            // رنگ و استایل نبشی
            var fillPaint = new SKPaint
            {
                Color = SKColors.CornflowerBlue,
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };

            var borderPaint = new SKPaint
            {
                Color = SKColors.Black,
                Style = SKPaintStyle.Stroke,
                StrokeWidth = 1,
                IsAntialias = true
            };

            // الگوی هاشور برای جوش
            float spacing = 6;
            var patternBitmap = new SKBitmap((int)spacing, (int)spacing);
            using (var patternCanvas = new SKCanvas(patternBitmap))
            {
                patternCanvas.Clear(SKColors.Transparent);
                var hatchLine = new SKPaint
                {
                    Color = SKColor.Parse("#c62828"),
                    StrokeWidth = 2,
                    IsAntialias = true
                };
                patternCanvas.DrawLine(0, spacing, spacing, 0, hatchLine);
            }

            var hatchShader = SKShader.CreateBitmap(patternBitmap, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat);

            var fillPaintWeld = new SKPaint
            {
                Shader = hatchShader,
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };

            // پارامترها
            float.TryParse(txtLength.Text, out float length);
            float.TryParse(txtWidth.Text, out float width);
            float.TryParse(txtEx.Text, out float ex);
            float.TryParse(txtEy.Text, out float ey);

            DrawingParams p = DrawingParams.CalculateDrawingParams(length, width, info);

            string text = comboAngle.Text.Replace("L", "");
            string[] parts = text.Split('x');
            if (parts.Length != 3) return;

            if (!double.TryParse(parts[0], out double leg1)) return;
            if (!double.TryParse(parts[2], out double thickness)) return;

            leg1 /= 10;
            thickness /= 10;

            double colH = ConvertTo_cm(ColumnSection.H, lengthUnit);
            double colB = ConvertTo_cm(ColumnSection.B, lengthUnit);

            float columnCenterX = p.CenterX + ex * p.Scale;
            float columnCenterY = p.CenterY - ey * p.Scale;

            float colB_scaled = (float)(colB * p.Scale);
            float colH_scaled = (float)(colH * p.Scale);
            float leg1_scaled = (float)(leg1 * p.Scale);
            float thickness_scaled = (float)(thickness * p.Scale);
            float weld = thickness_scaled / 2;

            // =====================
            // LEFT SIDE
            // =====================
            if (length * p.Scale / 2 - colB_scaled / 2 + ex * p.Scale >= leg1_scaled + weld)
            {
                var leftRect = new SKRect(columnCenterX - colB_scaled / 2f - leg1_scaled,
                                      columnCenterY - colH_scaled / 4f,
                                      columnCenterX - colB_scaled / 2f,
                                      columnCenterY + colH_scaled / 4f);
                canvas.DrawRect(leftRect, fillPaint);
                canvas.DrawRect(leftRect, borderPaint);

                var leftRect2 = new SKRect(columnCenterX - colB_scaled / 2f - thickness_scaled,
                                          columnCenterY - colH_scaled / 4f,
                                          columnCenterX - colB_scaled / 2f,
                                          columnCenterY + colH_scaled / 4f);
                canvas.DrawRect(leftRect2, fillPaint);
                canvas.DrawRect(leftRect2, borderPaint);

                // جوش‌های سمت چپ
                var leftweld1 = new SKRect(columnCenterX - colB_scaled / 2f - weld,
                                          columnCenterY - colH_scaled / 4f,
                                          columnCenterX - colB_scaled / 2f,
                                          columnCenterY + colH_scaled / 4f);
                var leftweld2 = new SKRect(columnCenterX - colB_scaled / 2f - leg1_scaled - weld,
                                          columnCenterY - colH_scaled / 4f,
                                          columnCenterX - colB_scaled / 2f - leg1_scaled,
                                          columnCenterY + colH_scaled / 4f);
                canvas.DrawRect(leftweld1, fillPaintWeld);
                canvas.DrawRect(leftweld2, fillPaintWeld);
            }

            // =====================
            // RIGHT SIDE
            // =====================
            if (length * p.Scale / 2 - colB_scaled / 2 - ex * p.Scale >= leg1_scaled + weld)
            {
                var rightRect = new SKRect(columnCenterX + colB_scaled / 2f,
                                           columnCenterY - colH_scaled / 4f,
                                           columnCenterX + colB_scaled / 2f + leg1_scaled,
                                           columnCenterY + colH_scaled / 4f);
                canvas.DrawRect(rightRect, fillPaint);
                canvas.DrawRect(rightRect, borderPaint);

                var rightRect2 = new SKRect(columnCenterX + colB_scaled / 2f,
                                           columnCenterY - colH_scaled / 4f,
                                           columnCenterX + colB_scaled / 2f + thickness_scaled,
                                           columnCenterY + colH_scaled / 4f);
                canvas.DrawRect(rightRect2, fillPaint);
                canvas.DrawRect(rightRect2, borderPaint);

                // جوش‌های سمت راست
                var rightweld1 = new SKRect(columnCenterX + colB_scaled / 2f,
                                           columnCenterY - colH_scaled / 4f,
                                           columnCenterX + colB_scaled / 2f + weld,
                                           columnCenterY + colH_scaled / 4f);
                var rightweld2 = new SKRect(columnCenterX + colB_scaled / 2f + leg1_scaled,
                                           columnCenterY - colH_scaled / 4f,
                                           columnCenterX + colB_scaled / 2f + leg1_scaled + weld,
                                           columnCenterY + colH_scaled / 4f);
                canvas.DrawRect(rightweld1, fillPaintWeld);
                canvas.DrawRect(rightweld2, fillPaintWeld);
            }
            // =====================
            // TOP SIDE
            // =====================
            if (width * p.Scale / 2 - colH_scaled / 2 - ey * p.Scale >= leg1_scaled + weld)
            {

                var topRect = new SKRect(columnCenterX - colB_scaled / 4f,
                                     columnCenterY - colH_scaled / 2f - leg1_scaled,
                                     columnCenterX + colB_scaled / 4f,
                                     columnCenterY - colH_scaled / 2f);
                canvas.DrawRect(topRect, fillPaint);
                canvas.DrawRect(topRect, borderPaint);

                var topRect2 = new SKRect(columnCenterX - colB_scaled / 4f,
                                         columnCenterY - colH_scaled / 2f - thickness_scaled,
                                         columnCenterX + colB_scaled / 4f,
                                         columnCenterY - colH_scaled / 2f);
                canvas.DrawRect(topRect2, fillPaint);
                canvas.DrawRect(topRect2, borderPaint);

                // جوش‌های بالا
                var topweld1 = new SKRect(columnCenterX - colB_scaled / 4f,
                                         columnCenterY - colH_scaled / 2f - weld,
                                         columnCenterX + colB_scaled / 4f,
                                         columnCenterY - colH_scaled / 2f);
                var topweld2 = new SKRect(columnCenterX - colB_scaled / 4f,
                                         columnCenterY - colH_scaled / 2f - leg1_scaled - weld,
                                         columnCenterX + colB_scaled / 4f,
                                         columnCenterY - colH_scaled / 2f - leg1_scaled);
                canvas.DrawRect(topweld1, fillPaintWeld);
                canvas.DrawRect(topweld2, fillPaintWeld);
            }

            // =====================
            // BOTTOM SIDE
            // =====================
            if (width * p.Scale / 2 - colH_scaled / 2 + ey * p.Scale >= leg1_scaled + weld)
            {

                var bottomRect = new SKRect(columnCenterX - colB_scaled / 4f,
                                        columnCenterY + colH_scaled / 2f,
                                        columnCenterX + colB_scaled / 4f,
                                        columnCenterY + colH_scaled / 2f + leg1_scaled);
                canvas.DrawRect(bottomRect, fillPaint);
                canvas.DrawRect(bottomRect, borderPaint);

                var bottomRect2 = new SKRect(columnCenterX - colB_scaled / 4f,
                                            columnCenterY + colH_scaled / 2f,
                                            columnCenterX + colB_scaled / 4f,
                                            columnCenterY + colH_scaled / 2f + thickness_scaled);
                canvas.DrawRect(bottomRect2, fillPaint);
                canvas.DrawRect(bottomRect2, borderPaint);

                // جوش‌های پایین
                var bottomweld1 = new SKRect(columnCenterX - colB_scaled / 4f,
                                            columnCenterY + colH_scaled / 2f,
                                            columnCenterX + colB_scaled / 4f,
                                            columnCenterY + colH_scaled / 2f + weld);
                var bottomweld2 = new SKRect(columnCenterX - colB_scaled / 4f,
                                            columnCenterY + colH_scaled / 2f + leg1_scaled,
                                            columnCenterX + colB_scaled / 4f,
                                            columnCenterY + colH_scaled / 2f + leg1_scaled + weld);
                canvas.DrawRect(bottomweld1, fillPaintWeld);
                canvas.DrawRect(bottomweld2, fillPaintWeld);
            }
        }

        private void DrawBoltHoles(SKCanvas canvas, SKImageInfo info,
        double length, double width, double ex, double ey, double column_H, double column_B,
        double boltDiameter, int boltsX, int boltsY, double edgeDistance)
        {
            var boltLayout = BoltLayout.GetBoltCoordinates(
                length, width, ex, ey, column_H, column_B,
                boltDiameter, boltsX, boltsY, edgeDistance
            );

            // 🎨 Paint‌ها
            var nutBorderPaint = new SKPaint { Style = SKPaintStyle.Stroke, Color = SKColors.Black, StrokeWidth = 1f, IsAntialias = true };
            var nutFillPaint = new SKPaint { Style = SKPaintStyle.Fill, Color = SKColor.Parse("#d1cfcf"), IsAntialias = true };
            var rebarBorderPaint = new SKPaint { Style = SKPaintStyle.Stroke, Color = SKColors.Black, StrokeWidth = 1f, IsAntialias = true };
            var rebarFillPaint = new SKPaint { Style = SKPaintStyle.Fill, Color = SKColor.Parse("#c62828"), IsAntialias = true };
            var threadPaint = new SKPaint { Style = SKPaintStyle.Stroke, Color = SKColors.Black, StrokeWidth = 0.5f, IsAntialias = true };

            // مقیاس
            double scaleX = info.Width / length;
            double scaleY = info.Height / width;
            double scale = Math.Min(scaleX, scaleY) * 0.9;

            double rectWidth = length * scale;
            double rectHeight = width * scale;
            double startX = (info.Width - rectWidth) / 2.0;
            double startY = (info.Height - rectHeight) / 2.0;

            foreach (var bolt in boltLayout.Bolts)
            {
                double x = startX + bolt.X * scale;
                double y = startY + (width - bolt.Y) * scale;

                double radius = (boltDiameter / 2.0) * scale;
                double nutRadius = radius * 2.0;

                // 🔶 مهره شش‌ضلعی
                var path = new SKPath();
                for (int i = 0; i < 6; i++)
                {
                    double angle = Math.PI / 3 * i - Math.PI / 6;
                    double px = x + nutRadius * Math.Cos(angle);
                    double py = y + nutRadius * Math.Sin(angle);
                    if (i == 0) path.MoveTo((float)px, (float)py);
                    else path.LineTo((float)px, (float)py);
                }
                path.Close();
                canvas.DrawPath(path, nutFillPaint);
                canvas.DrawPath(path, nutBorderPaint);

                // 🔴 میلگرد با حاشیه مشکی
                canvas.DrawCircle((float)x, (float)y, (float)radius, rebarFillPaint);
                canvas.DrawCircle((float)x, (float)y, (float)radius, rebarBorderPaint);

                // ⚙️ دایره‌ی رزوه
                double threadRadius = radius * 0.8;
                canvas.DrawCircle((float)x, (float)y, (float)threadRadius, threadPaint);
            }
        }

        private void Draw(object sender, SKPaintSurfaceEventArgs e)
        {
            var canvas = e.Surface.Canvas;
            canvas.Clear(SKColors.White);

            canvas.Save();
            canvas.Scale(zoom);
            canvas.Translate(offsetX, offsetY);

            // ------------------------------------------------------------------
            // 1. استخراج و پارس کردن تمام پارامترهای مورد نیاز
            // ------------------------------------------------------------------

            // پارس ابعاد صفحه و خروج از مرکزیت (در CM)
            float.TryParse(txtLength.Text, out float length);
            float.TryParse(txtWidth.Text, out float width);
            float.TryParse(txtEx.Text, out float ex);
            float.TryParse(txtEy.Text, out float ey);

            // پارس قطر پیچ (در MM از ComboBox)
            string boltText = comboNb.Text.Replace("Ø", "");
            float.TryParse(boltText, out float boltDiameter);
            // تبدیل قطر پیچ از MM به CM برای استفاده در ترسیمات (10 /)
            boltDiameter /= 10;

            // پارس تعداد پیچ‌ها و فاصله لبه (txtd.Text در کد شما)
            int boltsY = (int)numericUpDownN.Value;
            int boltsX = (int)numericUpDownM.Value;
            float.TryParse(txtd.Text, out float edgeDistance);

            // متغیرهای بخش ستون و واحد (استفاده از فیلدهای کلاس)
            ColumnSection columnSection = ColumnSection;
            string unit = lengthUnit;

            // --- محاسبه ابعاد ستون (column_H, column_B) برای DrawBoltHoles ---
            double column_H = 0.0;
            double column_B = 0.0;

            if (columnSection != null)
            {
                // فرض می‌کنیم ConvertTo_cm در دسترس است.
                column_H = ConvertTo_cm(columnSection.H, unit);
                column_B = ConvertTo_cm(columnSection.B, unit);
            }
            // ------------------------------------------------------------------

            // 2. اعتبارسنجی و ترسیم
            if (length > 0 && width > 0 && boltsX > 0 && boltsY > 0)
            {
                // 🔹 ترتیب صحیح ترسیم (از زیر به رو)
                // توابع زیر پارامترهای خود را مستقیماً از TextBoxها می‌خوانند،
                // بنابراین نیازی به ارسال پارامترهای length, width, ex, ey ندارند.

                DrawBasePlate(canvas, e.Info);    // 1. صفحه ستون (زیرین‌ترین لایه)

                DrawColumnSection(canvas, e.Info); // 2. مقطع ستون (روی صفحه ستون)

                DrawAngles(canvas, e.Info);       // 3. نبشی‌ها (روی مقطع ستون)

                // ✅ فراخوانی متد DrawBoltHoles با امضای صحیح (12 پارامتر)
                // تبدیل صریح (Cast) از float به double انجام می‌شود تا با امضای تابع منطبق باشد.
                DrawBoltHoles(
                    canvas, e.Info,
                    (double)length, (double)width, (double)ex, (double)ey,
                    column_H, column_B,
                    (double)boltDiameter, boltsX, boltsY, (double)edgeDistance
                );
            }
            // ------------------------------------------------------------------

            canvas.Restore();

            DrawToolbar(canvas); // آیکون‌ها
        }

        private void BtnBrowse_Click(object sender, RoutedEventArgs e)
        {
            txtFilePath.Background = Brushes.LightGray;

            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Access Database Files (*.accdb;*.mdb)|*.accdb;*.mdb|All files (*.*)|*.*",
                Title = "Select Access Database"
            };

            bool? result = ofd.ShowDialog();
            if (result == true)
            {
                txtFilePath.Text = ofd.FileName;

                string[] requiredTables = new string[]
                {
            "Program Control",
            "Story Data",
            "Column Connectivity",
            "Frame Assignments - Sections",
            "Frame Sections",
            "Column Forces",
            "Material Properties - Steel"
                };

                string ext = Path.GetExtension(txtFilePath.Text).ToLower();
                if (ext != ".accdb" && ext != ".mdb")
                {
                    System.Windows.MessageBox.Show("Please select a valid Access file (*.accdb or *.mdb).", "Error",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                    txtFilePath.Background = Brushes.LightPink;
                    txtFilePath.Focus();
                    return;
                }

                var missingTables = new List<string>();

                using (var connection = new OleDbConnection(
                           $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={ofd.FileName};Persist Security Info=False;"))
                {
                    connection.Open();
                    var schema = connection.GetSchema("Tables");

                    var tableNames = new HashSet<string>();
                    foreach (DataRow row in schema.Rows)
                    {
                        tableNames.Add(row["TABLE_NAME"].ToString());
                    }

                    foreach (var table in requiredTables)
                    {
                        if (!tableNames.Contains(table))
                            missingTables.Add(table);
                    }
                }

                if (missingTables.Count > 0)
                {
                    System.Windows.MessageBox.Show(
                        "The database is missing the following tables:\n" + string.Join("\n", missingTables),
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );

                    txtFilePath.Background = Brushes.LightPink;
                    txtFilePath.Clear();
                    txtFilePath.Focus();
                    return;
                }

                // اگر همه جداول موجود بودند ادامه میدیم
                forceUnit = GetUnits(ofd.FileName)[0];
                lengthUnit = GetUnits(ofd.FileName)[1];

                columnsDict = GetColumns(ofd.FileName);
                comboColumn.Items.Clear();
                foreach (var label in columnsDict.Keys)
                {
                    comboColumn.Items.Add(label);
                }
            }
        }

        private void BtnCalculate_Click(object sender, RoutedEventArgs e)
        {
            ColumnSection.Label = comboColumn.SelectedItem?.ToString();
            comboColumn.Background = Brushes.White;

            if (string.IsNullOrEmpty(txtFilePath.Text))
            {
                Xceed.Wpf.Toolkit.MessageBox.Show("Please select an Access database file.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                txtFilePath.Background = Brushes.LightPink;
                txtFilePath.Focus();
                return;
            }

            string ext = Path.GetExtension(txtFilePath.Text).ToLower();
            if (ext != ".accdb" && ext != ".mdb")
            {
                Xceed.Wpf.Toolkit.MessageBox.Show("Please select a valid Access file (*.accdb or *.mdb).", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                txtFilePath.Background = Brushes.LightPink;
                txtFilePath.Focus();
                return;
            }

            txtFilePath.Background = Brushes.White;

            if (!string.IsNullOrEmpty(ColumnSection.Label) && columnsDict.ContainsKey(ColumnSection.Label))
            {
                double column_H_mm = ConvertTo_mm(ColumnSection.H, lengthUnit);
                double column_B_mm = ConvertTo_mm(ColumnSection.B, lengthUnit);

                #region Input Validation

                if (!checkBoxSimple.IsChecked.GetValueOrDefault() && !checkBoxFixed.IsChecked.GetValueOrDefault())
                {
                    Xceed.Wpf.Toolkit.MessageBox.Show("Please Select The Connection Type", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    checkBoxSimple.Background = Brushes.LightPink;
                    checkBoxFixed.Background = Brushes.LightPink;
                    return;
                }
                else
                {
                    checkBoxSimple.Background = Brushes.Transparent;
                    checkBoxFixed.Background = Brushes.Transparent;
                }

                if (!Utils.ValidateInput(txtLength, "Length", out double B)) return;
                if (!Utils.ValidateInput(txtWidth, "Width", out double D)) return;
                if (!Utils.ValidateInput(txtEx, "Ex", out double Ex, allowZero: true, allowNegative: true)) return;
                if (!Utils.ValidateInput(txtEy, "Ey", out double Ey, allowZero: true, allowNegative: true)) return;
                if (!Utils.ValidateInput(txtH, "Foundation Height", out double h)) return;
                if (!Utils.ValidateInput(txtC, "Minimum Edge Distance", out double C, allowZero: true)) return;
                if (!Utils.ValidateInput(txtd, "Bolt Distance From the Plate Edge", out double d)) return;

                string selected = comboFc.SelectedItem?.ToString();
                double fc;
                if (selected == "Custom")
                {
                    if (!Utils.ValidateInput(comboFc, "fc", out fc)) return;
                }
                else
                {
                    fc = Convert.ToDouble(selected);
                }

                BasePlate.SteelType = comboSteel.SelectedItem?.ToString();

                string boltText = comboNb.Text.Replace("Ø", "");
                float.TryParse(boltText, out float boltDiameter);

                int m = (int)numericUpDownM.Value;
                int n = (int)numericUpDownN.Value;

                string lowestStory = GetLowestStory(txtFilePath.Text).Name;
                string uniqueName = columnsDict[ColumnSection.Label].ToString();
                CalculationResult = GetForces(txtFilePath.Text, lowestStory, uniqueName);

                #endregion Input Validation

                #region Calculation
                // --- همان محاسبات نسخه WinForms بدون تغییر ---
                #endregion Calculation

                #region Result
                txtResult.Clear();

                txtResult.AppendText($"Design of {ColumnSection.Label} Column{Environment.NewLine}{Environment.NewLine}");
                txtResult.AppendText("Base Plate Properties:" + Environment.NewLine);
                txtResult.AppendText($"B = {BasePlate.B:0} mm\tD = {BasePlate.D:0} mm{Environment.NewLine}");
                txtResult.AppendText($"Ex = {Math.Abs(BasePlate.Ex):0}{(BasePlate.Ex == 0 ? "" : " mm")}\tEy = {Math.Abs(BasePlate.Ey):0}{(BasePlate.Ey == 0 ? "" : " mm")}{Environment.NewLine}");
                txtResult.AppendText($"Lx = {BasePlate.Lx:0} mm\tLy = {BasePlate.Ly:0} mm{Environment.NewLine}{Environment.NewLine}");

                // --- ادامه متن همانند WinForms ---
                #endregion

                isCalculated = true;
                buttonNote.IsEnabled = true;
            }
            else
            {
                Xceed.Wpf.Toolkit.MessageBox.Show("Please select a column", "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                comboColumn.Background = Brushes.LightPink;
                return;
            }
        }

    }
}