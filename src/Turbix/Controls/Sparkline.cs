using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Turbix.Controls
{
    /// <summary>
    /// Gráfico de línea chico para valores de 0 a 100 (uso de procesador, memoria). Los valores entran por
    /// la derecha: el más reciente queda pegado al borde derecho y el ancho siempre representa
    /// <see cref="Capacity"/> lecturas.
    /// </summary>
    public class Sparkline : FrameworkElement
    {
        public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
            nameof(Values), typeof(IList<double>), typeof(Sparkline),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty CapacityProperty = DependencyProperty.Register(
            nameof(Capacity), typeof(int), typeof(Sparkline),
            new FrameworkPropertyMetadata(60, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
            nameof(Stroke), typeof(Brush), typeof(Sparkline),
            new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
            nameof(Fill), typeof(Brush), typeof(Sparkline),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty BaselineProperty = DependencyProperty.Register(
            nameof(Baseline), typeof(Brush), typeof(Sparkline),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>Lecturas, de la más antigua a la más reciente. Para redibujar hay que asignar una lista nueva.</summary>
        public IList<double> Values { get => (IList<double>)GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
        public int Capacity { get => (int)GetValue(CapacityProperty); set => SetValue(CapacityProperty, value); }
        public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
        public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }
        public Brush Baseline { get => (Brush)GetValue(BaselineProperty); set => SetValue(BaselineProperty, value); }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w <= 0 || h <= 0) return;

            if (Baseline != null)
                dc.DrawRectangle(Baseline, null, new Rect(0, h - 1, w, 1));

            var values = Values;
            int slots = Math.Max(2, Capacity);
            if (values == null || values.Count < 2) return;

            int count = Math.Min(values.Count, slots);
            int first = values.Count - count;
            double step = w / (slots - 1);
            double pad = 1.5;   // para que la línea no se corte arriba ni abajo
            Point At(int i)
            {
                double v = Math.Max(0, Math.Min(100, values[first + i]));
                return new Point(w - (count - 1 - i) * step, pad + (h - 2 * pad) * (1 - v / 100));
            }

            if (Fill != null)
            {
                var area = new StreamGeometry();
                using (var ctx = area.Open())
                {
                    ctx.BeginFigure(new Point(At(0).X, h), true, true);
                    for (int i = 0; i < count; i++) ctx.LineTo(At(i), false, false);
                    ctx.LineTo(new Point(w, h), false, false);
                }
                area.Freeze();
                dc.DrawGeometry(Fill, null, area);
            }

            var line = new StreamGeometry();
            using (var ctx = line.Open())
            {
                ctx.BeginFigure(At(0), false, false);
                for (int i = 1; i < count; i++) ctx.LineTo(At(i), true, true);
            }
            line.Freeze();
            dc.DrawGeometry(null, new Pen(Stroke, 1.5) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, line);
        }
    }
}
