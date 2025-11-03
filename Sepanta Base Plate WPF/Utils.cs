using System;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Sepanta
{
    public static class Utils
    {
        public class ImagePopup : Window
        {
            public ImagePopup(string imagePath)
            {
                WindowStyle = WindowStyle.None;        // حذف نوار عنوان
                ResizeMode = ResizeMode.NoResize;      // غیرقابل تغییر سایز
                ShowInTaskbar = false;                 // نمایش ندادن در تسک‌بار
                Topmost = true;                        // همیشه بالا
                WindowStartupLocation = WindowStartupLocation.Manual; // مشابه StartPosition.Manual
                Width = 200;
                Height = 200;

                // ساخت کنترل Image برای نمایش عکس
                var image = new Image
                {
                    Source = new BitmapImage(new Uri(imagePath, UriKind.Absolute)),
                    Stretch = Stretch.Uniform, // مشابه PictureBoxSizeMode.Zoom
                };

                // اضافه کردن Image به پنجره
                Content = image;
            }
        }

        public static bool ValidateInput(TextBox textBox, string fieldName, out double value, bool allowZero = false, bool allowNegative = false)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(textBox.Text))
            {
                MessageBox.Show($"{fieldName} is required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                textBox.Background = Brushes.LightCoral;
                textBox.Focus();
                return false;
            }

            if (!double.TryParse(textBox.Text, out value))
            {
                MessageBox.Show($"{fieldName} must be a valid number.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                textBox.Background = Brushes.LightCoral;
                textBox.Focus();
                return false;
            }

            // بررسی محدوده مجاز بر اساس فلگ‌ها
            if (!allowNegative)
            {
                if (allowZero)
                {
                    if (value < 0)
                    {
                        MessageBox.Show($"{fieldName} cannot be negative.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                        textBox.Background = Brushes.LightCoral;
                        textBox.Focus();
                        return false;
                    }
                }
                else
                {
                    if (value <= 0)
                    {
                        MessageBox.Show($"{fieldName} must be greater than zero.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                        textBox.Background = Brushes.LightCoral;
                        textBox.Focus();
                        return false;
                    }
                }
            }

            textBox.Background = Brushes.White;
            return true;
        }


        public static bool ValidateInput(ComboBox comboBox, string fieldName, out double value, bool allowZero = false)
        {
            value = 0;

            if (string.IsNullOrWhiteSpace(comboBox.Text))
            {
                MessageBox.Show($"{fieldName} is required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                comboBox.Background = Brushes.LightCoral;
                comboBox.Focus();
                return false;
            }

            if (!double.TryParse(comboBox.Text, out value))
            {
                MessageBox.Show($"{fieldName} must be a valid number.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                comboBox.Background = Brushes.LightCoral;
                comboBox.Focus();
                return false;
            }

            if (!allowZero && value <= 0)
            {
                MessageBox.Show($"{fieldName} must be greater than zero.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                comboBox.Background = Brushes.LightCoral;
                comboBox.Focus();
                return false;
            }

            if (allowZero && value < 0)
            {
                MessageBox.Show($"{fieldName} cannot be negative.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                comboBox.Background = Brushes.LightCoral;
                comboBox.Focus();
                return false;
            }

            comboBox.Background = Brushes.White;
            return true;
        }

        public static double ConvertToNewton(double value, string unit)
        {
            switch (unit.ToLower())
            {
                case "n":
                    return value;                  // Newton → Newton
                case "kn":
                    return value * 1000.0;         // kN → N
                case "kgf":
                    return value * 9.80665;        // kgf → N
                case "tonf":
                    return value * 9806.65;        // tonf → N
                case "kip":
                    return value * 4448.22;        // kip → N
                case "lb":
                    return value * 4.44822;        // lb → N
                default:
                    throw new ArgumentException($"واحد نیرو ناشناخته است: {unit}");
            }
        }

        public static double ConvertTo_cm(double value, string unit)
        {
            switch (unit.ToLower())
            {
                case "cm":
                    return value;
                case "mm":
                    return value / 10.0;
                case "m":
                    return value * 100.0;
                case "in":
                    return value * 2.54;
                case "ft":
                    return value * 30.48;
                case "micron":
                case "μm":
                    return value / 10000.0;
                default:
                    throw new Exception("واحد طول ناشناخته: " + unit);
            }
        }

        public static double ConvertTo_mm(double value, string unit)
        {
            switch (unit.ToLower())
            {
                case "mm":
                    return value;
                case "cm":
                    return value * 10;
                case "m":
                    return value * 1000;
                case "in":
                    return value * 25.4;
                case "ft":
                    return value * 304.8;
                case "micron":
                case "μm":
                    return value * 0.001;
                default:
                    throw new Exception("واحد طول ناشناخته: " + unit);
            }
        }

        public static double ConvertTo_mm3(double Z_mm3, string unit)
        {
            switch (unit.ToLower())
            {
                case "mm":
                    return Z_mm3;
                case "cm":
                    return Z_mm3 * Math.Pow(10, 3);
                case "m":
                    return Z_mm3 * Math.Pow(1000, 3);
                case "in":
                    return Z_mm3 * Math.Pow(25.4, 3);
                case "ft":
                    return Z_mm3 * Math.Pow(304.8, 3);
                default:
                    throw new Exception("واحد Z ناشناخته: " + unit);
            }
        }

        public static double ConvertToN_mm(double value, string forceUnit, string lengthUnit)
        {
            double forceFactor = ConvertToNewton(1.0, forceUnit);
            double lengthFactor = ConvertTo_mm(1.0, lengthUnit);
            double M = value * forceFactor * lengthFactor;
            return M;
        }
        public static double ConvertToMPa(double value, string forceUnit, string lengthUnit)
        {
            double forceFactor = ConvertToNewton(1.0, forceUnit);
            double lengthFactor = ConvertTo_mm(1.0, lengthUnit);
            double stress = value * (forceFactor / (lengthFactor * lengthFactor));
            return stress;
        }
    }
}
