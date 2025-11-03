using System.Collections.Generic;

// ساختار داده برای نگهداری مختصات یک پیچ
public struct Bolt
{
    // مختصات X و Y بر حسب سانتیمتر (CM) نسبت به گوشه پایین سمت چپ صفحه
    public double X { get; set; }
    public double Y { get; set; }
}

// ساختار داده برای نگهداری نتیجه نهایی
public class BoltLayout
{
    public List<Bolt> Bolts { get; set; } = new List<Bolt>();
    public int TotalCount => Bolts.Count;

    public static BoltLayout GetBoltCoordinates(
        double basePlate_length, double basePlate_width, double ex, double ey, double column_H, double column_B,
        double boltDiameter, int boltsX, int boltsY, double edgeDistance)
    {
        var result = new BoltLayout();

        double H = column_H; // دریافت ابعاد ستون از ورودی
        double B = column_B; // دریافت ابعاد ستون از ورودی

        // مختصات منطقه حذفی ستون
        double col_X_min, col_X_max;
        double col_Y_min, col_Y_max;

        bool perimeterBoltDeleted = false;

        // مختصات مرکز ستون نسبت به گوشه پایین چپ صفحه
        double col_Center_X = (basePlate_length / 2.0) + ex;
        double col_Center_Y = (basePlate_width / 2.0) + ey;

        // محاسبه حداقل فاصله مورد نیاز (Clearance) برای منطقه حذفی
        double minClearanceCm = 1.5 * boltDiameter;

        // محاسبه مرزهای منطقه حذفی ستون
        col_X_min = col_Center_X - (B / 2.0) - minClearanceCm;
        col_X_max = col_Center_X + (B / 2.0) + minClearanceCm; // ❌ در اینجا ex در نسخه قبلی شما بود که حذف شد. آن را مطابق منطق مرز ستون اصلاح می‌کنم

        col_Y_min = col_Center_Y - (H / 2.0) - minClearanceCm;
        col_Y_max = col_Center_Y + (H / 2.0) + minClearanceCm;

        // ✅ بازگشت به محاسبه مستقیم: تقسیم بر صفر تضمین شده است که رخ نمی‌دهد
        double spacingX = (basePlate_length - 2.0 * edgeDistance) / (boltsX - 1.0);
        double spacingY = (basePlate_width - 2.0 * edgeDistance) / (boltsY - 1.0);

        for (int i = 0; i < boltsY; i++)
        {
            for (int j = 0; j < boltsX; j++)
            {
                // محاسبه مختصات پیچ در شبکه
                double realX = edgeDistance + j * spacingX;
                double realY = edgeDistance + i * spacingY;

                // تشخیص پیچ‌های محیطی
                bool isPerimeterBolt = (i == 0 || i == boltsY - 1 || j == 0 || j == boltsX - 1);

                // بررسی اینکه آیا پیچ در منطقه حذفی ستون قرار دارد
                bool isInsideColumn = (realX >= col_X_min && realX <= col_X_max &&
                                       realY >= col_Y_min && realY <= col_Y_max);

                if (isPerimeterBolt && !isInsideColumn)
                {
                    // اضافه کردن پیچ محیطی که زیر ستون نیست
                    result.Bolts.Add(new Bolt { X = realX, Y = realY });
                }
                else if (isPerimeterBolt && isInsideColumn)
                {
                    // ثبت حذف شدن پیچ محیطی
                    perimeterBoltDeleted = true;
                }
            }
        }

        // 5. اضافه کردن دو پیچ جایگزین در صورت حذف پیچ‌های محیطی
        if (perimeterBoltDeleted)
        {
            double X1, Y1, X2, Y2;
            double CX = col_Center_X;
            double CY = col_Center_Y;

            // شیفت‌های ربع ابعاد ستون
            double ShiftX = B / 4.0;
            double ShiftY = H / 4.0;

            if (ex == 0.0 && ey == 0.0)
            {
                // حالت ستون مرکزی
                X1 = CX + ShiftX;
                Y1 = CY - ShiftY;
                X2 = CX - ShiftX;
                Y2 = CY + ShiftY;
            }
            else
            {
                // حالت ستون خارج از مرکز
                double signX = ex >= 0.0 ? 1.0 : -1.0;
                double signY = ey >= 0.0 ? 1.0 : -1.0;

                X1 = CX + signX * ShiftX;
                Y1 = CY + signY * ShiftY;
                X2 = CX - signX * ShiftX;
                Y2 = CY - signY * ShiftY;
            }

            result.Bolts.Add(new Bolt { X = X1, Y = Y1 });
            result.Bolts.Add(new Bolt { X = X2, Y = Y2 });
        }

        return result;
    }
}




