using System;
using System.Windows;
//using System.Runtime.Remoting.Messaging;
//using System.Windows.Forms;

namespace Sepanta
{
    public class BasePlate
    {
        public string SteelType { get; set; }
        public double B { get; set; }
        public double D { get; set; }
        public double Ex { get; set; }
        public double Ey { get; set; }
        public double Lx { get; set; }
        public double Ly { get; set; }
        public double H { get; set; }
        public double C { get; set; }
        public double d { get; set; }

        public class CalculationResult
        {
            // ETABS Forces
            public double P { get; set; }
            public double T { get; set; }
            public double V2p { get; set; }
            public double V2n { get; set; }
            public double V3p { get; set; }
            public double V3n { get; set; }
            public double M2p { get; set; }
            public double M2n { get; set; }
            public double M3p { get; set; }
            public double M3n { get; set; }
            // Maximum Shear
            public double Vx { get; set; }
            public double Vy { get; set; }
            public double V { get; set; }
            // Eccentericity Moments
            public double Mex { get; set; }
            public double Mey { get; set; }
            // Maximum Moments
            public double Mx { get; set; }
            public double My { get; set; }
            // Ultimate Moments = Eccentericity Moments + Maximum Moments
            public double Mxu { get; set; }
            public double Myu { get; set; }


            // نتایج کنترل فونداسیون
            public double A1 { get; set; }
            public double A2 { get; set; }
            public double fp { get; set; }
            public double Fp { get; set; }
            public double Ratio_Foundation { get; set; }

            // نتایج ضخامت صفحه ستون
            public double Mplx { get; set; }
            public double Mply { get; set; }
            public double tx { get; set; } // t_plx
            public double ty { get; set; } // t_ply
            public double tpl { get; set; } // t_required

            // نتایج میلگردهای مهار
            public double Fy { get; set; } // Fy of base plate used for tension zone
            public double H { get; set; }
            public double Z2 { get; set; }
            public double Z3 { get; set; }
            public double Vmin1 { get; set; }
            public double Vmin2 { get; set; }
            public double Vmin { get; set; }
            public double Vu { get; set; }

            // نتایج پیچ (جایگزین BoltResult)
            public double Fut { get; set; } // تنش محاسباتی کششی
            public double Fuv { get; set; } // تنش محاسباتی برشی
            public double Fnt { get; set; } // تنش مجاز کششی (اسمی)
            public double Fnv { get; set; } // تنش مجاز برشی (اسمی)
            public double Rrt { get; set; } // مقاومت طراحی کششی کاهش یافته (برای حالت تعامل)
            public double Rrv { get; set; } // مقاومت طراحی برشی کاهش یافته (برای حالت تعامل)
            public double Rn { get; set; } // مقاومت اسمی نهایی
            public double Rr { get; set; } // مقاومت طراحی نهایی (با ضریب کاهش)
            public double Ratio_T { get; set; } // نسبت تنش کششی
            public double Ratio_V { get; set; } // نسبت تنش برشی
            public double Ratio { get; set; } // نسبت کلی (ماکزیمم یا تعاملی)
            public int BoltNumber { get; set; } // تعداد پیچ استفاده شده
        }

        public double Fy(string steelType, double t)
        {
            steelType = steelType.Trim().ToLower();

            if (steelType == "st-37")
            {
                if (t <= 16)
                    return 235;
                else if (t > 16 && t <= 40)
                    return 225;
                else
                    return 215;
            }
            else if (steelType == "st-52")
            {
                if (t <= 16)
                    return 355;
                else if (t > 16 && t <= 40)
                    return 345;
                else if (t > 40 && t <= 63)
                    return 335;
                else if (t > 63 && t <= 80)
                    return 325;
                else
                    return 315;
            }
            throw new Exception("Unknown steel type detected. Please check your input.");
        }

