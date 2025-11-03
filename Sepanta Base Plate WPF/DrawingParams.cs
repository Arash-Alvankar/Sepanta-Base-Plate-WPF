using System;
using SkiaSharp;

namespace Sepanta_Base_Plate
{
    public class DrawingParams
    {
        public float Scale { get; set; }
        public float StartX { get; set; }
        public float StartY { get; set; }
        public float CenterX { get; set; }
        public float CenterY { get; set; }

        public static DrawingParams CalculateDrawingParams(float length, float width, SKImageInfo info)
        {
            float canvasWidth = info.Width;
            float canvasHeight = info.Height;

            float scaleX = canvasWidth / length;
            float scaleY = canvasHeight / width;
            float scale = Math.Min(scaleX, scaleY) * 0.9f;

            float rectWidth = length * scale;
            float rectHeight = width * scale;

            float startX = (canvasWidth - rectWidth) / 2f;
            float startY = (canvasHeight - rectHeight) / 2f;

            float centerX = startX + rectWidth / 2f;
            float centerY = startY + rectHeight / 2f;

            return new DrawingParams
            {
                Scale = scale,
                StartX = startX,
                StartY = startY,
                CenterX = centerX,
                CenterY = centerY
            };
        }
    }
}