        public double EffectiveFoundationArea(double length, double width, double foundationHeight, double minEdgeDist)
        {
            // EffectiveFoundationArea = cm2
            if (minEdgeDist == 0)
                return length * width;
            else if (minEdgeDist < foundationHeight)
                return (length + 2 * minEdgeDist) * (width + 2 * minEdgeDist);
            else
                return (length + 2 * foundationHeight) * (width + 2 * foundationHeight);
        }

        public double Calculatefp(double P, double Mx, double My, double B, double D)
        {
            double fp = P / (B * D)
                        + 6 * Mx / (B * B * D)
                        + 6 * My / (D * D * B);
            return fp;
        }

        public double CalculateFp(double fc, double A1, double A2)
        {
            double fp = 0.65 * 0.85 * fc * Math.Sqrt(A2 / A1);
            double fpMax = 1.7 * fc;
            return Math.Min(fp, fpMax);
        }

        public (double M_Plx, double M_Ply) MPlate(double P, double Mx, double My, double B, double D, double lx, double ly)
        {
            double term1 = P * Math.Pow(lx, 2) / (2 * D);
            double term2 = Mx * Math.Pow(lx, 2) * (3 * B - 2 * lx) / Math.Pow(B, 3);
            double M_Plx = term1 + term2;

            double term3 = P * Math.Pow(ly, 2) / (2 * B);
            double term4 = My * Math.Pow(ly, 2) * (3 * D - 2 * ly) / Math.Pow(D, 3);
            double M_Ply = term3 + term4;

            return (M_Plx, M_Ply);
        }

        public double Tpl(double M_Pl, double PlWidth, string steelType)
        {
            double t = 0;
            double tol = 0.01;
            int maxIter = 10;

            for (int i = 0; i < maxIter; i++)
            {
                double FyValue = Fy(steelType, t);

                if (double.IsNaN(FyValue))
                {
                    return double.NaN;
                }

                double newT = Math.Sqrt(40 * M_Pl / (9 * FyValue * PlWidth));

                if (newT > 100)
                {
                    return double.NaN;
                }

                if (Math.Abs(newT - t) < tol)
                    return newT;

                t = newT;
            }

            MessageBox.Show(
                "Plate thickness did not converge. Check your inputs.",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );

            return double.NaN;
        }

        public double Vmin(double Fy, double Z, double H)
        {
            double Vmin = Fy * Z / H;
            return Vmin;
        }

        public CalculationResult CalculateBoltResult(double T, double V, int BoltNumber, float BoltDiameter, double Fu)
        {
            double BoltsArea = BoltNumber * Math.PI * (BoltDiameter * BoltDiameter) / 4.0;
            double Rr, Rn , Rrt = 0, Rrv = 0, Ratio_T = 0, Ratio_V = 0;
            double Fnv = 0.45 * Fu;
            double Fnt = 0.75 * Fu;

            double Fut = Math.Abs(T) / BoltsArea;
            double Fuv = V / BoltsArea;

            if (Fut < 0.3 * Fuv)
            {
                Rn = Fnv * BoltsArea;
                Rr = 0.75 * Rn;
                Ratio_V = V / Rr;
            }
            else if (Fuv < 0.3 * Fut)
            {
                Rn = Fnt * BoltsArea;
                Rr = 0.75 * Rn;
                Ratio_T = Math.Abs(T) / Rr;
            }
            else
            {
                Fnt *= 1.3 - (Fuv / (0.75 * Fnv));
                Fnv *= 1.3 - (Fut / (0.75 * Fnt));

                Rrt = Fnt * BoltsArea;
                Rrv = Fnv * BoltsArea; 
                Rn = Math.Min(Rrt, Rrv);
                Rr = Rn;
                Ratio_T = Math.Abs(T) / Rrt;
                Ratio_V = V / Rrv;
            }


            return new CalculationResult
            {
                Rr = Rr,
                Rn = Rn,
                Rrt = Rrt,
                Rrv = Rrv,
                Fut = Fut,
                Fuv = Fuv,
                Fnv = Fnv,
                Fnt = Fnt,
                Ratio_T = Ratio_T,
                Ratio_V = Ratio_V,
            };
        }
    }
}
